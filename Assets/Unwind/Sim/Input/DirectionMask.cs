namespace Unwind.Sim
{
    /// <summary>Sets of directions as bit masks: bit n stands for numpad direction n, bit 0 for neutral.</summary>
    static class DirectionMask
    {
        public const ushort DownBack = 1 << 1;
        public const ushort Down = 1 << 2;
        public const ushort DownForward = 1 << 3;
        public const ushort Back = 1 << 4;
        public const ushort Forward = 1 << 6;
        public const ushort UpBack = 1 << 7;
        public const ushort Up = 1 << 8;
        public const ushort UpForward = 1 << 9;

        public const ushort AnyBack = DownBack | Back | UpBack;
        public const ushort AnyForward = DownForward | Forward | UpForward;
        public const ushort AnyDown = DownBack | Down | DownForward;
        public const ushort AnyUp = UpBack | Up | UpForward;

        /// <summary>The set holding only <paramref name="direction"/>.</summary>
        public static ushort Of(Direction direction) => (ushort)(1 << (int)direction);

        /// <summary>True when <paramref name="direction"/> is in <paramref name="mask"/>.</summary>
        public static bool Contains(ushort mask, Direction direction) => (mask & Of(direction)) != 0;
    }
}
