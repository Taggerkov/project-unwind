using UnityEngine;
using UnityEngine.UI;

namespace Unwind.UI
{
    /// <summary>How a screen's cursors behave.</summary>
    internal enum CursorMode : byte
    {
        /// <summary>One selection shared by every player, mirrored onto each player's event system.</summary>
        Shared,
        /// <summary>One cursor per player, shown as a single two-colour cursor while both rest on the same element.</summary>
        PerPlayer,
    }

    /// <summary>
    /// A menu screen shown by <see cref="UIManager"/>. A screen renders its state and reacts to submits;
    /// players, cursors, action maps and sounds are the manager's.
    /// </summary>
    public abstract class MenuScreen
    {
        internal abstract CursorMode CursorMode { get; }

        /// <summary>Where the cursor objects are created: the screen's canvas.</summary>
        internal abstract Transform CursorParent { get; }

        /// <summary>Shows the screen in its initial state.</summary>
        internal abstract void Enter(IMenuContext context);

        /// <summary>Hides the screen and stops anything it runs.</summary>
        internal abstract void Exit();

        /// <summary>The element a player focuses on arriving when no selection of theirs is held.</summary>
        internal abstract Selectable DefaultSelectable(int playerId);

        /// <summary>Called after a player arrives on or leaves the screen.</summary>
        internal virtual void PlayersChanged() { }

        /// <summary>Called when a player confirms the element they have selected.</summary>
        internal abstract void Submitted(int playerId, Selectable selectable);
    }
}
