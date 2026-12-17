using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Content;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Cpu
{
    /// <summary>The Redeemer CPU in slot 1 against an idle Redeemer in slot 0, with the full pipeline.</summary>
    public class CpuWorldTests
    {
        /// <summary>The 5AtkP active pose, whose hitbox is the one of the character's pose sheet.</summary>
        const uint PunchPose = 102;
        static readonly Box BodyBox = new() { Min = new float2(-0.5f, 0), Max = new float2(0.5f, 2) };
        static readonly Box FistBox = new() { Min = new float2(0.35f, 0.45f), Max = new float2(9.813658f, 1.25f) };

        const int TickLimit = 600;

        BlobAssetReference<MoveSetBlob> _moves;
        BlobAssetReference<CpuBlob> _cpu;
        BlobAssetReference<PoseBoxBlob> _poses;
        readonly List<SimWorld> _worlds = new();

        [SetUp]
        public void SetUp()
        {
            _moves = Redeemer.BuildMoves();
            _cpu = Redeemer.BuildCpu();
            _poses = BuildPoses();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var world in _worlds) world.Dispose();
            _worlds.Clear();
            _moves.Dispose();
            _cpu.Dispose();
            _poses.Dispose();
        }

        /// <summary>Every pose has the body as hurtbox; only the punch pose has a hitbox.</summary>
        static BlobAssetReference<PoseBoxBlob> BuildPoses()
        {
            using var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<PoseBoxBlob>();
            builder.Allocate(ref root.PoseIds, 1)[0] = PunchPose;
            builder.Allocate(ref root.Hurt, 1)[0] = new int2(0, 1);
            builder.Allocate(ref root.Hit, 1)[0] = new int2(1, 1);
            var boxes = builder.Allocate(ref root.Boxes, 2);
            boxes[0] = BodyBox;
            boxes[1] = FistBox;
            root.DefaultHurt = new int2(0, 1);
            root.DefaultHit = new int2(0, 0);
            return builder.CreateBlobAssetReference<PoseBoxBlob>(Allocator.Persistent);
        }

        SimWorld StartedWorld(uint seed)
        {
            var world = SimPipeline.AddAll(new SimWorld(MatchRules.DefaultConfig(SimFixtures.Stage(), seed), Redeemer.Stats, Redeemer.Stats));
            _worlds.Add(world);
            for (var slot = 0; slot < 2; slot++)
            {
                MoveSetup.Attach(world, slot, _moves);
                world.Set(world.Fighter(slot), new PoseBoxes { Value = _poses });
            }
            CpuSetup.Attach(world, 1, _cpu);
            world.StartMatch();
            return world;
        }

        float Distance(SimWorld world) =>
            math.abs(world.Get<Body>(world.Fighter(1)).Position.x - world.Get<Body>(world.Fighter(0)).Position.x);

        static bool CpuLandedAHit(SimWorld world)
        {
            foreach (var e in world.Events)
                if (e.Kind == SimEventKind.Hit && e.Slot == 1)
                    return true;
            return false;
        }

        [Test]
        public void CpuApproachesAndLandsAnAttack()
        {
            var world = StartedWorld(7);
            world.Step();
            var start = Distance(world);
            var preferred = _cpu.Value.Personality.PreferredDistance + _cpu.Value.Personality.DistanceTolerance;
            bool approached = false, landed = false;
            for (var tick = 0; tick < TickLimit && !(approached && landed); tick++)
            {
                world.Step();
                approached |= Distance(world) <= preferred;
                landed |= CpuLandedAHit(world);
            }
            Assert.Greater(start, preferred, "the fighters start apart");
            Assert.IsTrue(approached, "the CPU walked to its preferred distance");
            Assert.IsTrue(landed, "the CPU hit the idle fighter");
            Assert.Less(world.Get<Health>(world.Fighter(0)).Current, Redeemer.Stats.MaxHealth);
        }

        [Test]
        public void SameSeedGivesTheSameMatch()
        {
            var a = StartedWorld(42);
            var b = StartedWorld(42);
            for (var tick = 0; tick < TickLimit; tick++)
            {
                a.Step();
                b.Step();
                Assert.AreEqual(Snapshot(a), Snapshot(b), $"tick {tick}");
            }
            Assert.AreEqual(a.Get<CpuState>(a.Fighter(1)), b.Get<CpuState>(b.Fighter(1)));
        }

        static string Snapshot(SimWorld world)
        {
            var p1 = world.Fighter(0);
            var p2 = world.Fighter(1);
            var command = world.Get<InputCommand>(p2);
            return $"{world.State.Rng.state} {command.Direction} {command.Buttons} " +
                   $"{world.Get<Body>(p1).Position} {world.Get<Body>(p2).Position} " +
                   $"{world.Get<MoveState>(p2).MoveId} {world.Get<Health>(p1).Current}";
        }
    }
}
