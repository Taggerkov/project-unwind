using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// What can be established about Burst from inside an editor test: that Burst is on, that every system
    /// of the pipeline asks for deterministic Burst code, that Entities dispatches each system's update to
    /// its Burst entry point, and that a Burst-dispatched system in the same world runs as native code.
    /// </summary>
    public class BurstTests
    {
        /// <summary>Profiler category of the markers Entities wraps around a system update it runs through Burst.</summary>
        const string BurstCategory = "Burst Jobs";

        /// <summary>Profiler category of the markers Entities wraps around a system update it runs as managed code.</summary>
        const string ManagedCategory = "Scripts";

        /// <summary>Longest wait for the editor's asynchronous Burst compilation.</summary>
        static readonly TimeSpan CompileTimeout = TimeSpan.FromSeconds(120);

        RedeemerAssets _assets;
        FullSim _sim;

        [SetUp]
        public void SetUp()
        {
            _assets = new RedeemerAssets();
            _sim = new FullSim(_assets);
        }

        [TearDown]
        public void TearDown()
        {
            _sim.Dispose();
            _assets.Dispose();
        }

        /// <summary>The unmanaged systems of the world, in the order they were created.</summary>
        List<(SystemHandle Handle, Type Type)> Systems()
        {
            var world = _sim.Sim.World.Unmanaged;
            var systems = new List<(SystemHandle, Type)>();
            using var handles = world.GetAllUnmanagedSystems(Allocator.Temp);
            foreach (var handle in handles) systems.Add((handle, TypeManager.GetSystemType(world.GetSystemTypeIndex(handle))));
            return systems;
        }

        /// <summary>A recorder of the profiler marker Entities names after the system in a category, or null when there is none.</summary>
        static ProfilerRecorder? Recorder(string world, Type system, string category)
        {
            var name = $"{world} {system.FullName}";
            var available = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(available);
            foreach (var handle in available)
            {
                var description = ProfilerRecorderHandle.GetDescription(handle);
                if (description.Name == name && description.Category.Name == category)
                    return new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.StartImmediately);
            }
            return null;
        }

        [Test]
        public void BurstCompilationIsOn()
        {
            Assert.IsTrue(BurstCompiler.IsEnabled, "BurstCompiler.IsEnabled");
            Assert.IsTrue(BurstCompiler.Options.EnableBurstCompilation, "Burst compilation (Jobs > Burst > Enable Compilation)");
        }

        [Test]
        public void EverySystemAsksForDeterministicBurstCode()
        {
            var systems = Systems();
            Assert.That(systems.Count, Is.GreaterThanOrEqualTo(12));
            foreach (var (_, type) in systems)
            {
                Assert.IsNotNull(type.GetCustomAttribute<BurstCompileAttribute>(), $"{type.Name}: [BurstCompile] on the struct");
                var update = type.GetMethod(nameof(ISystem.OnUpdate), BindingFlags.Public | BindingFlags.Instance);
                var attribute = update?.GetCustomAttribute<BurstCompileAttribute>();
                Assert.IsNotNull(attribute, $"{type.Name}: [BurstCompile] on OnUpdate");
                Assert.AreEqual(FloatMode.Deterministic, attribute.FloatMode, $"{type.Name}: float mode of OnUpdate");
            }
        }

        [Test]
        public void EntitiesRunsEverySystemUpdateThroughBurst()
        {
            var worldName = _sim.Sim.World.Name;
            var probes = new List<(Type Type, ProfilerRecorder Burst, ProfilerRecorder Managed)>();
            foreach (var (_, type) in Systems())
            {
                var burst = Recorder(worldName, type, BurstCategory);
                var managed = Recorder(worldName, type, ManagedCategory);
                Assert.IsTrue(burst.HasValue, $"{type.Name}: no Burst marker");
                Assert.IsTrue(managed.HasValue, $"{type.Name}: no managed marker");
                probes.Add((type, burst.Value, managed.Value));
            }

            try
            {
                _sim.Sim.StartMatch();
                for (var i = 0; i < 3; i++) _sim.Step(default, default);
                Assert.AreEqual(MatchPhase.Fighting, _sim.Sim.State.Phase);
                foreach (var (type, burst, managed) in probes)
                {
                    Assert.That(burst.CurrentValue, Is.GreaterThan(0), $"{type.Name}: time under its Burst marker");
                    Assert.AreEqual(0, managed.CurrentValue, $"{type.Name}: time under its managed marker");
                }
            }
            finally
            {
                foreach (var (_, burst, managed) in probes)
                {
                    burst.Dispose();
                    managed.Dispose();
                }
            }
        }

        [Test]
        public void BurstDispatchedSystemRunsAsNativeCode()
        {
            var world = _sim.Sim.World;
            var probe = world.CreateSystem<BurstProbeSystem>();
            world.EntityManager.CreateSingleton<BurstProbe>();
            var clock = Stopwatch.StartNew();
            BurstProbe counts;
            do
            {
                probe.Update(world.Unmanaged);
                counts = world.EntityManager.CreateEntityQuery(typeof(BurstProbe)).GetSingleton<BurstProbe>();
                if (counts.ManagedRuns < counts.Runs) break;
                Thread.Sleep(100);
            } while (clock.Elapsed < CompileTimeout);

            Assert.Less(counts.ManagedRuns, counts.Runs,
                $"every one of {counts.Runs} updates in {clock.Elapsed.TotalSeconds:F1} s ran as managed code");
            probe.Update(world.Unmanaged);
            var after = world.EntityManager.CreateEntityQuery(typeof(BurstProbe)).GetSingleton<BurstProbe>();
            Assert.AreEqual(counts.ManagedRuns, after.ManagedRuns, "once native, updates stay native");
        }
    }
}
