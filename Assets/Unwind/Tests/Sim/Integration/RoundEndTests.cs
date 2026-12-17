using NUnit.Framework;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>
    /// How a round ends, from controller input: on time with either player ahead or level, with a hit on
    /// the last tick of the timer, and by a double knockout. Every 5AtkP lands from the spawn distance.
    /// </summary>
    public class RoundEndTests
    {
        const int Startup = 6;
        const int Hitstop = 5;
        const int RoundTicks = 99 * 60;

        RedeemerAssets _assets;
        ScriptedFight _f;
        uint _roundStart;

        [OneTimeSetUp]
        public void Build() => _assets = new RedeemerAssets();

        [OneTimeTearDown]
        public void Dispose() => _assets.Dispose();

        [SetUp]
        public void SetUp()
        {
            _f = new ScriptedFight(_assets);
            _f.Sim.StartMatch();
            _roundStart = _f.Idle(1);
            Assert.AreEqual(RoundTicks - 1, _f.State.TimerTicks);
        }

        [TearDown]
        public void TearDown() => _f.Dispose();

        float Health(int slot) => _f.Get<Health>(slot).Current;

        /// <summary>
        /// Plays the punches, then waits for the timer. It counts every tick from the round start but for
        /// the tick of the hit and its frozen ticks, so the round ends that many ticks late.
        /// </summary>
        uint TimeOutAfter(string p1, string p2)
        {
            _f.Play(p1, p2);
            var timeout = _roundStart + RoundTicks - 1 + 1 + Hitstop;
            _f.Idle((int)(timeout - _f.State.Tick - 1));
            CollectionAssert.IsEmpty(_f.TicksWith("RoundEnded", _roundStart, timeout - 1));
            Assert.AreEqual(1, _f.State.TimerTicks);
            _f.Idle(1);
            Assert.AreEqual(0, _f.State.TimerTicks);
            return timeout;
        }

        [Test]
        public void TimeoutWithPlayerOneAheadGoesToPlayerOne()
        {
            var timeout = TimeOutAfter("5+L 5*7", "");
            Assert.AreEqual(480f, Health(1));
            _f.Expect(timeout, Ev.RoundEnded(0, 1, RoundEndReason.Timeout));
            Assert.AreEqual(1, _f.State.RoundsP1);
            Assert.AreEqual(0, _f.State.RoundsP2);
        }

        [Test]
        public void TimeoutWithPlayerTwoAheadGoesToPlayerTwo()
        {
            var timeout = TimeOutAfter("", "5+L 5*7");
            Assert.AreEqual(480f, Health(0));
            _f.Expect(timeout, Ev.RoundEnded(1, 1, RoundEndReason.Timeout));
            Assert.AreEqual(0, _f.State.RoundsP1);
            Assert.AreEqual(1, _f.State.RoundsP2);
        }

        [Test]
        public void TimeoutWithEqualHealthAfterATradeGoesToPlayerOne()
        {
            var timeout = TimeOutAfter("5+L 5*7", "5+L 5*7");
            Assert.AreEqual(480f, Health(0));
            Assert.AreEqual(480f, Health(1));
            _f.Expect(timeout, Ev.RoundEnded(0, 1, RoundEndReason.Timeout));
            Assert.AreEqual(0, _f.State.LastRoundWinner);
        }

        [Test]
        public void HitOnTheLastTickOfTheTimerDecidesTheTimeout()
        {
            while (_f.State.TimerTicks > Startup + 1) _f.Idle(1);
            var press = _f.Play("5", "5+L");
            _f.Idle(Startup - 1);
            Assert.AreEqual(1, _f.State.TimerTicks, "a tick left: without the hit the round would end in the next step, level, for player one");

            var hit = _f.Idle(1);
            Assert.AreEqual(press + Startup, hit);
            _f.Expect(hit, Ev.Hit(1, 0, HitLevel.One, false, 20, 480), Ev.Move(0, CommonMove.Hitstun), Ev.Sound(1, 0));
            Assert.AreEqual(1, _f.State.TimerTicks, "no timer on the tick a hit lands");
            Assert.AreEqual(MatchPhase.Fighting, _f.State.Phase);

            var frozen = _f.Idle(Hitstop);
            CollectionAssert.IsEmpty(_f.TicksWith("", frozen, frozen + Hitstop - 1));
            Assert.AreEqual(1, _f.State.TimerTicks);
            var timeout = _f.Idle(1);
            _f.Expect(timeout, Ev.RoundEnded(1, 1, RoundEndReason.Timeout));
            Assert.AreEqual(hit + Hitstop + 1, timeout);
        }

        [Test]
        public void DoubleKnockoutGoesToPlayerTwo()
        {
            const string Trade = "5+L 5*29";
            for (var trade = 1; trade < 25; trade++)
            {
                var press = _f.Play(Trade, Trade);
                var left = 500 - 20 * trade;
                Assert.AreEqual(Ev.Hit(0, 1, HitLevel.One, false, 20, left), _f.EventsAt(press + Startup)[0], $"trade {trade}");
                Assert.AreEqual(Ev.Hit(1, 0, HitLevel.One, false, 20, left), _f.EventsAt(press + Startup)[1], $"trade {trade}");
            }

            var last = _f.Play($"5+L 5*{Startup - 1}", $"5+L 5*{Startup - 1}");
            var knockout = _f.Idle(1);
            Assert.AreEqual(last + Startup, knockout);
            _f.Expect(knockout,
                Ev.Hit(0, 1, HitLevel.One, false, 20, 0), Ev.Hit(1, 0, HitLevel.One, false, 20, 0),
                Ev.Sound(0, 0), Ev.Move(0, CommonMove.Hitstun), Ev.Sound(1, 0), Ev.Move(1, CommonMove.Hitstun),
                Ev.RoundEnded(1, 1, RoundEndReason.Knockout));
            Assert.AreEqual(0, _f.State.RoundsP1);
            Assert.AreEqual(1, _f.State.RoundsP2);
            Assert.AreEqual(RoundEndReason.Knockout, _f.State.LastRoundReason);

            var next = _f.Idle(1);
            StringAssert.StartsWith(Ev.RoundStarted(2), _f.EventsAt(next)[0]);
            Assert.AreEqual(500f, Health(0));
            Assert.AreEqual(500f, Health(1));
        }
    }
}
