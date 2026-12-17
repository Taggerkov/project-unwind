using System.Linq;
using NUnit.Framework;
using Unwind.Content;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>What runs in which step: frozen ticks, the tick a hit lands, trades, time, facing.</summary>
    public class StepOrderTests
    {
        RedeemerAssets _assets;
        ScriptedFight _f;

        [SetUp]
        public void SetUp()
        {
            _assets = new RedeemerAssets();
            _f = new ScriptedFight(_assets);
            _f.Sim.StartMatch();
        }

        [TearDown]
        public void TearDown()
        {
            _f.Dispose();
            _assets.Dispose();
        }

        /// <summary>Walks player one into contact and lands a 5L; returns the tick of the hit.</summary>
        uint LandLightPunch()
        {
            _f.Play("6*90");
            var press = _f.Play("5+L 5*6");
            var hit = press + 6;
            Assert.AreEqual(hit, _f.State.Tick);
            Assert.IsTrue(_f.EventsAt(hit)[0].StartsWith("Hit p1"), string.Join(", ", _f.EventsAt(hit)));
            return hit;
        }

        /// <summary>
        /// Parts every step opens by clearing (events, hit signals, the landing and take-off flags of
        /// <see cref="Body"/>), the match clock, and the input record: all a frozen tick may change.
        /// </summary>
        static bool FrozenTickMayChange(string part) =>
            part.Contains(".Input") || part.StartsWith("match.MatchState") || part.StartsWith("match.SimEvent")
            || part.EndsWith(".HitSignals") || part.EndsWith(".Body");

        [Test]
        public void FrozenTicksRecordInputAndNothingElse()
        {
            LandLightPunch();
            for (var i = 0; i < 5; i++)
            {
                var before = WorldState.Read(_f.Sim);
                var state = _f.State;
                var cursor = _f.Get<InputCursor>(0);
                var bodies = new[] { _f.Get<Body>(0), _f.Get<Body>(1) };
                var tick = _f.Play("6+L", "4+M");

                var after = WorldState.Read(_f.Sim);
                for (var p = 0; p < before.Count; p++)
                    if (!FrozenTickMayChange(before[p].Name))
                        CollectionAssert.AreEqual(before[p].Bytes, after[p].Bytes, $"frozen tick {tick}: {before[p].Name}");
                for (var slot = 0; slot < 2; slot++)
                {
                    var body = _f.Get<Body>(slot);
                    body.Landed = bodies[slot].Landed;
                    body.LeftGround = bodies[slot].LeftGround;
                    Assert.AreEqual(bodies[slot], body, $"frozen tick {tick}: p{slot + 1} body");
                }
                _f.Expect(tick);

                var now = _f.State;
                Assert.AreEqual(state.Tick + 1, now.Tick);
                Assert.AreEqual(state.HitstopTicks - 1, now.HitstopTicks);
                Assert.IsTrue(now.Frozen);
                Assert.AreEqual(state.TimerTicks, now.TimerTicks);
                Assert.AreEqual((cursor.Head + 1) % InputView.Capacity, _f.Get<InputCursor>(0).Head, "the input ring still records");
                Assert.AreEqual(Buttons.Light, _f.Buffer<InputSample>(0)[_f.Get<InputCursor>(0).Head].Held);
            }
            _f.Idle(1);
            Assert.IsFalse(_f.State.Frozen);
        }

        [Test]
        public void TickOfAHitRunsCombatButNotMotionOrTimer()
        {
            _f.Play("6*90");
            _f.Play("5+L 5*5");
            var bodies = (_f.Get<Body>(0), _f.Get<Body>(1));
            var timer = _f.State.TimerTicks;
            var hit = _f.Idle(1);
            _f.Expect(hit, Ev.Hit(0, 1, HitLevel.One, false, 20, 480), Ev.Sound(0, 0), Ev.Move(1, CommonMove.Hitstun));
            Assert.AreEqual(timer, _f.State.TimerTicks);
            Assert.AreEqual(bodies.Item1.Position, _f.Get<Body>(0).Position);
            Assert.AreEqual(bodies.Item2.Position, _f.Get<Body>(1).Position);
            Assert.AreEqual(CombatPhase.Hitstun, _f.Get<MoveState>(1).Phase, "moves, boxes, hits and reactions ran");
            Assert.AreEqual(1, _f.Buffer<HitMemory>(0).Length);
        }

        [Test]
        public void SimultaneousHitsTradeWithPlayerOneResolvedFirst()
        {
            _f.Play("6*80");
            Assert.AreEqual(1f, _f.Get<Body>(1).Position.x - _f.Get<Body>(0).Position.x, 1e-4f);
            var press = _f.Play("5+L 5*6", "5+L 5*6");
            var hit = press + 6;
            var events = _f.EventsAt(hit);
            Assert.AreEqual(Ev.Hit(0, 1, HitLevel.One, false, 20, 480), events[0]);
            Assert.AreEqual(Ev.Hit(1, 0, HitLevel.One, false, 20, 480), events[1]);
            Assert.AreEqual(480f, _f.Get<Health>(0).Current);
            Assert.AreEqual(480f, _f.Get<Health>(1).Current);
            Assert.AreEqual(CombatPhase.Hitstun, _f.Get<MoveState>(0).Phase);
            Assert.AreEqual(CombatPhase.Hitstun, _f.Get<MoveState>(1).Phase);
            Assert.AreEqual(5, _f.State.HitstopTicks);
        }

        [Test]
        public void IdleMatchGoesToPlayerOneOnTiedTimeouts()
        {
            for (var round = 1; round <= 2; round++)
            {
                var start = _f.Idle(1);
                StringAssert.StartsWith(round == 1 ? Ev.MatchStarted() : Ev.RoundStarted(round), _f.EventsAt(start)[0]);
                var end = start + 99 * 60 - 1;
                _f.Idle((int)(end - start));
                var expected = round == 1
                    ? new[] { Ev.RoundEnded(0, 1, RoundEndReason.Timeout) }
                    : new[] { Ev.RoundEnded(0, 2, RoundEndReason.Timeout), Ev.MatchEnded(0, 2, 0) };
                _f.Expect(end, expected);
            }
            Assert.AreEqual(MatchPhase.Over, _f.State.Phase);
            Assert.AreEqual(0, _f.State.MatchWinner);
        }

        [Test]
        public void JumpingOverTheOpponentTurnsBothAround()
        {
            _f.Play("6*90");
            var jump = _f.Play("9");
            _f.Idle(3);
            Assert.IsFalse(_f.Get<Body>(0).Grounded, "three ticks of squat, then the jump");
            var fall = 0;
            while (!_f.Get<Body>(0).Grounded && fall++ < 200) _f.Idle(1);
            Assert.AreEqual(1, _f.Get<Body>(0).Facing, "no turning in the air or on the landing tick");
            var landed = _f.State.Tick;
            _f.Expect(landed, Ev.Landed(0), Ev.Move(0, CommonMove.JumpLand));
            Assert.AreEqual(1, _f.Get<Body>(1).Facing, "the grounded opponent turned while player one was in the air");
            _f.Expect(_f.Idle(1), Ev.Move(0, CommonMove.Stand));
            Assert.IsTrue(_f.Get<Body>(0).Grounded);
            Assert.Greater(_f.Get<Body>(0).Position.x, _f.Get<Body>(1).Position.x, "player one landed on the far side");
            Assert.AreEqual(-1, _f.Get<Body>(0).Facing);
            Assert.AreEqual(1, _f.Get<Body>(1).Facing);
            Assert.Less(jump, landed);
        }
    }
}
