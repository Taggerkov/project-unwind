using NUnit.Framework;
using Unwind.Sim;

namespace Unwind.App.Tests
{
    public class ControllerRulesTests
    {
        [Test]
        public void NoPlayer_IdlePlayerOneAgainstTheCpu()
        {
            var (one, two) = ControllerRules.Assign(new int[0]);
            Assert.That(one, Is.EqualTo(SlotControl.Idle));
            Assert.That(two, Is.EqualTo(SlotControl.Cpu));
        }

        [Test]
        public void OnePlayer_PlaysPlayerOneAgainstTheCpu()
        {
            var (one, two) = ControllerRules.Assign(new[] { 1 });
            Assert.That(one, Is.EqualTo(new SlotControl(ControllerKind.Player, 1)));
            Assert.That(two, Is.EqualTo(SlotControl.Cpu));
        }

        [Test]
        public void TwoPlayers_PlayVersusInSlotOrder()
        {
            var (one, two) = ControllerRules.Assign(new[] { 0, 1 });
            Assert.That(one, Is.EqualTo(SlotControl.Of(0)));
            Assert.That(two, Is.EqualTo(SlotControl.Of(1)));
        }

        [Test]
        public void MorePlayers_OnlyTheFirstTwoPlay()
        {
            var (one, two) = ControllerRules.Assign(new[] { 0, 1, 2 });
            Assert.That(one, Is.EqualTo(SlotControl.Of(0)));
            Assert.That(two, Is.EqualTo(SlotControl.Of(1)));
        }

        [Test]
        public void IdleAndCpu_HaveNoPlayer()
        {
            Assert.That(SlotControl.Idle.Player, Is.EqualTo(-1));
            Assert.That(SlotControl.Cpu.Player, Is.EqualTo(-1));
        }
    }
}
