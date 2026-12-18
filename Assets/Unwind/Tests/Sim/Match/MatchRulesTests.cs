using NUnit.Framework;

namespace Unwind.Sim.Tests.Match
{
    public class MatchRulesTests
    {
        static Health Hp(float current, float max = 500) => new() { Current = current, Max = max };

        static MatchState Fighting(int timer = 100) => new() { Phase = MatchPhase.Fighting, Round = 1, TimerTicks = timer, LastRoundWinner = -1, MatchWinner = -1 };

        [Test]
        public void DefaultConfigIsFirstToTwoWith99SecondRounds()
        {
            var stage = SimFixtures.Stage();
            var config = MatchRules.DefaultConfig(stage, 7);
            Assert.AreEqual(2, config.FirstTo);
            Assert.AreEqual(99 * 60, config.RoundTicks);
            Assert.AreEqual(7u, config.Seed);
            Assert.AreEqual(stage.MaxSeparation, config.Stage.MaxSeparation);
        }

        [Test]
        public void StageDefaultsFollowTheCameraWalls()
        {
            var halfFrustum = System.Math.Tan(System.Math.PI / 6) * 16 / 9 * 6.5;
            Assert.AreEqual(2 * (halfFrustum - 0.3), StageDefaults.MaxSeparation, 1e-3);
            Assert.AreEqual(-20f, StageDefaults.MinX);
            Assert.AreEqual(20f, StageDefaults.MaxX);
        }

        [Test]
        public void BeginMatchClearsEverythingAndFights()
        {
            var match = new MatchState { Phase = MatchPhase.Starting, Round = 3, RoundsP1 = 1, RoundsP2 = 2, HitstopTicks = 4, LastRoundWinner = 1, LastRoundReason = RoundEndReason.Timeout, MatchWinner = 1, Tick = 9 };
            match = MatchRules.BeginMatch(match);
            Assert.AreEqual(MatchPhase.Fighting, match.Phase);
            Assert.AreEqual(0, match.Round);
            Assert.AreEqual(0, match.RoundsP1 + match.RoundsP2);
            Assert.AreEqual(0, match.HitstopTicks);
            Assert.AreEqual(-1, match.LastRoundWinner);
            Assert.AreEqual(RoundEndReason.None, match.LastRoundReason);
            Assert.AreEqual(-1, match.MatchWinner);
            Assert.AreEqual(9u, match.Tick);
        }

        [Test]
        public void BeginRoundCountsTheRoundFillsTheTimerAndClearsHitstop()
        {
            var match = MatchRules.BeginRound(new MatchState { Round = 1, HitstopTicks = 20 }, 5940);
            Assert.AreEqual(2, match.Round);
            Assert.AreEqual(5940, match.TimerTicks);
            Assert.AreEqual(0, match.HitstopTicks);
        }

        [Test]
        public void HitstopFreezesWhileItLasts()
        {
            var match = MatchRules.CountHitstop(new MatchState { HitstopTicks = 1 });
            Assert.IsTrue(match.Frozen);
            Assert.AreEqual(0, match.HitstopTicks);
            match = MatchRules.CountHitstop(match);
            Assert.IsFalse(match.Frozen);
            Assert.AreEqual(0, match.HitstopTicks);
        }

        [Test]
        public void LongerHitstopWins()
        {
            Assert.AreEqual(20, MatchRules.ExtendHitstop(20, 5));
            Assert.AreEqual(20, MatchRules.ExtendHitstop(5, 20));
        }

        [Test]
        public void KnockoutWinnerChecksPlayerOneFirst()
        {
            Assert.AreEqual(-1, MatchRules.KnockoutWinner(Hp(1), Hp(1)));
            Assert.AreEqual(1, MatchRules.KnockoutWinner(Hp(0), Hp(1)));
            Assert.AreEqual(0, MatchRules.KnockoutWinner(Hp(1), Hp(0)));
            Assert.AreEqual(1, MatchRules.KnockoutWinner(Hp(0), Hp(0)));
        }

