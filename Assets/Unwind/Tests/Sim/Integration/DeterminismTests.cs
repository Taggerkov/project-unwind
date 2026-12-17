using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>The same input gives the same state, byte for byte, in any world that steps it.</summary>
    public class DeterminismTests
    {
        const int Ticks = 6000;
        const int CompareEvery = 10;

        RedeemerAssets _assets;
        InputLog _log;

        [OneTimeSetUp]
        public void Build()
        {
            _assets = new RedeemerAssets();
            _log = BusyFight.Log();
        }

        [OneTimeTearDown]
        public void Dispose() => _assets.Dispose();

        static void AssertSame(List<WorldState.Part> expected, List<WorldState.Part> actual, int tick)
        {
            Assert.AreEqual(expected.Count, actual.Count, $"tick {tick}: number of parts");
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].Name, actual[i].Name, $"tick {tick}: part {i}");
                CollectionAssert.AreEqual(expected[i].Bytes, actual[i].Bytes, $"tick {tick}: bytes of {expected[i].Name}");
            }
        }

        [Test]
        public void StateCoversEveryComponentOfTheWorld()
        {
            using var sim = new FullSim(_assets);
            CollectionAssert.IsEmpty(WorldState.Uncovered(sim.Sim));
        }

        [Test]
        public void SameInputGivesIdenticalBytesInTwoWorlds()
        {
            using var a = new FullSim(_assets);
            using var b = new FullSim(_assets);
            a.Sim.StartMatch();
            b.Sim.StartMatch();
            var seen = new HashSet<SimEventKind>();
            for (var t = 0; t < Ticks; t++)
            {
                a.Run(_log, t, 1);
                b.Run(_log, t, 1);
                foreach (var e in a.Events()) seen.Add(e.Kind);
                if (t % CompareEvery == 0) AssertSame(WorldState.Read(a.Sim), WorldState.Read(b.Sim), t);
            }
            AssertSame(WorldState.Read(a.Sim), WorldState.Read(b.Sim), Ticks);
            var wanted = new[] { SimEventKind.Hit, SimEventKind.Blocked, SimEventKind.Landed, SimEventKind.Sound, SimEventKind.RoundEnded };
            CollectionAssert.IsSubsetOf(wanted, seen.ToList(), "the fight exercised: " + string.Join(", ", seen));
        }

        [Test]
        public void WorldCopiedMidMatchStaysIdentical()
        {
            using var original = new FullSim(_assets);
            original.Sim.StartMatch();
            original.Run(_log, 0, Ticks / 2);

            using var copy = new FullSim(_assets);
            WorldState.Copy(original.Sim, copy.Sim);
            AssertSame(WorldState.Read(original.Sim), WorldState.Read(copy.Sim), Ticks / 2);

            for (var t = Ticks / 2; t < Ticks; t++)
            {
                original.Run(_log, t, 1);
                copy.Run(_log, t, 1);
                if (t % CompareEvery == 0) AssertSame(WorldState.Read(original.Sim), WorldState.Read(copy.Sim), t);
            }
            AssertSame(WorldState.Read(original.Sim), WorldState.Read(copy.Sim), Ticks);
        }
    }
}
