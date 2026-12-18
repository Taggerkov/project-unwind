using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>Fixed-rate tick accumulator, as a pure function.</summary>
    public static class TickClock
    {
        /// <summary>Most steps taken in one frame; time owed beyond them is dropped, so a long frame never snowballs.</summary>
        public const int MaxStepsPerFrame = 4;

        /// <summary>
        /// Adds a frame's time, scaled, to the accumulator and drains it in whole ticks of
        /// <see cref="MatchConfig.TickSeconds"/>, at most <see cref="MaxStepsPerFrame"/>. Whole ticks
        /// beyond the cap are dropped; the fraction of a tick is kept.
        /// </summary>
        /// <param name="accumulator">Seconds carried from the last frame.</param>
        /// <param name="deltaSeconds">Length of this frame.</param>
        /// <param name="timeScale">Speed of the game clock; 1 is real time.</param>
        public static TickAdvance Advance(float accumulator, float deltaSeconds, float timeScale)
        {
            var owed = accumulator + deltaSeconds * timeScale;
            var due = owed > 0 ? (int)(owed / MatchConfig.TickSeconds) : 0;
            var rest = owed - due * MatchConfig.TickSeconds;
            if (rest < 0) rest = 0;
            var steps = due < MaxStepsPerFrame ? due : MaxStepsPerFrame;
            return new TickAdvance(steps, rest, rest / MatchConfig.TickSeconds);
        }
    }
}
