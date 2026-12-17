using System;
using NUnit.Framework;

namespace Unwind.Sim.Tests.Cpu
{
    public class CpuPerceptionTests
    {
        CpuHarness _h;

        [SetUp]
        public void SetUp() => _h = new CpuHarness();

        [TearDown]
        public void TearDown() => _h.Dispose();

        void Observe() => CpuPerception.Observe(ref _h.State, _h.Cooldowns, _h.Seen, ref _h.Blob);

        [Test]
        public void NewRoundResetsStateAndCooldowns()
        {
            _h.Tick();
            _h.Block(CpuHarness.PunchHint);
            _h.Block(CpuHarness.SpecialHint);
            _h.State.CommittedToBlock = true;
            _h.Seen.Round = 2;
            Assert.AreEqual("2", CpuHarness.Format(_h.Tick()), "both hints are ready again");
            Assert.AreEqual(2, _h.State.Round);
            Assert.IsFalse(_h.State.CommittedToBlock);
            Assert.AreEqual(0, _h.Cooldowns[CpuHarness.PunchHint].Ticks);
        }

        [Test]
        public void EndOfBlockstunFreesTheBlockCommitmentAndTheGuardRoll()
        {
            _h.State = CpuState.Begin(1);
            _h.State.CommittedToBlock = true;
            _h.State.GuardDecided = true;
            _h.State.GuardThisThreat = true;
            _h.Seen.Phase = CombatPhase.Blockstun;
            Observe();
            Assert.IsTrue(_h.State.CommittedToBlock);
            _h.Seen.Phase = CombatPhase.Neutral;
            Observe();
            Assert.IsFalse(_h.State.CommittedToBlock);
            Assert.IsFalse(_h.State.GuardDecided);
            Assert.IsFalse(_h.State.GuardThisThreat);
        }

        [Test]
        public void EndOfTheOpponentMoveClearsTheThreat()
        {
            _h.State = CpuState.Begin(1);
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Observe();
            Assert.IsTrue(_h.State.ThreatActive);
            Assert.AreEqual(3, _h.State.ReactionDelay);
            _h.State.GuardDecided = true;
            _h.Seen.OpponentMoveId = -1;
            Observe();
            Assert.IsFalse(_h.State.ThreatActive);
            Assert.IsFalse(_h.State.GuardDecided);
            Assert.AreEqual(-1, _h.State.Defence);
        }

        [Test]
        public void ThreatWithTheGuardRollMadeKeepsTheReactionDelay()
        {
            _h.State = CpuState.Begin(1);
            _h.State.GuardDecided = true;
            _h.State.ReactionDelay = 1;
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Observe();
            Assert.AreEqual(1, _h.State.ReactionDelay);
        }

        [Test]
        public void TickCooldownsCountsEveryCounterDownAndEndsTheCoolDown()
        {
            _h.State = CpuState.Begin(1);
            _h.State.Phase = CpuPhase.CoolDown;
            _h.State.GlobalCooldown = 1;
            _h.State.ReactionDelay = 2;
            _h.Cooldowns[CpuHarness.PunchHint] = new CpuCooldown { Ticks = 3 };
            CpuPerception.TickCooldowns(ref _h.State, _h.Cooldowns);
            Assert.AreEqual((0, 1, CpuPhase.Reposition), (_h.State.GlobalCooldown, _h.State.ReactionDelay, _h.State.Phase));
            Assert.AreEqual(2, _h.Cooldowns[CpuHarness.PunchHint].Ticks);
            Assert.AreEqual(0, _h.Cooldowns[CpuHarness.SpecialHint].Ticks);
        }

        [Test]
        public void DefenceLookupPrefersTheNamedMoveThenTheHighestCatchAll()
        {
            ReadOnlySpan<CpuDefenceHint> defences = stackalloc CpuDefenceHint[]
            {
                new() { OpponentMoveId = CpuDefenceHint.AnyMove, Response = CpuDefenceResponse.Guard, Priority = 10 },
                new() { OpponentMoveId = CpuDefenceHint.AnyMove, Response = CpuDefenceResponse.Ignore, Priority = 20 },
                new() { OpponentMoveId = 30, Response = CpuDefenceResponse.Guard, Priority = 50 },
                new() { OpponentMoveId = 30, Response = CpuDefenceResponse.CounterMove, Priority = 60 },
                new() { OpponentMoveId = 30, Response = CpuDefenceResponse.Guard, Priority = 60 },
            };
            using var blob = CpuBlobBuilder.Build(default, ReadOnlySpan<CpuMoveHint>.Empty, defences);
            Assert.AreEqual(3, blob.Value.IndexOfDefence(30));
            Assert.AreEqual(1, blob.Value.IndexOfDefence(31));
            Assert.AreEqual(-1, _h.Blob.IndexOfDefence(99), "no catch-all, no answer");
            Assert.AreEqual(CpuHarness.DashHint, _h.Blob.IndexOfMove(CpuHarness.Dash));
            Assert.AreEqual(-1, _h.Blob.IndexOfMove(99));
        }
    }
}
