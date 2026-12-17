using System.Linq;
using NUnit.Framework;

namespace Unwind.Sim.Tests.Cpu
{
    /// <summary>
    /// The CPU's decisions tick by tick, written as numpad digits in screen space (see <see cref="CpuHarness"/>).
    /// The opponent stands to the right at distance 1 unless a test moves it; the attack hints reach 2.
    /// </summary>
    public class CpuDecisionTests
    {
        CpuHarness _h;

        [TearDown]
        public void TearDown() => _h.Dispose();

        static string Repeat(string tick, int count) => string.Join(" ", Enumerable.Repeat(tick, count));

        [Test]
        public void AttackPlaysTheMotionOfTheBestHintInRangeAndPressesOnItsLastTick()
        {
            _h = new CpuHarness();
            Assert.AreEqual("2 2 2 3 3 6+L", _h.Ticks(6));
            Assert.AreEqual(CpuPhase.ExecuteMotion, _h.State.Phase);
            Assert.AreEqual(120 - 5, _h.Cooldowns[CpuHarness.SpecialHint].Ticks, "the hint's cooldown started on the first tick");
        }

        [Test]
        public void MotionIsPlayedForTheFacingAtItsStart()
        {
            _h = new CpuHarness();
            _h.Seen.OpponentX = -1;
            _h.Seen.Facing = -1;
            Assert.AreEqual("2 2 2 1 1 4+L", _h.Ticks(6));
        }

        [Test]
        public void HintWithoutMotionIsAnInstantPressThenCoolsDown()
        {
            _h = new CpuHarness();
            _h.Block(CpuHarness.SpecialHint);
            Assert.AreEqual("5+L", _h.Ticks(1));
            Assert.AreEqual(CpuPhase.CoolDown, _h.State.Phase);
            Assert.AreEqual(60, _h.Cooldowns[CpuHarness.PunchHint].Ticks);
            Assert.AreEqual(20, _h.State.GlobalCooldown);
        }

        [Test]
        public void GlobalCooldownHoldsTheNextAttackForItsTicks()
        {
            _h = new CpuHarness();
            Assert.AreEqual("2 2 2 3 3 6+L " + Repeat("4", 14) + " 5+L", _h.Ticks(21));
        }

        [Test]
        public void HintCooldownHoldsThatHintForItsTicks()
        {
            _h = new CpuHarness();
            _h.Block(CpuHarness.SpecialHint);
            Assert.AreEqual("5+L " + Repeat("4", 59) + " 5+L", _h.Ticks(61));
        }

        [Test]
        public void NoAggressionNeverAttacks()
        {
            _h = new CpuHarness(aggression: 0);
            Assert.AreEqual(Repeat("4", 100), _h.Ticks(100));
        }

        [TestCase(5f, "6")]
        [TestCase(-5f, "4")]
        [TestCase(3.4f, "5")]
        [TestCase(2.6f, "5")]
        [TestCase(1f, "4")]
        [TestCase(-1f, "6")]
        public void RepositionsTowardThePreferredDistance(float opponentX, string expected)
        {
            _h = new CpuHarness(aggression: 0);
            _h.Seen.OpponentX = opponentX;
            Assert.AreEqual(expected, _h.Ticks(1));
            Assert.AreEqual(CpuPhase.Reposition, _h.State.Phase);
        }

        [Test]
        public void StunDropsTheMotionAndHoldsNeutral()
        {
            _h = new CpuHarness();
            Assert.AreEqual("2", _h.Ticks(1));
            _h.Seen.Phase = CombatPhase.Hitstun;
            Assert.AreEqual("5", _h.Ticks(1));
            Assert.IsFalse(_h.State.Motion.Playing);
            Assert.AreEqual(-1, _h.State.Attack);
            _h.Seen.Phase = CombatPhase.Neutral;
            Assert.AreEqual("4", _h.Ticks(1), "the global cooldown still runs, so it repositions");
        }

        [Test]
        public void GuardsAThreatAfterTheReactionDelayAndHoldsAwayInTheBlockstun()
        {
            _h = new CpuHarness();
            _h.Seen.OpponentX = 3;
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Assert.AreEqual("5 5 4", _h.Ticks(3));
            Assert.IsTrue(_h.State.CommittedToBlock);
            _h.Seen.Phase = CombatPhase.Blockstun;
            Assert.AreEqual("4", _h.Ticks(1));
        }

