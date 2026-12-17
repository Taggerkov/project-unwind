using NUnit.Framework;
using Unity.Entities;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// Long runs with every <see cref="Invariants"/> checked after every step: the Redeemer CPU against
    /// itself with several seeds, each playing matches back to back in one world, and the CPU against
    /// the scripted busy fight, which jumps, dashes and chains rekkas the CPU answers.
    /// </summary>
    public class SoakTests
    {
        static readonly uint[] Seeds = { 2001, 2002, 2003, 2004, 2005, 2006 };

        /// <summary>Ticks each seed's world runs at least, in whole matches.</summary>
        const int TicksPerSeed = 20000;

        /// <summary>A match lasts at most three rounds of 99 seconds, plus frozen ticks and round changes.</summary>
        const int MatchTickLimit = 3 * 99 * 60 + 3000;

        [Test]
        public void SeededCpuMatchesBackToBackKeepEveryInvariant()
        {
            using var assets = new RedeemerAssets();
            var cpu = Redeemer.BuildCpu();
            try
            {
                var total = 0;
                foreach (var seed in Seeds) total += Soak(assets, cpu, seed);
                Assert.GreaterOrEqual(total, Seeds.Length * TicksPerSeed);
            }
            finally
            {
                cpu.Dispose();
            }
        }

        /// <summary>Plays whole matches in one world until it has run <see cref="TicksPerSeed"/> ticks; returns the ticks run.</summary>
        static int Soak(RedeemerAssets assets, BlobAssetReference<CpuBlob> cpu, uint seed)
        {
            using var sim = new FullSim(assets.Moves, assets.Poses, seed);
            for (var slot = 0; slot < 2; slot++) CpuSetup.Attach(sim.Sim, slot, cpu);
            var invariants = new Invariants(sim.Sim, assets.Moves.Value.Moves.Length);
            var ticks = 0;
            var matches = 0;
            while (ticks < TicksPerSeed)
            {
                sim.Sim.StartMatch();
                matches++;
                var matchTicks = 0;
                do
                {
                    sim.Sim.Step();
                    invariants.Check();
                    matchTicks++;
                } while (sim.Sim.State.Phase != MatchPhase.Over && matchTicks < MatchTickLimit);
                Assert.AreEqual(MatchPhase.Over, sim.Sim.State.Phase, $"seed {seed}, match {matches} decided within {MatchTickLimit} ticks");
                ticks += matchTicks;
            }
            Assert.AreEqual(matches, invariants.MatchesEnded, $"seed {seed}: one match end per match");
            // The CPU only jumps or dashes to answer a rekka or an air dash, which it never uses itself.
            CollectionAssert.IsSubsetOf(
                new[] { SimEventKind.MatchStarted, SimEventKind.RoundStarted, SimEventKind.MoveStarted, SimEventKind.Hit, SimEventKind.Blocked,
                    SimEventKind.Sound, SimEventKind.RoundEnded, SimEventKind.MatchEnded },
                invariants.Seen, $"seed {seed}: the fights exercised every event but landing");
            TestContext.WriteLine($"seed {seed}: {matches} matches in {ticks} ticks");
            return ticks;
        }

        [TestCase(3001u)]
        [TestCase(3002u)]
        [TestCase(3003u)]
        public void CpuAgainstTheBusyFightKeepsEveryInvariant(uint seed)
        {
            const int Ticks = 30000;
            using var assets = new RedeemerAssets();
            var cpu = Redeemer.BuildCpu();
            try
            {
                using var sim = new FullSim(assets.Moves, assets.Poses, seed);
                CpuSetup.Attach(sim.Sim, 1, cpu);
                var invariants = new Invariants(sim.Sim, assets.Moves.Value.Moves.Length);
                var log = BusyFight.Log();
                sim.Sim.StartMatch();
                for (var t = 0; t < Ticks; t++)
                {
                    sim.Step(log.At(0, t), log.At(1, t));
                    invariants.Check();
                    if (sim.Sim.State.Phase == MatchPhase.Over) sim.Sim.StartMatch();
                }
                Assert.GreaterOrEqual(invariants.MatchesEnded, 1);
                CollectionAssert.IsSubsetOf(
                    new[] { SimEventKind.Hit, SimEventKind.Blocked, SimEventKind.Sound, SimEventKind.Landed, SimEventKind.RoundEnded, SimEventKind.MatchEnded },
                    invariants.Seen);
                TestContext.WriteLine($"seed {seed}: {invariants.MatchesEnded} matches in {Ticks} ticks");
            }
            finally
            {
                cpu.Dispose();
            }
        }
    }
}
