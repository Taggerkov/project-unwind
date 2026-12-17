using NUnit.Framework;
using Unity.Mathematics;

namespace Unwind.Sim.Tests.Match
{
    public class MatchFlowTests
    {
        SimWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = SimFixtures.World()
                .Add<SimBeginGroup, MatchBeginSystem>()
                .Add<SimCombatGroup, PlannedHitSystem>()
                .Add<SimCombatGroup, KnockoutSystem>()
                .Add<SimMotionGroup, RoundTimerSystem>();
            for (var slot = 0; slot < 2; slot++) _world.Entities.AddComponent<PlannedHit>(_world.Fighter(slot));
        }

        [TearDown]
        public void TearDown() => _world.Dispose();

        SimEventKind[] Kinds()
        {
            var events = _world.Events;
            var kinds = new SimEventKind[events.Length];
            for (var i = 0; i < kinds.Length; i++) kinds[i] = events[i].Kind;
            return kinds;
        }

        void KnockOut(int slot, int hitstop = 0) =>
            _world.Set(_world.Fighter(slot), new PlannedHit { Due = true, Damage = 1000, Hitstop = hitstop });

        [Test]
        public void IdleWorldOnlyCountsTicks()
        {
            _world.Step();
            Assert.AreEqual(1u, _world.State.Tick);
            Assert.AreEqual(MatchPhase.Idle, _world.State.Phase);
            Assert.AreEqual(0, _world.Events.Length);
        }

        [Test]
        public void StartingBeginsMatchAndRoundOne()
        {
            _world.StartMatch();
            _world.Step();
            var state = _world.State;
            Assert.AreEqual(MatchPhase.Fighting, state.Phase);
            Assert.AreEqual(1, state.Round);
            Assert.AreEqual(5940 - 1, state.TimerTicks, "the timer runs in the step that starts the round");
            CollectionAssert.AreEqual(new[] { SimEventKind.MatchStarted, SimEventKind.RoundStarted }, Kinds());
            Assert.AreEqual(1, _world.Events[1].A);
        }

        [Test]
        public void RoundStartResetsFighters()
        {
            var fighter = _world.Fighter(1);
            _world.Set(fighter, new Health { Current = 10, Max = 500 });
            _world.Set(fighter, new Body { Position = new float2(9, 3), FreeVelocity = new float2(4, 4), GravityScale = 0, UngroundTicks = 3, Facing = 1 });
            _world.Set(fighter, new MoveState { MoveId = 4, LastMoveId = 2, Phase = CombatPhase.Active, Posture = Posture.Airborne, AirActionsUsed = 1 });
            _world.Set(fighter, new ActiveHit { Enabled = true, HitId = 3 });
            _world.Set(fighter, new Stun { PendingHit = true, Ticks = 9 });
            _world.Set(fighter, new InputCursor { Head = 5, Count = 30 });
            _world.Entities.GetBuffer<HitMemory>(fighter).Add(new HitMemory { HitId = 1 });

            _world.StartMatch();
            _world.Step();

            Assert.AreEqual(500f, _world.Get<Health>(fighter).Current);
            var body = _world.Get<Body>(fighter);
            Assert.AreEqual(new float2(-SimFixtures.SpawnX, 0), body.Position);
            Assert.AreEqual(float2.zero, body.FreeVelocity);
            Assert.AreEqual(1f, body.GravityScale);
            Assert.AreEqual(0, body.UngroundTicks);
            Assert.AreEqual(-1, body.Facing);
            Assert.IsTrue(body.Grounded);
            var move = _world.Get<MoveState>(fighter);
            Assert.AreEqual(-1, move.MoveId);
            Assert.AreEqual(-1, move.LastMoveId);
            Assert.AreEqual(Posture.Standing, move.Posture);
            Assert.AreEqual(0, move.AirActionsUsed);
            Assert.IsTrue(move.Has(MoveFlags.TurningEnabled));
            Assert.IsFalse(_world.Get<ActiveHit>(fighter).Enabled);
            Assert.IsFalse(_world.Get<Stun>(fighter).PendingHit);
            Assert.AreEqual(0, _world.Get<InputCursor>(fighter).Count);
            Assert.AreEqual(5, _world.Get<InputCursor>(fighter).Head);
            Assert.AreEqual(0, _world.Entities.GetBuffer<HitMemory>(fighter).Length);
            Assert.AreEqual(1, _world.Get<Body>(_world.Fighter(0)).Facing);
        }

