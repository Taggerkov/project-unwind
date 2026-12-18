using System.Collections.Generic;
using UnityEngine.UI;

namespace Unwind.UI
{
    /// <summary>What a screen may ask of <see cref="UIManager"/> while it is shown.</summary>
    internal interface IMenuContext
    {
        /// <summary>The players on the screen, in arrival order.</summary>
        IReadOnlyList<MenuPlayer> Players { get; }

        /// <summary>Moves the shared selection; for <see cref="CursorMode.Shared"/> screens.</summary>
        void SetSharedSelection(Selectable selectable);

        /// <summary>Moves one player's selection; for <see cref="CursorMode.PerPlayer"/> screens.</summary>
        void SetSelection(int playerId, Selectable selectable);

        /// <summary>Turns a player's menu input and cursor on or off; for <see cref="CursorMode.PerPlayer"/> screens.</summary>
        void SetPlayerEnabled(int playerId, bool enabled);
    }
}
