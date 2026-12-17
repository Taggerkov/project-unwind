using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Recognises motion and button inputs in a fighter's input history, in character space.</summary>
    public static class MotionMatcher
    {
        /// <summary>Ticks back a button press may lie and still count; the motion is judged at that press.</summary>
        public const int ButtonLeniency = 3;
        /// <summary>Ticks back from the anchor within which a sequence or a full circle must fit.</summary>
        public const int MotionWindow = 20;
        /// <summary>Ticks back from the anchor within which both taps of a double tap must lie.</summary>
        public const int DoubleTapWindow = 12;
        /// <summary>Ticks a charge direction must be held in a row.</summary>
        public const int ChargeTicks = 30;
        /// <summary>Ticks of other directions allowed between the end of a charge and its release at the anchor.</summary>
        public const int ChargeTransition = 8;

        /// <summary>Without a button the earlier tap of a double tap is searched from the second tick back.</summary>
        const int FreshDoubleTapReach = DoubleTapWindow + 2;

        /// <summary>
        /// True when the input is given this tick. With no buttons the motion alone decides, judged now
        /// (a double tap must complete now). With buttons, all of them must have become held within
        /// <see cref="ButtonLeniency"/> ticks and the motion is judged at that tick.
        /// </summary>
        public static bool Matches(in InputView view, Motion motion, Buttons buttons)
        {
            var spec = MotionSpec.Of(motion);
            if (buttons == Buttons.None)
                return spec.Family == MotionFamily.DoubleTap
                    ? MotionSearch.FreshTap(view, spec.Directions) && MotionSearch.DoubleTap(view, spec.Directions, 0, FreshDoubleTapReach)
                    : MotionAt(view, spec, 0);
            var anchor = MotionSearch.ButtonAnchor(view, buttons);
            return anchor >= 0 && MotionAt(view, spec, anchor);
        }

        /// <summary>True when every one of <paramref name="buttons"/> (at least one) was let go this tick.</summary>
        public static bool Released(in InputView view, Buttons buttons) =>
            buttons != Buttons.None && (view.Current.Released & buttons) == buttons;

        /// <summary>True when <paramref name="direction"/> was held on the previous tick and is not now.</summary>
        public static bool Left(in InputView view, Direction direction) =>
            view.At(1).Direction == direction && view.Current.Direction != direction;

        /// <summary>Priority of an input among those that match: the motion's score plus one per button.</summary>
        public static int Specificity(Motion motion, Buttons buttons) =>
            MotionSpec.Of(motion).Score + math.countbits((int)buttons);

        /// <summary>The direction a move entered with <paramref name="motion"/> records; neutral for motions that name none.</summary>
        public static Direction EntryDirection(in InputView view, Motion motion)
        {
            var spec = MotionSpec.Of(motion);
            return spec.Family == MotionFamily.Circle ? view.Current.Direction : spec.Entry;
        }

        /// <summary>True for a motion that asks for input, false for None and the Disallow constraints.</summary>
        public static bool IsPositive(Motion motion) =>
            motion != Motion.None && MotionSpec.Of(motion).Family != MotionFamily.Disallow;

        static bool MotionAt(in InputView view, in MotionSpec spec, int anchor) => spec.Family switch
        {
            MotionFamily.Free => true,
            MotionFamily.Held => MotionSearch.Holds(view, anchor, spec.Directions),
            MotionFamily.Disallow => !MotionSearch.Holds(view, anchor, spec.Directions),
            MotionFamily.Charge => MotionSearch.Charge(view, anchor, spec.Directions, spec.Release),
            MotionFamily.Sequence => MotionSearch.Sequence(view, anchor, spec.Steps),
            MotionFamily.Circle => MotionSearch.Circle(view, anchor),
            MotionFamily.DoubleTap => MotionSearch.DoubleTap(view, spec.Directions, anchor, anchor + DoubleTapWindow),
            _ => false,
        };
    }
}
