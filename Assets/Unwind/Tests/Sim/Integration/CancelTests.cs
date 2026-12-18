using NUnit.Framework;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// Kara, IASA and whiff cancels in the full simulation, reached by controller input with real hit
    /// resolution and timing: the first and last tick of each window and the tick outside it. The
    /// Redeemer's moves exercise none of the three, so test moves are added to its set.
    /// </summary>
    public class CancelTests
    {
        /// <summary>A normal: startup 8, three active ticks of the rekka pose (reach 2.5), recovery 8; whiff cancels into <see cref="FollowUp"/>.</summary>
        const short Poke = TestFighter.First;
        /// <summary>A special on Heavy: startup 6, three active ticks of the rekka pose.</summary>
        const short Strike = Poke + 1;
        /// <summary>A special entered only from a cancel list.</summary>
        const short FollowUp = Poke + 2;
        /// <summary>A normal of ten ticks that enables IASA after six.</summary>
        const short Recover = Poke + 3;

        static readonly HitSpec PokeHit = TestMoves.Hit(HitLevel.Two, 30);
        static readonly HitSpec StrikeHit = TestMoves.Hit(HitLevel.Three, 50, hitstun: 20, hitstop: 6);

        TestFighter _fighter;
        ScriptedFight _f;

        [OneTimeSetUp]
        public void Build() => _fighter = new TestFighter(set =>
        {
            set.Move(Poke, "Poke", MoveCategory.Normal).Input(Motion.None, Buttons.Medium).WhiffCancelInto(FollowUp)
                .Pose(100, 4).Pose(101, 4)
                .BeginActive().Hit(PokeHit).Pose(201, 3).ClearHit()
                .BeginRecovery().Pose(101, 4).Pose(100, 4);
            set.Move(Strike, "Strike", MoveCategory.Special).Input(Motion.None, Buttons.Heavy)
                .Pose(200, 3).Pose(201, 3)
                .BeginActive().Hit(StrikeHit).Pose(201, 3).ClearHit()
                .BeginRecovery().Pose(200, 6);
            set.Move(FollowUp, "FollowUp", MoveCategory.Special).FollowUp().Input(Motion.None, Buttons.Unique).Pose(0, 10);
            set.Move(Recover, "Recover", MoveCategory.Normal).Input(Motion.None, Buttons.Ability).Pose(0, 6).EnableIasa().Pose(0, 4);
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

        /// <summary>Walks player one into body contact, where the rekka pose reaches.</summary>
        void WalkIn()
        {
            _f.Play("6*90");
            Assert.AreEqual(1f, _f.Get<Body>(1).Position.x - _f.Get<Body>(0).Position.x, 1e-4f, "body contact");
        }

        /// <summary>Steps <paramref name="wait"/> neutral ticks, then one with <paramref name="press"/>; returns the tick of the press.</summary>
        uint PressAfter(int wait, string press)
        {
            if (wait > 0) _f.Idle(wait);
            return _f.Play(press);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void KaraCancelsTheStartupIntoASpecialThatThenHits(int after)
        {
            WalkIn();
            var start = _f.Play("5+M");
            _f.Expect(start, Ev.Move(0, Poke));

            var kara = PressAfter(after - 1, "5+H");
            Assert.AreEqual(start + after, kara);
            _f.Expect(kara, Ev.Move(0, Strike));
            Assert.AreEqual(CombatPhase.Startup, Move(0).Phase);

            _f.Idle(6);
            CollectionAssert.IsEmpty(_f.TicksWith("Hit", start, kara + 5), "the poke never struck");
            _f.Expect(kara + 6, Ev.Hit(0, 1, HitLevel.Three, false, 50, 450), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(6, _f.State.HitstopTicks);
        }

        [Test]
        public void KaraWindowIsClosedOnTheThirdTick()
        {
            WalkIn();
            var start = _f.Play("5+M");
            var late = PressAfter(2, "5+H");
            Assert.AreEqual(start + 3, late);
            _f.Expect(late);
            Assert.AreEqual(Poke, Move(0).MoveId);

            _f.Idle(30);
            CollectionAssert.IsEmpty(_f.TicksWith(Ev.Move(0, Strike), late, late + 30), "the late press never cancels");
            _f.Expect(start + 8, Ev.Hit(0, 1, HitLevel.Two, false, 30, 470), Ev.Move(1, CommonMove.Hitstun));
        }

        [Test]
        public void IasaMoveEndsOnItsOwnAfterTenTicks()
        {
            var start = _f.Play("5+A");
            _f.Expect(start, Ev.Move(0, Recover));
            _f.Idle(5);
            Assert.IsFalse(Move(0).Has(MoveFlags.Iasa), "no IASA in the first five ticks");
            _f.Idle(1);
            Assert.IsTrue(Move(0).Has(MoveFlags.Iasa), "IASA from the sixth tick");
            _f.Idle(3);
            Assert.AreEqual(Recover, Move(0).MoveId);
            CollectionAssert.IsEmpty(_f.TicksWith("MoveStarted", start + 1, start + 9));
            _f.Expect(_f.Idle(1), Ev.Move(0, CommonMove.Stand));
            Assert.AreEqual(start + 10, _f.State.Tick);
        }

        [TestCase(6, Description = "first IASA tick")]
        [TestCase(9, Description = "last tick of the move")]
        public void IasaLetsAnyCombatMoveCancelTheRestOfTheMove(int after)
        {
            var start = _f.Play("5+A");
            var press = PressAfter(after - 1, "5+M");
            Assert.AreEqual(start + after, press);
            _f.Expect(press, Ev.Move(0, Poke));
        }

        [Test]
        public void PressOneTickBeforeIasaWaitsInTheBufferForTheFirstIasaTick()
        {
            var start = _f.Play("5+A");
            var early = PressAfter(4, "5+M");
            Assert.AreEqual(start + 5, early);
            _f.Expect(early);
            Assert.IsFalse(Move(0).Has(MoveFlags.Iasa), "no IASA yet");
            var first = _f.Idle(1);
            _f.Expect(first, Ev.Move(0, Poke));
        }

        [TestCase(11, Description = "first recovery tick")]
        [TestCase(18, Description = "last recovery tick")]
        public void WhiffedMoveCancelsFromRecoveryIntoItsList(int after)
        {
            var start = _f.Play("5+M");
            var press = PressAfter(after - 1, "5+U");
            Assert.AreEqual(start + after, press);
            _f.Expect(press, Ev.Move(0, FollowUp));
            CollectionAssert.IsEmpty(_f.TicksWith("Hit", start, press), "the poke whiffed at spawn distance");
        }

        [Test]
        public void PressInTheLastActiveTickWaitsInTheBufferForRecovery()
        {
            var start = _f.Play("5+M");
            var early = PressAfter(9, "5+U");
            Assert.AreEqual(start + 10, early);
            _f.Expect(early);
            Assert.AreEqual(CombatPhase.Active, Move(0).Phase);
            _f.Expect(_f.Idle(1), Ev.Move(0, FollowUp));
        }

        [Test]
        public void FollowUpIsRefusedOnceTheMoveHasEnded()
        {
            var start = _f.Play("5+M");
            var late = PressAfter(18, "5+U");
            Assert.AreEqual(start + 19, late);
            _f.Expect(late, Ev.Move(0, CommonMove.Stand));
            _f.Idle(10);
            CollectionAssert.IsEmpty(_f.TicksWith(Ev.Move(0, FollowUp), late, late + 10));
        }

        [Test]
        public void ConnectedMoveDoesNotWhiffCancel()
        {
            WalkIn();
            var start = _f.Play("5+M");
            _f.Idle(8);
            _f.Expect(start + 8, Ev.Hit(0, 1, HitLevel.Two, false, 30, 470), Ev.Move(1, CommonMove.Hitstun));
            // Five frozen ticks, then two more of the active pose: recovery starts eight ticks after the hit.
            _f.Idle(7);
            var press = _f.Play("5+U");
            Assert.AreEqual(start + 16, press);
            Assert.AreEqual(CombatPhase.Recovery, Move(0).Phase);
            Assert.IsTrue(Move(0).Has(MoveFlags.HitConfirmed));
            _f.Idle(20);
            CollectionAssert.IsEmpty(_f.TicksWith(Ev.Move(0, FollowUp), press, press + 20));
        }
    }
}
