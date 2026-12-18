using System.Collections.Generic;

namespace Unwind.App
{
    /// <summary>Who drives each fighter when a match starts.</summary>
    public static class ControllerRules
    {
        /// <summary>
        /// Controllers of both slots from the joined players, in slot order: two players play versus;
        /// one player is player one against the CPU; with nobody joined, player one stands idle against the CPU.
        /// </summary>
        /// <param name="players">Player indices of the joined players, in slot order.</param>
        public static (SlotControl PlayerOne, SlotControl PlayerTwo) Assign(IReadOnlyList<int> players) => players.Count switch
        {
            0 => (SlotControl.Idle, SlotControl.Cpu),
            1 => (SlotControl.Of(players[0]), SlotControl.Cpu),
            _ => (SlotControl.Of(players[0]), SlotControl.Of(players[1])),
        };
    }
}
