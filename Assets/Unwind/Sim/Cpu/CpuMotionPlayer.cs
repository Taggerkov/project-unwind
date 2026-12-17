namespace Unwind.Sim
{
    /// <summary>Where the CPU is in the motion it plays.</summary>
    public struct CpuMotionPlayback
    {
        /// <summary>Motion played.</summary>
        public Motion Motion;
        /// <summary>Index of the current step in <see cref="CpuMotionTable"/>.</summary>
        public byte Step;
        /// <summary>Ticks left in the current step; 0 when nothing plays.</summary>
        public byte TicksLeft;
        /// <summary>Facing when the motion started; the whole motion is played for it.</summary>
        public sbyte Facing;

        /// <summary>True while ticks of the motion remain.</summary>
        public readonly bool Playing => TicksLeft > 0;
    }

    /// <summary>Plays a motion from <see cref="CpuMotionTable"/> one direction per tick.</summary>
    public static class CpuMotionPlayer
    {
        /// <summary>The playback of <paramref name="motion"/> from its first step, for a fighter facing <paramref name="facing"/>.</summary>
        public static CpuMotionPlayback Start(Motion motion, sbyte facing) => new()
        {
            Motion = motion,
            TicksLeft = CpuMotionTable.Step(motion, 0).Ticks,
            Facing = facing,
        };

        /// <summary>
        /// The screen-space direction of this tick, and whether this is the motion's last tick (when its
        /// buttons are pressed). Neutral when nothing plays.
        /// </summary>
        public static Direction Advance(ref CpuMotionPlayback playback, out bool last)
        {
            last = false;
            if (!playback.Playing) return Direction.Neutral;
            var direction = Directions.Mirror(CpuMotionTable.Step(playback.Motion, playback.Step).Direction, playback.Facing);
            if (--playback.TicksLeft == 0)
            {
                playback.Step++;
                playback.TicksLeft = CpuMotionTable.Step(playback.Motion, playback.Step).Ticks;
                last = playback.TicksLeft == 0;
            }
            return direction;
        }
    }
}
