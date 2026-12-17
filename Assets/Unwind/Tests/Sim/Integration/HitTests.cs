using NUnit.Framework;
using Unwind.Content;
using Unwind.Data;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// Hit levels two to four, blocking standing, crouching and in the air, the blocks that fail, hits on
    /// an airborne victim and overlapping hitstops, in the full simulation from controller input. Player
    /// one attacks from the spawn distance, which the punch pose (reach 9.8) covers; player two is on the
    /// right, so 6 is back for it.
    /// </summary>
    public class HitTests
    {
        const short LevelTwo = TestFighter.First;
        const short LevelThree = LevelTwo + 1;
        const short LevelFour = LevelTwo + 2;
        /// <summary>A level one punch on Ability with a hitstop of 12 ticks.</summary>
        const short Slam = LevelTwo + 3;

        /// <summary>Startup of 5AtkP and of every test move: the hit lands six ticks after the press.</summary>
        const int Startup = 6;

        TestFighter _fighter;
        ScriptedFight _f;

        [OneTimeSetUp]
        public void Build() => _fighter = new TestFighter(set =>
        {
            set.Move(LevelTwo, "LevelTwo", MoveCategory.Normal).Input(Motion.None, Buttons.Medium).Punch(TestMoves.Hit(HitLevel.Two, 30));
            set.Move(LevelThree, "LevelThree", MoveCategory.Normal).Input(Motion.None, Buttons.Heavy).Punch(TestMoves.Hit(HitLevel.Three, 40));
            set.Move(LevelFour, "LevelFour", MoveCategory.Normal).Input(Motion.None, Buttons.Unique).Punch(TestMoves.Hit(HitLevel.Four, 50));
            set.Move(Slam, "Slam", MoveCategory.Normal).Input(Motion.None, Buttons.Ability).Punch(TestMoves.Hit(HitLevel.One, 25, hitstop: 12));
        });

        [OneTimeTearDown]
        public void Dispose() => _fighter.Dispose();

        [SetUp]
        public void SetUp()
        {
            _f = _fighter.Fight();
            _f.Sim.StartMatch();
            _f.Idle(1);
        }

        [TearDown]
        public void TearDown() => _f.Dispose();

        MoveState Move(int slot) => _f.Get<MoveState>(slot);
        Body Body(int slot) => _f.Get<Body>(slot);

        /// <summary>Player one presses <paramref name="press"/> while player two plays <paramref name="p2"/>; returns the tick the hit lands.</summary>
        uint Attack(string press, string p2)
        {
            var tick = _f.Play($"{press} 5*{Startup}", p2);
            return tick + Startup;
        }

        [TestCase(HitLevel.Two, "5+M", 30)]
        [TestCase(HitLevel.Three, "5+H", 40)]
        [TestCase(HitLevel.Four, "5+U", 50)]
        public void HitShowsTheDamagePoseOfItsLevel(HitLevel level, string press, float damage)
        {
            var hit = Attack(press, "5*7");
            _f.Expect(hit, Ev.Hit(0, 1, level, false, damage, 500 - damage), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(level, _f.Get<Stun>(1).Level);
            Assert.AreEqual(PoseIds.Damage(level), Move(1).PoseId);
            Assert.AreEqual(5, _f.State.HitstopTicks);
        }

        [TestCase(HitLevel.Two, "5+M")]
        [TestCase(HitLevel.Three, "5+H")]
        [TestCase(HitLevel.Four, "5+U")]
        public void BlockShowsTheBlockPoseOfItsLevel(HitLevel level, string press)
        {
            var hit = Attack(press, "6*7");
            _f.Expect(hit, Ev.Blocked(0, 1, level), Ev.Move(1, CommonMove.Blockstun));
            Assert.AreEqual(PoseIds.Block(level), Move(1).PoseId);
            Assert.AreEqual(500f, _f.Get<Health>(1).Current);
            Assert.AreEqual(2, _f.State.HitstopTicks);
        }

        [Test]
        public void CrouchingBlockHoldsDownBack()
        {
            var hit = Attack("5+L", "3*7");
            _f.Expect(hit, Ev.Blocked(0, 1, HitLevel.One), Ev.Move(1, CommonMove.Blockstun));
            Assert.AreEqual(Posture.Crouching, Move(1).Posture, "blocked in a crouch");
            Assert.AreEqual(PoseIds.Block(HitLevel.One), Move(1).PoseId);
        }

        [TestCase("4*7", Description = "forward")]
        [TestCase("2*7", Description = "down")]
        [TestCase("8*7", Description = "up: a jump")]
        public void HoldingAnythingButBackIsHit(string p2)
        {
            var hit = Attack("5+L", p2);
            Assert.AreEqual(Ev.Hit(0, 1, HitLevel.One, false, 20, 480), _f.EventsAt(hit)[0]);
        }

        [Test]
        public void HoldingBackInTheStartupOfAnAttackIsHit()
        {
            var hit = Attack("5+L", "5*2 6+L 6*4");
            _f.Expect(hit - 4, Ev.Move(1, Redeemer.LightPunch));
            _f.Expect(hit, Ev.Hit(0, 1, HitLevel.One, false, 20, 480), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
            CollectionAssert.IsEmpty(_f.TicksWith("Hit p2", hit - 4, hit), "player two's punch never landed");
        }

        [Test]
        public void HoldingBackInHitstunIsHitAgain()
        {
            var first = Attack("5+L", "5*7");
            _f.Expect(first, Ev.Hit(0, 1, HitLevel.One, false, 20, 480), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
            // A gatling into a second 5L on the first tick after the hitstop; player two holds back from now on.
            var gatling = _f.Play("5*5 5+L 5*5", "6*11") + 5;
            Assert.AreEqual(first + 6, gatling);
            _f.Expect(gatling, Ev.Move(0, Redeemer.LightPunch));
            Assert.AreEqual(CombatPhase.Hitstun, Move(1).Phase, "still in the first hitstun");
            var second = _f.Play("5", "6");
            Assert.AreEqual(gatling + Startup, second);
            _f.Expect(second, Ev.Hit(0, 1, HitLevel.One, false, 20, 460), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
        }

        /// <summary>Player two jumps straight up two ticks after player one's press, so the punch meets it just off the ground.</summary>
        uint JumpIntoAPunch(string inTheAir)
        {
            var hit = Attack("5+L", $"5*2 8 {inTheAir}*4");
            Assert.IsFalse(Body(1).Grounded, "off the ground");
            Assert.AreEqual(Posture.Airborne, Move(1).Posture);
            Assert.Greater(Body(1).Position.y, 0);
            return hit;
        }

        [Test]
        public void AirborneVictimIsHitAndFallsOnceTheStunEnds()
        {
            var hit = JumpIntoAPunch("5");
            _f.Expect(hit, Ev.Hit(0, 1, HitLevel.One, false, 20, 480), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(2.5f, Body(1).FreeVelocity.x, "knockback away from the attacker");

            var after = _f.Idle(150);
            var jump = _f.TicksWith(Ev.Move(1, CommonMove.Jump), after, after + 149);
            var landing = _f.TicksWith(Ev.Landed(1), after, after + 149);
            Assert.AreEqual(1, jump.Count, "hitstun ends in the air, where the jump move takes over");
            Assert.AreEqual(1, landing.Count);
            Assert.Less(jump[0], landing[0]);
            _f.Expect(landing[0], Ev.Landed(1), Ev.Move(1, CommonMove.JumpLand));
            Assert.IsTrue(Body(1).Grounded);
        }

        [Test]
        public void AirborneFighterHoldingBackBlocks()
        {
            // The old game let any fighter in a neutral or blockstun state block, in the air too.
            var hit = JumpIntoAPunch("6");
            _f.Expect(hit, Ev.Blocked(0, 1, HitLevel.One), Ev.Move(1, CommonMove.Blockstun));
            Assert.AreEqual(500f, _f.Get<Health>(1).Current);
            var after = _f.Idle(150);
            Assert.AreEqual(1, _f.TicksWith(Ev.Landed(1), after, after + 149).Count);
        }

        [TestCase("5+A", "5+L", Description = "the longer first")]
        [TestCase("5+L", "5+A", Description = "the longer second")]
        public void LongerOfTwoHitstopsInOneTickWins(string p1, string p2)
        {
            var trade = _f.Play($"{p1} 5*{Startup}", $"{p2} 5*{Startup}") + Startup;
            var events = _f.EventsAt(trade);
            StringAssert.StartsWith("Hit p1 on p2", events[0]);
            StringAssert.StartsWith("Hit p2 on p1", events[1]);
            Assert.AreEqual(12, _f.State.HitstopTicks);
            for (var i = 0; i < 12; i++)
            {
                _f.Idle(1);
                Assert.IsTrue(_f.State.Frozen, $"frozen tick {i + 1}");
            }
            _f.Idle(1);
            Assert.IsFalse(_f.State.Frozen);
        }
    }
}