        [Test]
        public void StepClearsSignalsOfTheLastStep()
        {
            var fighter = _world.Fighter(0);
            _world.Set(fighter, new HitSignals { TookHit = true, DamageTaken = 5 });
            var body = _world.Get<Body>(fighter);
            body.Landed = true;
            _world.Set(fighter, body);
            _world.Step();
            Assert.IsFalse(_world.Get<HitSignals>(fighter).TookHit);
            Assert.IsFalse(_world.Get<Body>(fighter).Landed);
        }

        [Test]
        public void KnockoutEndsTheRoundAndTheNextStepStartsTheNext()
        {
            _world.StartMatch();
            _world.Step();
            KnockOut(1);
            var timer = _world.State.TimerTicks;
            _world.Step();

            var state = _world.State;
            Assert.AreEqual(1, state.RoundsP1);
            Assert.AreEqual(0, state.LastRoundWinner);
            Assert.AreEqual(RoundEndReason.Knockout, state.LastRoundReason);
            Assert.AreEqual(timer, state.TimerTicks, "the timer stops in the knockout tick");
            CollectionAssert.AreEqual(new[] { SimEventKind.RoundEnded }, Kinds());

            _world.Step();
            Assert.AreEqual(2, _world.State.Round);
            Assert.AreEqual(500f, _world.Get<Health>(_world.Fighter(1)).Current);
            CollectionAssert.AreEqual(new[] { SimEventKind.RoundStarted }, Kinds());
        }

        [Test]
        public void DoubleKnockoutGoesToPlayerTwo()
        {
            _world.StartMatch();
            _world.Step();
            KnockOut(0);
            KnockOut(1);
            _world.Step();
            Assert.AreEqual(1, _world.State.LastRoundWinner);
        }

        [Test]
        public void SecondRoundWinEndsTheMatch()
        {
            _world.StartMatch();
            _world.Step();
            KnockOut(0);
            _world.Step();
            _world.Step();
            KnockOut(0);
            _world.Step();

            var state = _world.State;
            Assert.AreEqual(MatchPhase.Over, state.Phase);
            Assert.AreEqual(1, state.MatchWinner);
            Assert.AreEqual(2, state.RoundsP2);
            CollectionAssert.AreEqual(new[] { SimEventKind.RoundEnded, SimEventKind.MatchEnded }, Kinds());

            _world.Step();
            Assert.AreEqual(2, _world.State.Round, "no round after the match");
            Assert.AreEqual(0, _world.Events.Length);
        }

        [Test]
        public void TimeoutTieGoesToPlayerOne()
        {
            _world.StartMatch();
            _world.Step();
            var state = _world.State;
            state.TimerTicks = 1;
            _world.Set(_world.Match, state);
            _world.Step();

            state = _world.State;
            Assert.AreEqual(0, state.TimerTicks);
            Assert.AreEqual(1, state.RoundsP1);
            Assert.AreEqual(RoundEndReason.Timeout, state.LastRoundReason);
            Assert.AreEqual((int)RoundEndReason.Timeout, _world.Events[0].B);

            _world.Step();
            Assert.AreEqual(2, _world.State.Round);
        }

        [Test]
        public void TimeoutGoesToTheHealthier()
        {
            _world.StartMatch();
            _world.Step();
            _world.Set(_world.Fighter(0), new Health { Current = 100, Max = 500 });
            var state = _world.State;
            state.TimerTicks = 1;
            _world.Set(_world.Match, state);
            _world.Step();
            Assert.AreEqual(1, _world.State.LastRoundWinner);
        }

        [Test]
        public void HitstopFreezesTheTimerAndCountsDown()
        {
            _world.StartMatch();
            _world.Step();
            var state = _world.State;
            state.HitstopTicks = 2;
            _world.Set(_world.Match, state);
            var timer = state.TimerTicks;

            _world.Step();
            Assert.IsTrue(_world.State.Frozen);
            Assert.AreEqual(1, _world.State.HitstopTicks);
            _world.Step();
            Assert.IsTrue(_world.State.Frozen);
            Assert.AreEqual(0, _world.State.HitstopTicks);
            Assert.AreEqual(timer, _world.State.TimerTicks);
            _world.Step();
            Assert.IsFalse(_world.State.Frozen);
            Assert.AreEqual(timer - 1, _world.State.TimerTicks);
        }

        [Test]
        public void NewRoundClearsHitstopLeftByTheKnockout()
        {
            _world.StartMatch();
            _world.Step();
            KnockOut(1, 20);
            _world.Step();
            Assert.AreEqual(1, _world.State.RoundsP1);
            Assert.AreEqual(20, _world.State.HitstopTicks);

            _world.Step();
            Assert.AreEqual(2, _world.State.Round);
            Assert.AreEqual(0, _world.State.HitstopTicks);
            Assert.IsFalse(_world.State.Frozen);
        }
    }
}
