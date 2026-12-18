using static Unwind.App.GameEffect;

namespace Unwind.App
{
    /// <summary>
    /// The game flow as a pure reducer: main menu, character select, loading, combat and back to the
    /// main menu. An event that does not apply to the current phase changes nothing.
    /// </summary>
    public static class GameFlow
    {
        static readonly GameEffect[] ToMainMenu = { PlayMenuMusic, ShowMainMenu };
        static readonly GameEffect[] ToCharacterSelect = { PlayMenuMusic, ShowCharacterSelect };
        static readonly GameEffect[] CombatToMainMenu = { EndSession, PlayMenuMusic, ShowMainMenu };
        static readonly GameEffect[] CombatToCharacterSelect = { EndSession, PlayMenuMusic, ShowCharacterSelect };
        static readonly GameEffect[] Load = { LoadSession };
        static readonly GameEffect[] CombatToLoad = { EndSession, LoadSession };
        static readonly GameEffect[] Begin = { PlayCombatMusic, StartMatch };
        static readonly GameEffect[] Close = { Quit };

        /// <summary>The state after <paramref name="flowEvent"/> and the effects that carry it out.</summary>
        public static GameTransition Reduce(GameFlowState state, GameFlowEvent flowEvent) => flowEvent.Kind switch
        {
            GameFlowEventKind.Started when state.Phase == GamePhase.Boot => Go(GamePhase.MainMenu, ToMainMenu),
            GameFlowEventKind.PlayRequested => RequestCharacterSelect(state),
            GameFlowEventKind.QuitRequested when state.Phase == GamePhase.MainMenu => Go(GamePhase.Quitting, Close),
            GameFlowEventKind.EncounterChosen => ChooseEncounter(state, flowEvent),
            GameFlowEventKind.SessionLoaded when state.Phase == GamePhase.Loading => new(state with { Phase = GamePhase.Combat }, Begin),
            GameFlowEventKind.SessionFailed when state.Phase == GamePhase.Loading => Go(GamePhase.MainMenu, ToMainMenu),
            GameFlowEventKind.MatchOver when state.Phase == GamePhase.Combat => Go(GamePhase.MainMenu, CombatToMainMenu),
            _ => GameTransition.None(state),
        };

        /// <summary>
        /// The game state proclaimed to telemetry for a phase: <c>mainmenu</c>, <c>characterselect</c> or
        /// <c>combat</c>; null for a phase that keeps the previous one (loading among them).
        /// </summary>
        public static string ProclaimedName(GamePhase phase) => phase switch
        {
            GamePhase.MainMenu => "mainmenu",
            GamePhase.CharacterSelect => "characterselect",
            GamePhase.Combat => "combat",
            _ => null,
        };

        static GameTransition RequestCharacterSelect(in GameFlowState state) => state.Phase switch
        {
            GamePhase.MainMenu => Go(GamePhase.CharacterSelect, ToCharacterSelect),
            GamePhase.Combat => Go(GamePhase.CharacterSelect, CombatToCharacterSelect),
            _ => GameTransition.None(state),
        };

        static GameTransition ChooseEncounter(in GameFlowState state, in GameFlowEvent flowEvent) => state.Phase switch
        {
            GamePhase.MainMenu or GamePhase.CharacterSelect => new(new GameFlowState(GamePhase.Loading, flowEvent.Encounter), Load),
            GamePhase.Combat => new(new GameFlowState(GamePhase.Loading, flowEvent.Encounter), CombatToLoad),
            _ => GameTransition.None(state),
        };

        static GameTransition Go(GamePhase phase, GameEffect[] effects) => new(new GameFlowState(phase), effects);
    }
}
