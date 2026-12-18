using Unwind.Data;

namespace Unwind.App
{
    /// <summary>The state of the game flow.</summary>
    /// <param name="Phase">Where the game is.</param>
    /// <param name="Encounter">The encounter being loaded or played; default outside <see cref="GamePhase.Loading"/> and <see cref="GamePhase.Combat"/>.</param>
    public readonly record struct GameFlowState(GamePhase Phase, CombatEncounterData Encounter = default)
    {
        /// <summary>The state before the flow starts.</summary>
        public static GameFlowState Initial => new(GamePhase.Boot);
    }
}
