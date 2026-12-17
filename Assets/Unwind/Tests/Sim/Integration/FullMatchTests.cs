using NUnit.Framework;
using Unity.Mathematics;
using Unwind.Content;
using Unwind.Data;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// One match from the request to the decision, driven only by controller input per tick: round one
    /// by knockout after a tour of the moves, round two on time, round three and the match by knockout.
    /// Frame data, damage, stun and hitstop are the Redeemer's; each expectation names the rule it follows.
    /// </summary>
    public class FullMatchTests
    {
        /// <summary>Startup of 5L and of every rekka hit: two poses of three ticks before the active pose.</summary>
        const int Startup = 6;

        /// <summary>Ticks of a 5L press cycle that gatlings into the next 5L on the first tick after the hitstop.</summary>
        const string PunchCycle = "5+L 5*11";

        RedeemerAssets _assets;
        ScriptedFight _f;

        [SetUp]
        public void SetUp()
        {
            _assets = new RedeemerAssets();
            _f = new ScriptedFight(_assets);
        }

        [TearDown]
        public void TearDown()
        {
            _f.Dispose();
            _assets.Dispose();
        }

        Body Body(int slot) => _f.Get<Body>(slot);
        MoveState Move(int slot) => _f.Get<MoveState>(slot);
        float HealthOf(int slot) => _f.Get<Health>(slot).Current;

        [Test]
        public void MatchFromStartToDecision()
        {
            _f.Sim.StartMatch();
            RoundStart(_f.Play("5", "5"), 1);
            var p2Health = 500f;

            WalkIn();
            p2Health = LightPunchHits(p2Health);
            BlockedPunch(p2Health);
            p2Health = RekkaChainLaunches(p2Health);
            JumpsWithOneAirAction();
            RunAndBackDash();
            KnockOut(p2Health, winnerRounds: 1, decidesMatch: false);

            RoundStart(_f.State.Tick + 1, 2, _f.Play("5", "5"));
            TimeOut();

            RoundStart(_f.State.Tick + 1, 3, _f.Play("5", "5"));
            KnockOut(500, winnerRounds: 2, decidesMatch: true);
            NothingMovesAfterTheMatch();
        }

        void RoundStart(uint tick, int round) => RoundStart(tick, round, tick);

        /// <summary>A round begins in the step after the last one ended, with both fighters as at the start of a match.</summary>
        void RoundStart(uint expected, int round, uint tick)
        {
            Assert.AreEqual(expected, tick);
            var events = round == 1
                ? new[] { Ev.MatchStarted(), Ev.RoundStarted(1) }
                : new[] { Ev.RoundStarted(round) };
            _f.Expect(tick, events.Concat(Ev.Move(0, CommonMove.Stand), Ev.Move(1, CommonMove.Stand)));

            var state = _f.State;
            Assert.AreEqual(MatchPhase.Fighting, state.Phase);
            Assert.AreEqual(round, state.Round);
            Assert.AreEqual(99 * 60 - 1, state.TimerTicks, "the timer counts in the step that starts the round");
            Assert.AreEqual(0, state.HitstopTicks);
            Assert.IsFalse(state.Frozen);
            for (var slot = 0; slot < 2; slot++)
            {
                var body = Body(slot);
                Assert.AreEqual(new float2(slot == 0 ? SimFixtures.SpawnX : -SimFixtures.SpawnX, 0), body.Position, $"p{slot + 1} spawn");
                Assert.AreEqual(float2.zero, body.FreeVelocity, $"p{slot + 1} velocity");
                Assert.AreEqual(slot == 0 ? 1 : -1, body.Facing, $"p{slot + 1} facing");
                Assert.IsTrue(body.Grounded);
                Assert.AreEqual(500f, HealthOf(slot));
                var move = Move(slot);
                Assert.AreEqual((int)CommonMove.Stand, move.MoveId);
                Assert.AreEqual(CombatPhase.Neutral, move.Phase);
                Assert.AreEqual(Posture.Standing, move.Posture);
                Assert.AreEqual(0, move.AirActionsUsed);
                Assert.AreEqual(default(Stun), _f.Get<Stun>(slot));
                Assert.IsFalse(_f.Get<ActiveHit>(slot).Enabled);
                Assert.IsEmpty(_f.Buffer<HitMemory>(slot));
                Assert.AreEqual(0, _f.Get<InputCursor>(slot).Count, "input history flushed");
            }
        }

        /// <summary>Walking forward drives the free velocity to the walk speed and ground friction takes its share, as in the old controller.</summary>
        void WalkIn()
        {
            var walk = _f.Play("6*30", "5*30");
            _f.Expect(walk, Ev.Move(0, CommonMove.ForwardWalk));
            var stats = Redeemer.Stats;
            Assert.AreEqual(stats.ForwardWalkSpeed - stats.GroundFriction * MatchConfig.TickSeconds, Body(0).FreeVelocity.x, 1e-4f);
            Assert.Greater(Body(0).Position.x, SimFixtures.SpawnX + 1.5f);
            Assert.AreEqual(-SimFixtures.SpawnX, Body(1).Position.x);
        }

        /// <summary>5L: 20 damage, 9 hitstun, 5 hitstop that freezes both fighters and the timer, 2.5 knockback away from the attacker.</summary>
        float LightPunchHits(float p2Health)
        {
            var press = _f.Play("5+L 5*4");
            _f.Expect(press, Ev.Move(0, Redeemer.LightPunch));
            _f.Idle(1);
            var bodies = (Body(0), Body(1));
            var timer = _f.State.TimerTicks;

            var hit = _f.Idle(1);
            Assert.AreEqual(press + Startup, hit);
            p2Health -= 20;
            _f.Expect(hit, Ev.Hit(0, 1, HitLevel.One, false, 20, p2Health), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(5, _f.State.HitstopTicks);
            Assert.IsFalse(_f.State.Frozen);
            Assert.AreEqual(timer, _f.State.TimerTicks, "no timer on the tick a hit lands");
            Assert.AreEqual(bodies.Item1.Position, Body(0).Position, "no kinematics on the tick a hit lands");
            Assert.AreEqual(bodies.Item2.Position, Body(1).Position, "no kinematics on the tick a hit lands");
            Assert.AreEqual(2.5f, Body(1).FreeVelocity.x, "knockback away from the attacker");
            Assert.AreEqual(CombatPhase.Hitstun, Move(1).Phase);
            Assert.AreEqual(9, _f.Get<Stun>(1).TicksLeft);
            Assert.AreEqual(PoseIds.Damage(HitLevel.One), Move(1).PoseId);
            Assert.IsTrue(Move(0).Has(MoveFlags.HitConfirmed));

            for (var left = 4; left >= 0; left--)
            {
                var frozen = _f.Idle(1);
                Assert.IsTrue(_f.State.Frozen, $"tick {frozen} frozen");
                Assert.AreEqual(left, _f.State.HitstopTicks);
                _f.Expect(frozen);
                Assert.AreEqual(timer, _f.State.TimerTicks);
                Assert.AreEqual(bodies.Item2.Position, Body(1).Position);
            }

            _f.Idle(1);
            Assert.IsFalse(_f.State.Frozen);
            Assert.AreEqual(timer - 1, _f.State.TimerTicks);
            Assert.Greater(Body(1).Position.x, bodies.Item2.Position.x, "knockback moves the victim once the freeze is over");
            Assert.AreEqual(p2Health, HealthOf(1));
            _f.Idle(15);
            return p2Health;
        }

        /// <summary>Holding back (screen right for player two) while able to block blocks: no damage, blockstun, block knockback, recoil.</summary>
        void BlockedPunch(float p2Health)
        {
            var press = _f.Play("5+L 5*5", "6*6");
            _f.Expect(press, Ev.Move(0, Redeemer.LightPunch), Ev.Move(1, CommonMove.BackWalk));
            Assert.AreEqual(0f, Body(0).FreeVelocity.x, "player one stands still before the recoil");

            var block = _f.Play("5", "6");
            Assert.AreEqual(press + Startup, block);
            _f.Expect(block, Ev.Blocked(0, 1, HitLevel.One), Ev.Move(1, CommonMove.Blockstun));
            Assert.AreEqual(p2Health, HealthOf(1), "no chip damage");
            Assert.AreEqual(2, _f.State.HitstopTicks);
            Assert.AreEqual(CombatPhase.Blockstun, Move(1).Phase);
            Assert.AreEqual(5, _f.Get<Stun>(1).TicksLeft);
            Assert.AreEqual(PoseIds.Block(HitLevel.One), Move(1).PoseId);
            Assert.AreEqual(-1.5f, Body(0).FreeVelocity.x, "recoil along the attacker's facing");
            Assert.IsTrue(Move(0).Has(MoveFlags.HitConfirmed), "a blocked hit opens the gatlings too");
            _f.Play("5*20", "6*6");
        }

        /// <summary>
        /// 214L from standing range: the stick passes through the crouch transitions, the rekka starts within
        /// the button leniency, and its follow-ups, input during the hitstop, start on the first tick after it.
        /// The third hit launches: level five, 20 hitstop, the victim leaves the ground once the freeze is over.
        /// </summary>
        float RekkaChainLaunches(float p2Health)
        {
            _f.Play("6*90");
            Assert.AreEqual(1f, Body(1).Position.x - Body(0).Position.x, 1e-4f, "walking stops at body contact");

            var motion = _f.Play("2 1 4+L");
            _f.Expect(motion, Ev.Move(0, CommonMove.StandToCrouch));
            _f.Expect(motion + 1, Ev.Move(0, CommonMove.Crouch));
            _f.Expect(motion + 2, Ev.Move(0, CommonMove.CrouchToStand));
            var start = _f.Idle(1);
            _f.Expect(start, Ev.Move(0, Redeemer.Rekka1));

            foreach (var (move, next) in new[] { (Redeemer.Rekka1, Redeemer.Rekka2), (Redeemer.Rekka2, Redeemer.Rekka3) })
            {
                _f.Idle(Startup - 1);
                var hit = _f.Idle(1);
                p2Health -= 40;
                _f.Expect(hit, Ev.Hit(0, 1, HitLevel.One, false, 40, p2Health), Ev.Move(1, CommonMove.Hitstun));
                Assert.AreEqual(25, _f.Get<Stun>(1).TicksLeft);
                _f.Play("5 2 1 4+L 5");
                Assert.IsTrue(_f.State.Frozen, "the follow-up is input during the freeze");
                Assert.AreEqual(move, Move(0).MoveId);
                start = _f.Idle(1);
                _f.Expect(start, Ev.Move(0, next));
            }

            _f.Idle(Startup - 1);
            var launch = _f.Idle(1);
            p2Health -= 40;
            _f.Expect(launch, Ev.Hit(0, 1, HitLevel.Five, true, 40, p2Health), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(20, _f.State.HitstopTicks);
            Assert.AreEqual(new float2(2, 7), Body(1).FreeVelocity);
            Assert.AreEqual(1, Body(1).UngroundTicks);
            Assert.AreEqual(PoseIds.Damage(HitLevel.Five), Move(1).PoseId, "damage pose of the hit's level");

            _f.Idle(20);
            Assert.IsTrue(Body(1).Grounded, "still on the ground while frozen");
            _f.Idle(1);
            Assert.IsFalse(Body(1).Grounded);
            Assert.IsTrue(Body(1).LeftGround);
            Assert.AreEqual(Posture.Airborne, Move(1).Posture);

            var after = _f.Idle(120);
            var jump = _f.TicksWith(Ev.Move(1, CommonMove.Jump), after, after + 119);
            var landing = _f.TicksWith(Ev.Landed(1), after, after + 119);
            Assert.AreEqual(1, jump.Count, "hitstun ends in the air, where the jump move takes over");
            Assert.AreEqual(1, landing.Count);
            Assert.Less(jump[0], landing[0]);
            _f.Expect(landing[0], Ev.Landed(1), Ev.Move(1, CommonMove.JumpLand));
            return p2Health;
        }

        /// <summary>A jump takes three ticks of squat; one air action per jump; landing gives it back.</summary>
        void JumpsWithOneAirAction()
        {
            var jump = _f.Play("8 5*2");
            _f.Expect(jump, Ev.Move(0, CommonMove.JumpPre));
            var takeOff = _f.Idle(1);
            _f.Expect(takeOff, Ev.Move(0, CommonMove.Jump));
            Assert.IsTrue(Body(0).LeftGround);
            Assert.AreEqual(Posture.Airborne, Move(0).Posture);

            var dash = _f.Play("6 5 6");
            _f.Expect(dash + 2, Ev.Move(0, Redeemer.AirForwardDash));
            Assert.AreEqual(1, Move(0).AirActionsUsed);
            Assert.AreEqual(float2.zero, Body(0).FreeVelocity, "the air dash halts momentum and hovers");
            var dashTicks = 0;
            while (Move(0).MoveId != (int)CommonMove.Jump && dashTicks++ < 60) _f.Idle(1);
            _f.Expect(_f.State.Tick, Ev.Move(0, CommonMove.Jump));
            Assert.IsFalse(Body(0).Grounded, "the dash ends in the air");

            var again = _f.Play("6 5 6 5 4 5 4");
            CollectionAssert.IsEmpty(_f.TicksWith("MoveStarted p1", again, again + 6), "no second air action");
            Assert.IsFalse(Body(0).Grounded, "still in the air after the refused dashes");
            Assert.AreEqual(1, Move(0).AirActionsUsed);

            var fall = _f.Idle(90);
            var landing = _f.TicksWith(Ev.Landed(0), fall, fall + 89);
            Assert.AreEqual(1, landing.Count);
            _f.Expect(landing[0], Ev.Landed(0), Ev.Move(0, CommonMove.JumpLand));
            Assert.AreEqual(0, Move(0).AirActionsUsed, "landing gives the air action back");

            _f.Play("8 5*8");
            var back = _f.Play("4 5 4");
            _f.Expect(back + 2, Ev.Move(0, Redeemer.AirBackDash));
            Assert.AreEqual(1, Move(0).AirActionsUsed);
            _f.Idle(90);
            Assert.IsTrue(Body(0).Grounded);
        }

        /// <summary>66 runs until 6 is let go; 44 hops back and lands.</summary>
        void RunAndBackDash()
        {
            var run = _f.Play("6 5 6*20");
            _f.Expect(run, Ev.Move(0, CommonMove.ForwardWalk));
            _f.Expect(run + 1, Ev.Move(0, CommonMove.Stand));
            _f.Expect(run + 2, Ev.Move(0, Redeemer.ForwardRun));
            Assert.AreEqual(Redeemer.ForwardRun, Move(0).MoveId);
            var stats = Redeemer.Stats;
            Assert.AreEqual(stats.ForwardDashSpeed - stats.GroundFriction * MatchConfig.TickSeconds, Body(0).FreeVelocity.x, 1e-4f);
            var release = _f.Idle(1);
            _f.Expect(release, Ev.Move(0, CommonMove.Stand));

            _f.Idle(20);
            var x = Body(0).Position.x;
            var dash = _f.Play("4 5 4");
            _f.Expect(dash + 2, Ev.Move(0, Redeemer.BackDash));
            var hop = _f.Idle(40);
            var landing = _f.TicksWith(Ev.Landed(0), hop, hop + 39);
            Assert.AreEqual(1, landing.Count);
            Assert.Less(Body(0).Position.x, x - 1);
            Assert.AreEqual((int)CommonMove.Stand, Move(0).MoveId);
        }

        /// <summary>5L chained by gatling until player two is out of health; the round ends in the step of the last hit.</summary>
        void KnockOut(float p2Health, int winnerRounds, bool decidesMatch)
        {
            _f.Play("6*60");
            var hits = (int)(p2Health / 20);
            for (var i = 0; i < hits - 1; i++)
            {
                var press = _f.Play(PunchCycle);
                p2Health -= 20;
                _f.Expect(press + Startup, Ev.Hit(0, 1, HitLevel.One, false, 20, p2Health), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
                if (i > 0) _f.Expect(press, Ev.Move(0, Redeemer.LightPunch));
            }

            var last = _f.Play("5+L 5*4");
            _f.Idle(1);
            var bodies = (Body(0), Body(1));
            var timer = _f.State.TimerTicks;
            var knockout = _f.Idle(1);
            Assert.AreEqual(last + Startup, knockout);
            var rounds = _f.State;
            var events = new[]
            {
                Ev.Hit(0, 1, HitLevel.One, false, 20, 0), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun),
                Ev.RoundEnded(0, winnerRounds, RoundEndReason.Knockout),
            };
            _f.Expect(knockout, decidesMatch ? events.Concat(Ev.MatchEnded(0, rounds.RoundsP1, rounds.RoundsP2)) : events);
            Assert.AreEqual(0f, HealthOf(1));
            Assert.AreEqual(winnerRounds, rounds.RoundsP1);
            Assert.AreEqual(0, rounds.LastRoundWinner);
            Assert.AreEqual(RoundEndReason.Knockout, rounds.LastRoundReason);
            Assert.AreEqual(decidesMatch ? MatchPhase.Over : MatchPhase.Fighting, rounds.Phase);
            Assert.AreEqual(decidesMatch ? 0 : -1, rounds.MatchWinner);
            Assert.AreEqual(timer, rounds.TimerTicks, "no timer on the knockout tick");
            Assert.AreEqual(bodies.Item2.Position, Body(1).Position, "no kinematics on the knockout tick");
        }

        /// <summary>Player two lands one 5L; at the end of the timer the higher health fraction wins the round.</summary>
        void TimeOut()
        {
            var roundStart = _f.State.Tick;
            var press = _f.Play("5*6", "5+L 5*5");
            var hit = _f.Idle(1);
            Assert.AreEqual(press + Startup, hit);
            // Reactions follow slot order, so the victim's in player one's slot comes before the attacker's sound.
            _f.Expect(hit, Ev.Hit(1, 0, HitLevel.One, false, 20, 480), Ev.Move(0, CommonMove.Hitstun), Ev.Sound(1, 0));
            Assert.AreEqual(-2.5f, Body(0).FreeVelocity.x, "knockback away from the attacker, screen left");

            // The timer counts every tick from the round start, but for the tick of the hit and its five frozen ticks.
            var timeout = roundStart + 99 * 60 - 1 + 6;
            _f.Idle((int)(timeout - _f.State.Tick - 1));
            CollectionAssert.IsEmpty(_f.TicksWith("RoundEnded", roundStart, timeout - 1));
            Assert.AreEqual(1, _f.State.TimerTicks);
            _f.Idle(1);
            _f.Expect(timeout, Ev.RoundEnded(1, 1, RoundEndReason.Timeout));
            Assert.AreEqual(1, _f.State.RoundsP1);
            Assert.AreEqual(1, _f.State.RoundsP2);
            Assert.AreEqual(MatchPhase.Fighting, _f.State.Phase);
        }

        /// <summary>Once the match is decided nothing but input recording runs.</summary>
        void NothingMovesAfterTheMatch()
        {
            var bodies = (Body(0), Body(1));
            var moves = (Move(0), Move(1));
            var cursor = _f.Get<InputCursor>(0);
            var after = _f.Play("6+L 5*9", "4+L 5*9");
            CollectionAssert.IsEmpty(_f.TicksWith("", after, after + 9));
            Assert.AreEqual(bodies, (Body(0), Body(1)));
            Assert.AreEqual(moves, (Move(0), Move(1)));
            Assert.AreEqual((cursor.Head + 10) % InputView.Capacity, _f.Get<InputCursor>(0).Head);
            Assert.AreEqual(MatchPhase.Over, _f.State.Phase);
        }
    }
}
