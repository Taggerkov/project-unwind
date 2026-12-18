namespace Unwind.Sim
{
    /// <summary>Rules of a match and its rounds: start, knockout, timeout, round wins and the match winner.</summary>
    public static class MatchRules
    {
        /// <summary>Rounds needed to win a match by default (best of three).</summary>
        public const int DefaultFirstTo = 2;

        /// <summary>Length of a round by default, in seconds.</summary>
        public const int DefaultRoundSeconds = 99;

        /// <summary>The standard rules on a given stage.</summary>
        public static MatchConfig DefaultConfig(StageBounds stage, uint seed) => new()
        {
            FirstTo = DefaultFirstTo,
            RoundTicks = DefaultRoundSeconds * MatchConfig.TicksPerSecond,
            Seed = seed,
            Stage = stage,
        };

        /// <summary>A match about to play its first round: no rounds won, no winners, no hitstop.</summary>
        public static MatchState BeginMatch(MatchState match)
        {
            match.Phase = MatchPhase.Fighting;
            match.Round = 0;
            match.TimerTicks = 0;
            match.HitstopTicks = 0;
            match.RoundsP1 = 0;
            match.RoundsP2 = 0;
            match.LastRoundWinner = -1;
            match.LastRoundReason = RoundEndReason.None;
            match.MatchWinner = -1;
            return match;
        }

        /// <summary>The next round: its number, a full timer and no hitstop left over.</summary>
        public static MatchState BeginRound(MatchState match, int roundTicks)
        {
            match.Round++;
            match.TimerTicks = roundTicks;
            match.HitstopTicks = 0;
            return match;
        }

        /// <summary>Whether the round in play has ended, by a depleted fighter or an expired timer, and the next one is due.</summary>
        public static bool RoundOver(in MatchState match, in Health p1, in Health p2) =>
            match.Phase == MatchPhase.Fighting && (match.TimerTicks <= 0 || p1.Depleted || p2.Depleted);

        /// <summary>Counts one hitstop tick down. The step is frozen when hitstop was left at its start.</summary>
        public static MatchState CountHitstop(MatchState match)
        {
            match.Frozen = match.HitstopTicks > 0;
            if (match.Frozen) match.HitstopTicks--;
            return match;
        }

        /// <summary>Extends hitstop to <paramref name="ticks"/>; the longer of overlapping hitstops wins.</summary>
        public static int ExtendHitstop(int current, int ticks) => ticks > current ? ticks : current;

        /// <summary>Counts the round timer down by one tick.</summary>
        public static MatchState CountTimer(MatchState match)
        {
            match.TimerTicks--;
            return match;
        }

        /// <summary>Whether the round timer has run out.</summary>
        public static bool TimedOut(in MatchState match) => match.TimerTicks <= 0;

        /// <summary>Slot that wins by knockout, or -1 when both stand. Player one is checked first, so a double knockout goes to player two.</summary>
        public static sbyte KnockoutWinner(in Health p1, in Health p2) => p1.Depleted ? (sbyte)1 : p2.Depleted ? (sbyte)0 : (sbyte)-1;

        /// <summary>Slot that wins on time: the higher health fraction, ties to player one.</summary>
        public static sbyte TimeoutWinner(in Health p1, in Health p2) => p2.Fraction > p1.Fraction ? (sbyte)1 : (sbyte)0;

        /// <summary>Awards the round; when the winner reaches <paramref name="firstTo"/> rounds the match is decided and over.</summary>
        public static MatchState EndRound(MatchState match, sbyte winner, RoundEndReason reason, int firstTo)
        {
            if (winner == 0) match.RoundsP1++;
            else match.RoundsP2++;
            match.LastRoundWinner = winner;
            match.LastRoundReason = reason;
            if (match.Rounds(winner) >= firstTo)
            {
                match.MatchWinner = winner;
                match.Phase = MatchPhase.Over;
            }
            return match;
        }
    }
}
