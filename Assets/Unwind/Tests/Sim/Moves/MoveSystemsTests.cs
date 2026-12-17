using NUnit.Framework;
using Unity.Entities;
using Unwind.Content;

namespace Unwind.Sim.Tests.Moves
{
    /// <summary>
    /// The move systems in a world with input recording and nothing else; the hit and kinematics
    /// modules are stood in for by setting their components by hand.
    /// </summary>
    public class MoveSystemsTests
    {
        SimWorld _sim;
        BlobAssetReference<MoveSetBlob> _moves;

        [SetUp]
        public void SetUp()
        {
            _moves = Redeemer.BuildMoves();
            _sim = new SimWorld(default, Redeemer.Stats, Redeemer.Stats)
                .Add<SimInputGroup, InputRecordSystem>()
                .Add<SimCombatGroup, MoveAdvanceSystem>()
                .Add<SimCombatGroup, MoveSelectSystem>()
                .Add<SimCombatGroup, HitReactSystem>()
                .Add<SimMotionGroup, LandingSystem>();
            MoveSetup.Attach(_sim, 0, _moves);
            MoveSetup.Attach(_sim, 1, _moves);
            var state = _sim.State;
            state.Phase = MatchPhase.Fighting;
            _sim.Set(_sim.Match, state);
        }

        [TearDown]
        public void TearDown()
        {
            _sim.Dispose();
            _moves.Dispose();
        }

        Entity P1 => _sim.Fighter(0);

        MoveState Move(int slot = 0) => _sim.Get<MoveState>(_sim.Fighter(slot));

        void Step(Direction direction = Direction.Neutral, Buttons buttons = Buttons.None)
        {
            _sim.Entities.GetBuffer<SimEvent>(_sim.Match).Clear();
            _sim.SetInput(0, direction, buttons);
            _sim.Step();
        }

        void SetLanded(bool landed)
        {
            var body = _sim.Get<Body>(P1);
            body.Landed = landed;
            _sim.Set(P1, body);
        }

        void Steps(int count, Direction direction = Direction.Neutral)
        {
            for (var i = 0; i < count; i++) Step(direction);
        }

        [Test]
        public void ANewRoundEntersTheStandAndReportsIt()
        {
            _sim.Entities.GetBuffer<HitMemory>(P1).Add(new HitMemory { HitId = 1, VictimSlot = 1 });
            Step();
            Assert.AreEqual((int)CommonMove.Stand, Move(0).MoveId);
            Assert.AreEqual((int)CommonMove.Stand, Move(1).MoveId);
            var events = _sim.Events;
            Assert.AreEqual(2, events.Length);
            Assert.AreEqual((SimEventKind.MoveStarted, (byte)0, 0), (events[0].Kind, events[0].Slot, events[0].A));
            Assert.AreEqual((byte)1, events[1].Slot);
            Assert.AreEqual(0, _sim.Entities.GetBuffer<HitMemory>(P1).Length, "a move start forgets the hits of the last move");
        }

        [Test]
        public void HoldingForwardWalks()
        {
            Step();
            Step(Direction.Forward);
            Assert.AreEqual((int)CommonMove.ForwardWalk, Move().MoveId);
            Assert.AreEqual((int)CommonMove.Stand, Move(1).MoveId);
        }

        [Test]
        public void LightPunchRunsItsFrameDataAndReturnsToTheStand()
        {
            Step();
            Step(Direction.Neutral, Buttons.Light);
            Assert.AreEqual(Redeemer.LightPunch, Move().MoveId);
            Steps(6);
            Assert.AreEqual(CombatPhase.Active, Move().Phase);
            Assert.IsTrue(_sim.Get<ActiveHit>(P1).Enabled);
            Steps(8);
            Assert.AreEqual(Redeemer.LightPunch, Move().MoveId);
            Step();
            Assert.AreEqual((int)CommonMove.Stand, Move().MoveId, "the punch occupies 15 ticks");
        }

        [Test]
        public void ADealtHitOpensGatlingsAndPlaysTheHitSound()
        {
            Step();
            Step(Direction.Neutral, Buttons.Light);
            Steps(6);
            _sim.Set(P1, new HitSignals { DealtHit = true });
            Step();
            _sim.Set(P1, default(HitSignals));
            Assert.IsTrue(Move().Has(MoveFlags.HitConfirmed));
            var events = _sim.Events;
            Assert.AreEqual(1, events.Length);
            Assert.AreEqual((SimEventKind.Sound, (byte)0, 0), (events[0].Kind, events[0].Slot, events[0].A));
            Step(Direction.Neutral, Buttons.Light);
            Assert.AreEqual(Redeemer.LightPunch, Move().MoveId, "gatling into itself");
            Assert.AreEqual(0, Move().Frame);
        }

        [Test]
        public void APendingHitStartsHitstunWhichCountsDown()
        {
            Step();
            _sim.Set(P1, new Stun { PendingHit = true, Ticks = 9, Level = HitLevel.Two });
            Step();
            Assert.AreEqual((int)CommonMove.Hitstun, Move().MoveId);
            Assert.AreEqual(CombatPhase.Hitstun, Move().Phase);
            Assert.AreEqual(5100u, Move().PoseId);
            var stun = _sim.Get<Stun>(P1);
            Assert.IsFalse(stun.PendingHit);
            Assert.AreEqual(9, stun.TicksLeft);
            Steps(3, Direction.Forward);
            Assert.AreEqual(6, _sim.Get<Stun>(P1).TicksLeft);
            Assert.AreEqual((int)CommonMove.Hitstun, Move().MoveId, "no walking out of hitstun");
            Steps(5);
            Assert.AreEqual(1, _sim.Get<Stun>(P1).TicksLeft);
            Step();
            Assert.AreEqual((int)CommonMove.Stand, Move().MoveId);
            Assert.AreEqual(0, _sim.Get<Stun>(P1).TicksLeft);
        }

        [Test]
        public void APendingBlockStartsBlockstun()
        {
            Step();
            _sim.Set(P1, new Stun { PendingBlock = true, Ticks = 5, Level = HitLevel.One });
            Step();
            Assert.AreEqual((int)CommonMove.Blockstun, Move().MoveId);
            Assert.AreEqual(CombatPhase.Blockstun, Move().Phase);
        }

        [Test]
        public void JumpingThenLandingGoesThroughJumpLand()
        {
            Step();
            Step(Direction.Up);
            Assert.AreEqual((int)CommonMove.JumpPre, Move().MoveId);
            Steps(3, Direction.Up);
            Assert.AreEqual((int)CommonMove.Jump, Move().MoveId, "the squat ends airborne and the jump takes over");
            Assert.AreEqual(Posture.Airborne, Move().Posture);

            SetLanded(true);
            Step();
            Assert.AreEqual((int)CommonMove.JumpLand, Move().MoveId);
            Assert.IsTrue(Move().Has(MoveFlags.Iasa));

            SetLanded(false);
            var state = Move();
            state.Posture = Posture.Standing;
            _sim.Set(P1, state);
            Step();
            Assert.AreEqual((int)CommonMove.Stand, Move().MoveId, "the landing gives way to the stand at once, as before");
        }
    }
}
