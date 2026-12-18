using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>Who drives a fighter: a joined player (by player index), the CPU, or nobody.</summary>
    /// <param name="Kind">The kind of controller.</param>
    /// <param name="Player">Player index of the driving player; -1 unless <paramref name="Kind"/> is <see cref="ControllerKind.Player"/>.</param>
    public readonly record struct SlotControl(ControllerKind Kind, int Player = -1)
    {
        /// <summary>Nobody: the fighter stands idle.</summary>
        public static SlotControl Idle => new(ControllerKind.None);

        /// <summary>The CPU.</summary>
        public static SlotControl Cpu => new(ControllerKind.Cpu);

        /// <summary>The joined player with player index <paramref name="player"/>.</summary>
        public static SlotControl Of(int player) => new(ControllerKind.Player, player);
    }
}