        [Test]
        public void ReactionDelayAlsoHoldsAttacks()
        {
            _h = new CpuHarness(guard: 0);
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Assert.AreEqual("4 4 2", _h.Ticks(3));
        }

        [Test]
        public void GuardRollAtZeroNeverGuards()
        {
            _h = new CpuHarness(guard: 0);
            _h.Seen.OpponentX = 3;
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Assert.AreEqual(Repeat("5", 10), _h.Ticks(10));
            Assert.IsTrue(_h.State.GuardDecided);
            Assert.IsFalse(_h.State.GuardThisThreat);
            Assert.IsFalse(_h.State.CommittedToBlock);
        }

        [Test]
        public void GuardRollAtHundredAlwaysGuards()
        {
            _h = new CpuHarness(guard: 100);
            _h.Seen.OpponentX = 3;
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Assert.AreEqual("5 5 " + Repeat("4", 8), _h.Ticks(10));
            Assert.IsTrue(_h.State.GuardThisThreat);
        }

        [Test]
        public void CounterMoveStartsTheCounterAndDismissesTheThreat()
        {
            _h = new CpuHarness();
            _h.Seen.OpponentX = 3;
            _h.OpponentStarts(CpuHarness.CounteredMove);
            Assert.AreEqual("5 5 4 4 5 5 4 5", _h.Ticks(8));
            Assert.IsFalse(_h.State.ThreatActive);
            Assert.IsFalse(_h.State.CommittedToBlock);
        }

        [Test]
        public void CounterMoveOnCooldownGuardsWithoutCommitting()
        {
            _h = new CpuHarness();
            _h.Seen.OpponentX = 3;
            _h.Block(CpuHarness.DashHint);
            _h.OpponentStarts(CpuHarness.CounteredMove);
            Assert.AreEqual("5 5 4", _h.Ticks(3));
            Assert.IsTrue(_h.State.ThreatActive);
            Assert.IsFalse(_h.State.CommittedToBlock);
        }

        [Test]
        public void IgnoredAndUnknownMovesAreNoThreat()
        {
            _h = new CpuHarness();
            _h.Seen.OpponentX = 3;
            _h.OpponentStarts(CpuHarness.IgnoredMove);
            Assert.AreEqual("5", _h.Ticks(1));
            Assert.IsFalse(_h.State.ThreatActive);
            _h.OpponentStarts(99);
            Assert.AreEqual("5", _h.Ticks(1));
            Assert.IsFalse(_h.State.ThreatActive);
            Assert.AreEqual(0, _h.State.ReactionDelay);
        }

        [Test]
        public void RestartedMoveIsANewThreatWithAFreshRollAndDelay()
        {
            _h = new CpuHarness();
            _h.Seen.OpponentX = 3;
            _h.OpponentStarts(CpuHarness.GuardedMove);
            Assert.AreEqual("5 5 4", _h.Ticks(3));
            _h.Seen.OpponentFrame = 3;
            Assert.AreEqual("4", _h.Ticks(1));
            _h.Seen.OpponentFrame = 0;
            Assert.AreEqual("5 5 4", _h.Ticks(3));
        }

        [Test]
        public void OutsideAFightHoldsNeutralAndChangesNothing()
        {
            _h = new CpuHarness();
            _h.Seen.Fighting = false;
            _h.Seen.Round = 2;
            var rng = _h.Rng.state;
            Assert.AreEqual("5", _h.Ticks(1));
            Assert.AreEqual(1, _h.State.Round);
            Assert.AreEqual(rng, _h.Rng.state);
        }

        [Test]
        public void PickAttackSkipsHintsOutOfRangeOrCoolingDown()
        {
            _h = new CpuHarness();
            Assert.AreEqual(CpuHarness.SpecialHint, CpuDecision.PickAttack(ref _h.Blob, _h.Cooldowns, 1));
            Assert.AreEqual(-1, CpuDecision.PickAttack(ref _h.Blob, _h.Cooldowns, 2.5f));
            _h.Block(CpuHarness.SpecialHint);
            Assert.AreEqual(CpuHarness.PunchHint, CpuDecision.PickAttack(ref _h.Blob, _h.Cooldowns, 0));
        }
    }
}
