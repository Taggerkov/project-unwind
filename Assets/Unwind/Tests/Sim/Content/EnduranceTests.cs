using NUnit.Framework;
using Unwind.Sim.Tests.Integration;

namespace Unwind.Sim.Tests.Content
{
    public class EnduranceTests
    {
        [Test]
        public void AChainEndsWhenItsNextHitCannotBePaidFor()
        {
            using var assets = new RedeemerAssets();
            using var fight = new ScriptedFight(assets);
            fight.Sim.StartMatch();
            fight.Play("6*65");
            for (int i = 0; i < 10; i++)
            {
                fight.Play("5+L 5*11");
                Assert.AreEqual(480 - i * 20, fight.Get<Health>(1).Current);
            }
            Assert.AreEqual(0, fight.Get<Endurance>(0).Reserve);
            fight.Play("5+L 5*11");
            Assert.AreEqual(300, fight.Get<Health>(1).Current);
            fight.Idle(65);
            Assert.GreaterOrEqual(fight.Get<Endurance>(0).Reserve, 600);
        }

        [Test]
        public void GuardBlocksInNeutralAndResetsBetweenMatches()
        {
            using var assets = new RedeemerAssets();
            using var fight = new ScriptedFight(assets);
            fight.Sim.StartMatch();
            fight.Play("6*65", "5 5+G 5*63");
            Assert.IsTrue(fight.Get<Endurance>(1).Guarded);
            fight.Play("5+L 5*6");
            Assert.AreEqual(500, fight.Get<Health>(1).Current);
            Assert.AreEqual(CombatPhase.Blockstun, fight.Get<MoveState>(1).Phase);
            Assert.AreEqual(5, fight.Get<Stun>(1).TicksLeft);
            fight.Sim.StartMatch();
            fight.Idle(1);
            Assert.IsFalse(fight.Get<Endurance>(1).Guarded);
            Assert.AreEqual(Endurance.Full, fight.Get<Endurance>(0).Reserve);
        }

        [TestCase(true, 12, 7)]
        [TestCase(false, 24, 9)]
        public void RecoveryAndStun(bool guarded, int gain, int frames)
        {
            var meter = Endurance.Fresh;
            Assert.IsTrue(meter.TryStart(100, guarded));
            Assert.IsFalse(meter.TryStart(1, false));
            for (var i = 0; i < 30; i++) meter.Recover(CombatPhase.Neutral);
            Assert.AreEqual(0, meter.Reserve);
            meter.Recover(CombatPhase.Hitstun);
            Assert.AreEqual(0, meter.Reserve);
            for (var i = 0; i < 60; i++) meter.Recover(CombatPhase.Neutral);
            Assert.AreEqual(gain * 60, meter.Reserve);
            Assert.AreEqual(frames, meter.HitFrames(9));
            Assert.IsTrue(meter.TryStart(gain, false));
        }
    }
}
