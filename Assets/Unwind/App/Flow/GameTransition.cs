using System;
using System.Collections.Generic;

namespace Unwind.App
{
    /// <summary>The result of <see cref="GameFlow.Reduce"/>: the next state and the effects to perform, in order.</summary>
    /// <param name="State">The next state.</param>
    /// <param name="Effects">What the shell must do, in order; empty when the event changed nothing.</param>
    public readonly record struct GameTransition(GameFlowState State, IReadOnlyList<GameEffect> Effects)
    {
        /// <summary>No change: the same state and no effect.</summary>
        public static GameTransition None(in GameFlowState state) => new(state, Array.Empty<GameEffect>());
    }
}
