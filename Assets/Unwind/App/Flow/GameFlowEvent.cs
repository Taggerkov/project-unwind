using Unwind.Data;

namespace Unwind.App
{
    /// <summary>An input to <see cref="GameFlow.Reduce"/>.</summary>
    /// <param name="Kind">What happened.</param>
    /// <param name="Encounter">The chosen encounter; set for <see cref="GameFlowEventKind.EncounterChosen"/> only.</param>
    public readonly record struct GameFlowEvent(GameFlowEventKind Kind, CombatEncounterData Encounter = default)
    {
        /// <summary>An event that carries nothing but its kind.</summary>
        public static implicit operator GameFlowEvent(GameFlowEventKind kind) => new(kind);

        /// <summary>The event of a chosen encounter.</summary>
        public static GameFlowEvent Chosen(in CombatEncounterData encounter) => new(GameFlowEventKind.EncounterChosen, encounter);
    }
}