        [Test]
        public void TimeoutGoesToTheHigherFractionAndTiesToPlayerOne()
        {
            Assert.AreEqual(0, MatchRules.TimeoutWinner(Hp(300), Hp(200)));
            Assert.AreEqual(1, MatchRules.TimeoutWinner(Hp(200), Hp(300)));
            Assert.AreEqual(0, MatchRules.TimeoutWinner(Hp(250), Hp(250)));
            Assert.AreEqual(1, MatchRules.TimeoutWinner(Hp(100, 200), Hp(300, 500)));
        }

        [Test]
        public void TimerRunsOutAtZero()
        {
            var match = MatchRules.CountTimer(Fighting(2));
            Assert.IsFalse(MatchRules.TimedOut(match));
            Assert.IsTrue(MatchRules.TimedOut(MatchRules.CountTimer(match)));
        }

        [Test]
        public void RoundIsOverOnKnockoutOrTimeWhileFighting()
        {
            Assert.IsFalse(MatchRules.RoundOver(Fighting(), Hp(1), Hp(1)));
            Assert.IsTrue(MatchRules.RoundOver(Fighting(), Hp(0), Hp(1)));
            Assert.IsTrue(MatchRules.RoundOver(Fighting(), Hp(1), Hp(0)));
            Assert.IsTrue(MatchRules.RoundOver(Fighting(0), Hp(1), Hp(1)));
            var over = Fighting(0);
            over.Phase = MatchPhase.Over;
            Assert.IsFalse(MatchRules.RoundOver(over, Hp(0), Hp(1)));
        }

        [Test]
        public void EndRoundAwardsTheRound()
        {
            var match = MatchRules.EndRound(Fighting(), 1, RoundEndReason.Knockout, 2);
            Assert.AreEqual(1, match.RoundsP2);
            Assert.AreEqual(1, match.LastRoundWinner);
            Assert.AreEqual(RoundEndReason.Knockout, match.LastRoundReason);
            Assert.AreEqual(MatchPhase.Fighting, match.Phase);
            Assert.AreEqual(-1, match.MatchWinner);
        }

        [Test]
        public void EndRoundDecidesTheMatchAtFirstTo()
        {
            var match = Fighting();
            match.RoundsP1 = 1;
            match = MatchRules.EndRound(match, 0, RoundEndReason.Timeout, 2);
            Assert.AreEqual(2, match.RoundsP1);
            Assert.AreEqual(0, match.MatchWinner);
            Assert.AreEqual(MatchPhase.Over, match.Phase);
        }

        [Test]
        public void RoundAndMatchEventsCarryTheirPayload()
        {
            var match = Fighting();
            match.RoundsP2 = 1;
            match = MatchRules.EndRound(match, 1, RoundEndReason.Timeout, 2);
            var round = MatchEvents.RoundEnded(match);
            Assert.AreEqual(SimEventKind.RoundEnded, round.Kind);
            Assert.AreEqual(1, round.Slot);
            Assert.AreEqual(2, round.A);
            Assert.AreEqual((int)RoundEndReason.Timeout, round.B);
            var ended = MatchEvents.MatchEnded(match);
            Assert.AreEqual(SimEventKind.MatchEnded, ended.Kind);
            Assert.AreEqual(1, ended.Slot);
            Assert.AreEqual(0, ended.A);
            Assert.AreEqual(2, ended.B);
            Assert.AreEqual(3, MatchEvents.RoundStarted(3).A);
        }

        [Test]
        public void RoundResetPutsFightersFacingEachOtherAtRest()
        {
            var left = RoundReset.Body(-2.5f, 2.5f, 1);
            var right = RoundReset.Body(2.5f, -2.5f, 1);
            Assert.AreEqual(1, left.Facing);
            Assert.AreEqual(-1, right.Facing);
            Assert.AreEqual(1f, left.Position.y);
            Assert.IsTrue(left.Grounded);
            Assert.AreEqual(1f, left.GravityScale);
            Assert.AreEqual(1f, left.FrictionScale);

            var move = RoundReset.Move();
            Assert.AreEqual(-1, move.MoveId);
            Assert.AreEqual(-1, move.LastMoveId);
            Assert.IsTrue(move.CanTurn);

            var cursor = RoundReset.Cursor(new InputCursor { Head = 7, Count = 40 });
            Assert.AreEqual(7, cursor.Head);
            Assert.AreEqual(0, cursor.Count);
        }
    }
}
