using System;

namespace Unwind.UI
{
    /// <summary>Where the character select flow stands.</summary>
    public enum SelectionPhase : byte
    {
        /// <summary>Players pick the two characters.</summary>
        Combatants,
        /// <summary>One player picks the stage.</summary>
        Stage,
        /// <summary>Characters and stage are chosen; the encounter is ready.</summary>
        Done,
    }

    /// <summary>A set of players by index (bit 0 is player 0).</summary>
    [Flags]
    public enum PlayerMask : byte
    {
        /// <summary>No player.</summary>
        None = 0,
        /// <summary>Player 0 (player one).</summary>
        Player0 = 1,
        /// <summary>Player 1 (player two).</summary>
        Player1 = 2,
        /// <summary>Both players.</summary>
        Both = Player0 | Player1,
    }

    /// <summary>What happened on the character select screen.</summary>
    public enum SelectionEventKind : byte
    {
        /// <summary>A player confirmed a character.</summary>
        CombatantPicked,
        /// <summary>A player confirmed a stage.</summary>
        StagePicked,
    }

    /// <summary>One input to <see cref="SelectionFlow.Reduce"/>.</summary>
    /// <param name="Kind">What happened.</param>
    /// <param name="Player">Index of the player who did it.</param>
    /// <param name="Option">Index of the character or stage chosen.</param>
    /// <param name="Attached">The players on the screen at that moment.</param>
    public readonly record struct SelectionEvent(SelectionEventKind Kind, int Player, int Option, PlayerMask Attached);

    /// <summary>The state of the character select flow. Choices are option indices, <see cref="NoChoice"/> when not made.</summary>
    /// <param name="Phase">Where the flow stands.</param>
    /// <param name="Combatant0">Character of slot 0.</param>
    /// <param name="Combatant1">Character of slot 1.</param>
    /// <param name="Stage">Chosen stage.</param>
    /// <param name="StagePlayer">The player who picks the stage, or <see cref="NoChoice"/> before the stage phase.</param>
    /// <param name="Locked">Players whose menu input is off because they have made their choice.</param>
    public readonly record struct SelectionState(
        SelectionPhase Phase, int Combatant0, int Combatant1, int Stage, int StagePlayer, PlayerMask Locked)
    {
        /// <summary>Marks a choice not made yet.</summary>
        public const int NoChoice = -1;

        /// <summary>The state on entering the screen: nothing chosen, nobody locked.</summary>
        public static SelectionState Initial => new(SelectionPhase.Combatants, NoChoice, NoChoice, NoChoice, NoChoice, PlayerMask.None);

        /// <summary>True when <paramref name="player"/> has made their choice and their menu input is off.</summary>
        /// <param name="player">Player index.</param>
        public bool IsLocked(int player) => (Locked & SelectionFlow.MaskOf(player)) != 0;
    }

    /// <summary>
    /// The rules of character select as a pure function. With one player on the screen, that player
    /// picks the character of slot 0 and then of slot 1. With two, each picks the character of their own
    /// slot. Once both are chosen, the lowest player on the screen picks the stage.
    /// </summary>
    public static class SelectionFlow
    {
        /// <summary>The state after <paramref name="input"/>; the same state when the event does not apply.</summary>
        /// <param name="state">The current state.</param>
        /// <param name="input">What happened.</param>
        public static SelectionState Reduce(SelectionState state, SelectionEvent input)
        {
            if (MaskOf(input.Player) == PlayerMask.None || state.IsLocked(input.Player) || input.Option < 0) return state;

            return (input.Kind, state.Phase) switch
            {
                (SelectionEventKind.CombatantPicked, SelectionPhase.Combatants) => PickCombatant(state, input),
                (SelectionEventKind.StagePicked, SelectionPhase.Stage) => state with
                {
                    Phase = SelectionPhase.Done, Stage = input.Option, Locked = PlayerMask.Both,
                },
                _ => state,
            };
        }

        /// <summary>The mask of one player; <see cref="PlayerMask.None"/> for an index other than 0 or 1.</summary>
        /// <param name="player">Player index.</param>
        public static PlayerMask MaskOf(int player) => player switch
        {
            0 => PlayerMask.Player0,
            1 => PlayerMask.Player1,
            _ => PlayerMask.None,
        };

        private static SelectionState PickCombatant(SelectionState state, SelectionEvent input)
        {
            var picked = input.Attached == PlayerMask.Both ? PickOwnSlot(state, input) : PickNextSlot(state, input);
            if (picked.Combatant0 == SelectionState.NoChoice || picked.Combatant1 == SelectionState.NoChoice) return picked;

            var stagePlayer = (input.Attached & PlayerMask.Player0) != 0 ? 0 : 1;
            return picked with
            {
                Phase = SelectionPhase.Stage, StagePlayer = stagePlayer, Locked = picked.Locked & ~MaskOf(stagePlayer),
            };
        }

        private static SelectionState PickOwnSlot(SelectionState state, SelectionEvent input)
        {
            var locked = state.Locked | MaskOf(input.Player);
            return input.Player == 0
                ? state with { Combatant0 = input.Option, Locked = locked }
                : state with { Combatant1 = input.Option, Locked = locked };
        }

        private static SelectionState PickNextSlot(SelectionState state, SelectionEvent input)
        {
            if (state.Combatant0 == SelectionState.NoChoice) return state with { Combatant0 = input.Option };
            return state with { Combatant1 = input.Option, Locked = state.Locked | MaskOf(input.Player) };
        }
    }
}
