namespace Unwind.Sim
{
    /// <summary>
    /// One backward search through the input history per motion family. Ticks are counted back
    /// from now (0); the anchor is the tick the motion is judged at.
    /// </summary>
    static class MotionSearch
    {
        /// <summary>The newest tick within the button leniency at which all of <paramref name="buttons"/> became held, or -1.</summary>
        public static int ButtonAnchor(in InputView view, Buttons buttons)
        {
            for (var t = 0; t <= MotionMatcher.ButtonLeniency; t++)
                if (HoldsAll(view.At(t), buttons) && !HoldsAll(view.At(t + 1), buttons))
                    return t;
            return -1;
        }

        /// <summary>True when the direction at <paramref name="ticksAgo"/> is in <paramref name="mask"/>.</summary>
        public static bool Holds(in InputView view, int ticksAgo, ushort mask) =>
            DirectionMask.Contains(mask, view.At(ticksAgo).Direction);

        /// <summary>Each step found at or before the previous one, the newest at or before the anchor, all within the motion window.</summary>
        public static bool Sequence(in InputView view, int anchor, ulong steps)
        {
            var from = anchor;
            var to = anchor + MotionMatcher.MotionWindow;
            for (; steps != 0; steps >>= 16)
            {
                var found = Find(view, (ushort)steps, from, to);
                if (found < 0) return false;
                from = found + 1;
            }
            return true;
        }

        /// <summary>
        /// The release held at the anchor, then at most <see cref="MotionMatcher.ChargeTransition"/> ticks of
        /// anything else, then the charge held for <see cref="MotionMatcher.ChargeTicks"/> ticks in a row.
        /// </summary>
        public static bool Charge(in InputView view, int anchor, ushort charge, ushort release)
        {
            if (!Holds(view, anchor, release)) return false;
            var start = anchor + 1;
            while (start <= anchor + MotionMatcher.ChargeTransition && !Holds(view, start, charge)) start++;
            var held = 0;
            while (held < MotionMatcher.ChargeTicks && Holds(view, start + held, charge)) held++;
            return held == MotionMatcher.ChargeTicks;
        }

        /// <summary>Up, forward, down and back each seen within the motion window from the anchor, in any order.</summary>
        public static bool Circle(in InputView view, int anchor)
        {
            var seen = 0;
            for (var t = anchor; t <= anchor + MotionMatcher.MotionWindow; t++)
                seen |= DirectionMask.Of(view.At(t).Direction);
            return (seen & DirectionMask.AnyUp) != 0 && (seen & DirectionMask.AnyForward) != 0
                && (seen & DirectionMask.AnyDown) != 0 && (seen & DirectionMask.AnyBack) != 0;
        }

        /// <summary>
        /// Two taps of <paramref name="tap"/> between ticks <paramref name="from"/> and <paramref name="to"/>:
        /// the newer tap, a gap of neutral only, then the older tap.
        /// </summary>
        public static bool DoubleTap(in InputView view, ushort tap, int from, int to)
        {
            var newer = Find(view, tap, from, to);
            if (newer < 0) return false;
            var gap = newer + 1;
            while (Holds(view, gap, tap)) gap++;
            var older = Find(view, tap, gap, to);
            return older >= 0 && NeutralBetween(view, gap, older);
        }

        /// <summary>True when <paramref name="tap"/> is held now and was not on the tick before.</summary>
        public static bool FreshTap(in InputView view, ushort tap) => Holds(view, 0, tap) && !Holds(view, 1, tap);

        static bool HoldsAll(in InputSample sample, Buttons buttons) => (sample.Held & buttons) == buttons;

        static int Find(in InputView view, ushort mask, int from, int to)
        {
            for (var t = from; t <= to; t++)
                if (Holds(view, t, mask))
                    return t;
            return -1;
        }

        static bool NeutralBetween(in InputView view, int from, int toExclusive)
        {
            for (var t = from; t < toExclusive; t++)
                if (view.At(t).Direction != Direction.Neutral)
                    return false;
            return true;
        }
    }
}
