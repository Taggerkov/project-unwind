using NUnit.Framework;
using Unwind.Content;
using Unwind.Sim.Tests.Integration;

namespace Unwind.Sim.Tests.Content
{
    public sealed class ExpandedDuelTests
    {
        RedeemerAssets _assets;
        ScriptedFight _fight;

        [SetUp]
        public void Start()
        {
            _assets = new RedeemerAssets();
            _fight = new ScriptedFight(_assets);
            _fight.Sim.StartMatch();
            _fight.Idle(2);
        }

        [TearDown]
        public void Dispose()
        {
            _fight.Dispose();
            _assets.Dispose();
        }

        [TestCase("2+L", Redeemer.KneeTap)]
        [TestCase("2*8 2+M", Redeemer.AnkleReap)]
        [TestCase("6+H", Redeemer.CrownBreaker)]
        [TestCase("6+U", Redeemer.WideHook)]
        [TestCase("5+G 5*12 6+U", Redeemer.Bulwark)]
        [TestCase("8 5*8 5+U", Redeemer.AirShield)]
        [TestCase("8 5*8 5+H", Redeemer.Plummet)]
        public void DirectionAndStanceSelectTheMove(string input, short expected)
        {
            _fight.Play(input);
            Assert.AreEqual(expected, _fight.Get<MoveState>(0).MoveId);
        }

        [Test]
        public void GuardedWalkIsSlower()
        {
            _fight.Play("5+G 5*12 6*6", "5*13 4*6");
            Assert.AreEqual(-.75f * _fight.Get<Body>(1).FreeVelocity.x, _fight.Get<Body>(0).FreeVelocity.x, .01f);
        }

        [TestCase("2+L 5*5", "5*6", 484)]
        [TestCase("2+L 5*5", "2*6", 500)]
        [TestCase("6+H 5*16", "2*17", 452)]
        [TestCase("6+H 5*16", "5*17", 500)]
        public void AutoGuardRespectsHeight(string attack, string defense, int hp)
        {
            _fight.Play("5*16", "5+G 5*15");
            _fight.Play(attack, defense);
            Assert.AreEqual(hp, _fight.Get<Health>(1).Current);
        }

        [Test]
        public void AutoGuardDoesNotProtectCommittedAttacks()
        {
            _fight.Play("5*16", "5+G 5*15");
            _fight.Play("5+L 5*6", "5+H 5*6");
            Assert.AreEqual(480, _fight.Get<Health>(1).Current);
            Assert.AreEqual(7, _fight.Get<Stun>(1).TicksLeft);
        }

        [Test]
        public void ParryTriggersRiposte()
        {
            _fight.Play("5+L 5*6", "5*2 6+U 5*4");
            Assert.AreEqual(500, _fight.Get<Health>(1).Current);
            Assert.AreEqual(Redeemer.Riposte, _fight.Get<MoveState>(1).MoveId);
            _fight.Idle(11);
            Assert.AreEqual(464, _fight.Get<Health>(0).Current);
        }

        [Test]
        public void ThrowBreakBeforeReleaseSeparatesBoth()
        {
            Close();
            _fight.Play("5+A 5*5");
            Assert.AreEqual(Redeemer.Caught, _fight.Get<MoveState>(1).MoveId);
            _fight.Play("5*7", "5*6 5+A");
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(Redeemer.Break, _fight.Get<MoveState>(i).MoveId);
                Assert.AreEqual(500, _fight.Get<Health>(i).Current);
            }
        }

        [TestCase("5", Redeemer.StandUp)]
        [TestCase("6", Redeemer.RollBack)]
        [TestCase("5+U", Redeemer.RisingShield)]
        public void ThrowBeatsGuardAndLeadsToWakeChoice(string input, short wake)
        {
            Close();
            _fight.Play("5+A 5*13");
            Assert.AreEqual(Redeemer.Knockdown, _fight.Get<MoveState>(1).MoveId);
            Assert.AreEqual(454, _fight.Get<Health>(1).Current);
            _fight.Play("5*34", input + "*34");
            Assert.AreEqual(wake, _fight.Get<MoveState>(1).MoveId);
        }

        void Close()
        {
            _fight.Play("6*150", "5+G 5*149");
            _fight.Idle(6);
        }
    }
}
