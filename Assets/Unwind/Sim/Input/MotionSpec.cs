namespace Unwind.Sim
{
    /// <summary>The kinds of motion; each is recognised by one search in <see cref="MotionSearch"/>.</summary>
    enum MotionFamily : byte { Invalid, Free, Held, Disallow, Charge, Sequence, Circle, DoubleTap }

    /// <summary>One row of the motion table: how a motion is recognised, how it scores and the direction it enters with.</summary>
    readonly struct MotionSpec
    {
        public readonly MotionFamily Family;
        /// <summary>Held and Disallow: the directions tested. Charge: the directions charged. DoubleTap: the tapped direction.</summary>
        public readonly ushort Directions;
        /// <summary>Charge: the directions that release the charge.</summary>
        public readonly ushort Release;
        /// <summary>Sequence: up to four steps of 16 bits each, the newest step in the lowest bits.</summary>
        public readonly ulong Steps;
        /// <summary>Priority of the motion among matching inputs, before buttons are counted.</summary>
        public readonly int Score;
        /// <summary>Direction a move entered with this motion records. Circle takes the current direction instead.</summary>
        public readonly Direction Entry;

        MotionSpec(MotionFamily family, int score, Direction entry, ushort directions = 0, ushort release = 0, ulong steps = 0)
        {
            Family = family;
            Score = score;
            Entry = entry;
            Directions = directions;
            Release = release;
            Steps = steps;
        }

        /// <summary>The table row of <paramref name="motion"/>.</summary>
        public static MotionSpec Of(Motion motion) => motion switch
        {
            Motion.None => new MotionSpec(MotionFamily.Free, 0, Direction.Neutral),

            Motion.Held4 => Held(DirectionMask.Back, Direction.Back),
            Motion.Held6 => Held(DirectionMask.Forward, Direction.Forward),
            Motion.Held2 => Held(DirectionMask.Down, Direction.Down),
            Motion.Held8 => Held(DirectionMask.Up, Direction.Up),
            Motion.HeldAnyBack => Held(DirectionMask.AnyBack, Direction.Neutral),
            Motion.HeldAnyForward => Held(DirectionMask.AnyForward, Direction.Neutral),
            Motion.HeldAnyDown => Held(DirectionMask.AnyDown, Direction.Neutral),
            Motion.HeldAnyUp => Held(DirectionMask.AnyUp, Direction.Neutral),

            Motion.DisallowAnyBack => Disallow(DirectionMask.AnyBack),
            Motion.DisallowAnyForward => Disallow(DirectionMask.AnyForward),
            Motion.DisallowAnyDown => Disallow(DirectionMask.AnyDown),
            Motion.DisallowAnyUp => Disallow(DirectionMask.AnyUp),

            Motion.Charge46 => Charge(DirectionMask.AnyBack, DirectionMask.AnyForward, Direction.Forward),
            Motion.Charge64 => Charge(DirectionMask.AnyForward, DirectionMask.AnyBack, Direction.Back),
            Motion.Charge28 => Charge(DirectionMask.AnyDown, DirectionMask.AnyUp, Direction.Up),
            Motion.Charge82 => Charge(DirectionMask.AnyUp, DirectionMask.AnyDown, Direction.Down),

            Motion.QuarterForward => Sequence(20, Direction.Forward,
                DirectionMask.Forward, DirectionMask.DownForward, DirectionMask.AnyDown),
            Motion.QuarterBack => Sequence(20, Direction.Back,
                DirectionMask.Back, DirectionMask.DownBack, DirectionMask.AnyDown),
            Motion.DragonPunch => Sequence(20, Direction.DownForward,
                DirectionMask.Forward | DirectionMask.DownForward, DirectionMask.Down, DirectionMask.Forward),
            Motion.ReverseDragonPunch => Sequence(20, Direction.DownBack,
                DirectionMask.Back | DirectionMask.DownBack, DirectionMask.Down, DirectionMask.Back),
            Motion.HalfForward => Sequence(30, Direction.Forward,
                DirectionMask.Forward | DirectionMask.DownForward, DirectionMask.AnyDown,
                DirectionMask.DownBack | DirectionMask.Back, DirectionMask.Back),
            Motion.HalfBack => Sequence(30, Direction.Back,
                DirectionMask.Back | DirectionMask.DownBack, DirectionMask.AnyDown,
                DirectionMask.DownForward | DirectionMask.Forward, DirectionMask.Forward),

            Motion.FullCircle => new MotionSpec(MotionFamily.Circle, 40, Direction.Neutral),

            Motion.DoubleTap4 => DoubleTap(Direction.Back),
            Motion.DoubleTap6 => DoubleTap(Direction.Forward),
            Motion.DoubleTap2 => DoubleTap(Direction.Down),
            Motion.DoubleTap8 => DoubleTap(Direction.Up),

            _ => default,
        };

        static MotionSpec Held(ushort directions, Direction entry) =>
            new MotionSpec(MotionFamily.Held, 10, entry, directions);

        static MotionSpec Disallow(ushort directions) =>
            new MotionSpec(MotionFamily.Disallow, 5, Direction.Neutral, directions);

        static MotionSpec Charge(ushort charge, ushort release, Direction entry) =>
            new MotionSpec(MotionFamily.Charge, 25, entry, charge, release);

        static MotionSpec Sequence(int score, Direction entry, ushort newest, ushort second, ushort third, ushort fourth = 0) =>
            new MotionSpec(MotionFamily.Sequence, score, entry,
                steps: newest | (ulong)second << 16 | (ulong)third << 32 | (ulong)fourth << 48);

        static MotionSpec DoubleTap(Direction tap) =>
            new MotionSpec(MotionFamily.DoubleTap, 15, tap, DirectionMask.Of(tap));
    }
}
