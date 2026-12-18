using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unwind.Data;
using Unwind.Input;

namespace Unwind.UI
{
    /// <summary>
    /// Character and stage select. Each player has their own cursor; the rules are
    /// <see cref="SelectionFlow"/>, and this view renders its state and feeds it the players' submits.
    /// </summary>
    public sealed class CombatantSelectScreen : MenuScreen
    {
        private const string CombatantTitle = "Select Your Fighter";
        private const string StageTitle = "Select Stage";

        private readonly Canvas _canvas;
        private readonly GameObject _combatantGrid;
        private readonly GameObject _stageLayout;
        private readonly Selectable _firstCombatant;
        private readonly Selectable _firstStage;
        private readonly CombatantSelectionButtonBinder[] _combatants;
        private readonly StageSelectionButtonBinder[] _stages;
        private readonly Text _title;
        private readonly Text _player0Status;
        private readonly Text _player1Status;
        private IMenuContext _context;
        private SelectionState _state = SelectionState.Initial;

        /// <summary>Finds the screen's elements in <paramref name="canvas"/>.</summary>
        /// <param name="canvas">
        /// The character select canvas, holding <c>CombatantSelectionGrid</c> (character buttons, the default one
        /// named <c>CombatantSelectionButton</c>) and <c>StageSelectionLayout</c> (stage buttons, the default one
        /// named <c>StageSelectionButton</c>), and optionally the texts <c>Title</c>, <c>P0StatusLabel</c> and
        /// <c>P1StatusLabel</c>.
        /// </param>
        /// <exception cref="InvalidOperationException">A required element is missing.</exception>
        public CombatantSelectScreen(Canvas canvas)
        {
            _canvas = canvas ? canvas : throw new ArgumentNullException(nameof(canvas));
            var root = canvas.transform;
            _combatantGrid = Hierarchy.Require(root, "CombatantSelectionGrid");
            _stageLayout = Hierarchy.Require(root, "StageSelectionLayout");
            _firstCombatant = Hierarchy.Require<Button>(_combatantGrid.transform, "CombatantSelectionButton");
            _firstStage = Hierarchy.Require<Button>(_stageLayout.transform, "StageSelectionButton");
            _combatants = _combatantGrid.GetComponentsInChildren<CombatantSelectionButtonBinder>(true);
            _stages = _stageLayout.GetComponentsInChildren<StageSelectionButtonBinder>(true);
            var choices = new HashSet<ScriptableObject>();
            foreach (var button in _combatants) button.gameObject.SetActive(button.Data && choices.Add(button.Data));
            foreach (var button in _stages) button.gameObject.SetActive(button.Data && choices.Add(button.Data));
            _title = Hierarchy.Optional<Text>(root, "Title");
            _player0Status = Hierarchy.Optional<Text>(root, "P0StatusLabel");
            _player1Status = Hierarchy.Optional<Text>(root, "P1StatusLabel");
        }

        /// <summary>Raised when characters and stage are chosen, with both characters, the stage and their display names.</summary>
        public event Action<CombatEncounterData> EncounterReady;

        internal override CursorMode CursorMode => CursorMode.PerPlayer;

        internal override Transform CursorParent => _canvas.transform;

        internal override void Enter(IMenuContext context)
        {
            _context = context;
            _canvas.gameObject.SetActive(true);
            _state = SelectionState.Initial;
            ShowPhase(_state.Phase);
            ShowStatus(_state);
        }

        internal override void Exit()
        {
            _canvas.gameObject.SetActive(false);
            _context = null;
        }

        internal override Selectable DefaultSelectable(int playerId) =>
            _state.Phase == SelectionPhase.Combatants ? _firstCombatant : _firstStage;

        internal override void Submitted(int playerId, Selectable selectable)
        {
            if (selectable.TryGetComponent(out CombatantSelectionButtonBinder combatant) && combatant.Data)
                Dispatch(SelectionEventKind.CombatantPicked, playerId, Array.IndexOf(_combatants, combatant));
            else if (selectable.TryGetComponent(out StageSelectionButtonBinder stage) && stage.Data)
                Dispatch(SelectionEventKind.StagePicked, playerId, Array.IndexOf(_stages, stage));
        }

        private void Dispatch(SelectionEventKind kind, int playerId, int option)
        {
            var previous = _state;
            _state = SelectionFlow.Reduce(previous, new SelectionEvent(kind, playerId, option, AttachedPlayers()));
            if (_state != previous) Render(previous, _state);
        }

        private void Render(SelectionState previous, SelectionState next)
        {
            for (var player = 0; player < PlayerRegistry.MaxPlayers; player++)
                if (previous.IsLocked(player) != next.IsLocked(player))
                    _context.SetPlayerEnabled(player, !next.IsLocked(player));

            ShowStatus(next);
            if (previous.Phase == next.Phase) return;

            ShowPhase(next.Phase);
            if (next.Phase == SelectionPhase.Stage) _context.SetSelection(next.StagePlayer, _firstStage);
            else if (next.Phase == SelectionPhase.Done) EncounterReady?.Invoke(Encounter(next));
        }

        private void ShowPhase(SelectionPhase phase)
        {
            if (phase == SelectionPhase.Done) return;
            var combatants = phase == SelectionPhase.Combatants;
            _combatantGrid.SetActive(combatants);
            _stageLayout.SetActive(!combatants);
            Canvas.ForceUpdateCanvases();
            if (_title) _title.text = combatants ? CombatantTitle : StageTitle;
        }

        private void ShowStatus(SelectionState state)
        {
            if (_player0Status) _player0Status.text = StatusText("P1", state.Combatant0);
            if (_player1Status) _player1Status.text = StatusText("P2", state.Combatant1);
        }

        private string StatusText(string label, int combatant) =>
            combatant == SelectionState.NoChoice ? $"{label} \u2014 Selecting..." : $"{label} \u2014 {CombatantOf(combatant).combatantDisplayName}";

        private CombatEncounterData Encounter(SelectionState state)
        {
            var combatant0 = CombatantOf(state.Combatant0);
            var combatant1 = CombatantOf(state.Combatant1);
            var stage = _stages[state.Stage].Data;
            return new CombatEncounterData
            {
                Combatant0 = combatant0.combatantDataReference,
                Combatant1 = combatant1.combatantDataReference,
                Stage = stage.stageEntryReference,
                Combatant0Name = combatant0.combatantDisplayName,
                Combatant1Name = combatant1.combatantDisplayName,
                StageName = stage.stageDisplayName,
            };
        }

        private CombatantSelectionDataSO CombatantOf(int option) => _combatants[option].Data;

        private PlayerMask AttachedPlayers()
        {
            var mask = PlayerMask.None;
            var players = _context.Players;
            for (var i = 0; i < players.Count; i++) mask |= SelectionFlow.MaskOf(players[i].Id);
            return mask;
        }
    }
}
