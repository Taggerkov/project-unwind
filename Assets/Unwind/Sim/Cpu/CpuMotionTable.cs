namespace Unwind.Sim
{
    /// <summary>One step of a played motion: a direction in character space held for some ticks. Zero ticks ends the motion.</summary>
    public readonly struct CpuMotionStep
    {
        /// <summary>Direction held, 6 forward.</summary>
        public readonly Direction Direction;
        /// <summary>Ticks it is held; 0 past the last step.</summary>
        public readonly byte Ticks;

        /// <summary>A step holding <paramref name="direction"/> for <paramref name="ticks"/> ticks.</summary>
        public CpuMotionStep(Direction direction, byte ticks)
        {
            Direction = direction;
            Ticks = ticks;
        }
    }

    /// <summary>
    /// The direction steps the CPU plays for each motion, timed so that <see cref="MotionMatcher"/>
    /// recognises the motion on the last tick of the last step, when the buttons are pressed.
    /// </summary>
    public static class CpuMotionTable
    {
        /// <summary>Ticks a charge direction is held: <see cref="MotionMatcher.ChargeTicks"/> and a margin of five.</summary>
        const byte ChargeHold = MotionMatcher.ChargeTicks + 5;

        /// <summary>Step <paramref name="index"/> of <paramref name="motion"/>; zero ticks past its last step and for <see cref="Motion.None"/>.</summary>
        public static CpuMotionStep Step(Motion motion, int index) => motion switch
        {
            Motion.Held4 or Motion.HeldAnyBack => Of(index, S(Direction.Back, 1)),
            Motion.Held6 or Motion.HeldAnyForward => Of(index, S(Direction.Forward, 1)),
            Motion.Held2 or Motion.HeldAnyDown => Of(index, S(Direction.Down, 1)),
            Motion.Held8 or Motion.HeldAnyUp => Of(index, S(Direction.Up, 1)),
            Motion.DisallowAnyBack or Motion.DisallowAnyForward or Motion.DisallowAnyDown or Motion.DisallowAnyUp =>
                Of(index, S(Direction.Neutral, 1)),

            Motion.Charge46 => Of(index, S(Direction.Back, ChargeHold), S(Direction.Forward, 1)),
            Motion.Charge64 => Of(index, S(Direction.Forward, ChargeHold), S(Direction.Back, 1)),
            Motion.Charge28 => Of(index, S(Direction.Down, ChargeHold), S(Direction.Up, 1)),
            Motion.Charge82 => Of(index, S(Direction.Up, ChargeHold), S(Direction.Down, 1)),

            Motion.QuarterForward => Of(index, S(Direction.Down, 3), S(Direction.DownForward, 2), S(Direction.Forward, 1)),
            Motion.QuarterBack => Of(index, S(Direction.Down, 3), S(Direction.DownBack, 2), S(Direction.Back, 1)),
            Motion.DragonPunch => Of(index, S(Direction.Forward, 2), S(Direction.Down, 2), S(Direction.DownForward, 1)),
            Motion.ReverseDragonPunch => Of(index, S(Direction.Back, 2), S(Direction.Down, 2), S(Direction.DownBack, 1)),
            Motion.HalfForward => Of(index, S(Direction.Back, 3), S(Direction.DownBack, 2), S(Direction.Down, 2),
                S(Direction.DownForward, 2), S(Direction.Forward, 1)),
            Motion.HalfBack => Of(index, S(Direction.Forward, 3), S(Direction.DownForward, 2), S(Direction.Down, 2),
                S(Direction.DownBack, 2), S(Direction.Back, 1)),
            Motion.FullCircle => Of(index, S(Direction.Forward, 2), S(Direction.DownForward, 2), S(Direction.Down, 2),
                S(Direction.DownBack, 2), S(Direction.Back, 2), S(Direction.UpBack, 2), S(Direction.Up, 1)),

            Motion.DoubleTap4 => DoubleTap(index, Direction.Back),
            Motion.DoubleTap6 => DoubleTap(index, Direction.Forward),
            Motion.DoubleTap2 => DoubleTap(index, Direction.Down),
            Motion.DoubleTap8 => DoubleTap(index, Direction.Up),

            _ => default,
        };

        /// <summary>A tap, a neutral gap, and the second tap on its first tick, when a double tap without buttons completes.</summary>
        static CpuMotionStep DoubleTap(int index, Direction tap) =>
            Of(index, S(tap, 2), S(Direction.Neutral, 2), S(tap, 1));

        static CpuMotionStep S(Direction direction, byte ticks) => new(direction, ticks);

        static CpuMotionStep Of(int index, CpuMotionStep s0, CpuMotionStep s1 = default, CpuMotionStep s2 = default,
            CpuMotionStep s3 = default, CpuMotionStep s4 = default, CpuMotionStep s5 = default, CpuMotionStep s6 = default) => index switch
        {
            0 => s0, 1 => s1, 2 => s2, 3 => s3, 4 => s4, 5 => s5, 6 => s6,
            _ => default,
        };
    }
}
