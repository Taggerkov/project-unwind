using System;
using System.Collections.Generic;
using Unwind.Data;
using Unwind.Input;

namespace Unwind.App
{
    /// <summary>
    /// What development tools may do to the running game: start flows, change who drives a fighter,
    /// toggle the overlays and control the tick. <see cref="Current"/> is the instance of the running game,
    /// null outside Play mode.
    /// </summary>
    public sealed class DevControls : IDisposable
    {
        readonly GameDirector _director;
        readonly TickDriver _tick;
        readonly PlayerRegistry _players;
        readonly DevOverlays _overlays;

        /// <summary>Controls over the given services; becomes <see cref="Current"/> until disposed.</summary>
        public DevControls(GameDirector director, TickDriver tick, PlayerRegistry players, DevOverlays overlays)
        {
            _director = director;
            _tick = tick;
            _players = players;
            _overlays = overlays;
            Current = this;
        }

        /// <summary>The controls of the running game; null when no game runs.</summary>
        public static DevControls Current { get; private set; }

        /// <summary>Raised after the game flow changed phase.</summary>
        public event Action PhaseChanged
        {
            add => _director.PhaseChanged += value;
            remove => _director.PhaseChanged -= value;
        }

        /// <summary>Where the game is in its flow.</summary>
        public GamePhase Phase => _director.Phase;

        /// <summary>True while a match runs.</summary>
        public bool InMatch => _director.Session != null && _director.Phase == GamePhase.Combat;

        /// <summary>The joined players, in slot order.</summary>
        public IReadOnlyList<PlayerLinker> Players => _players.Players;

        /// <summary>Goes to character select, leaving a running match.</summary>
        public void BeginCharacterSelect() => _director.Dispatch(GameFlowEventKind.PlayRequested);

        /// <summary>Loads and starts <paramref name="encounter"/>, leaving a running match.</summary>
        public void BeginCombat(CombatEncounterData encounter) => _director.Dispatch(GameFlowEvent.Chosen(encounter));

        /// <summary>Who drives the fighter in <paramref name="slot"/>; idle outside a match.</summary>
        public SlotControl ControlOf(int slot) => InMatch ? _director.Session.Controllers[slot] : SlotControl.Idle;

        /// <summary>What the fighter in <paramref name="slot"/> is doing; empty outside a match.</summary>
        public string Describe(int slot) => InMatch ? FighterSummary.Of(_director.Session.Sim, slot) : string.Empty;

        /// <summary>Hands the fighter in <paramref name="slot"/> to <paramref name="control"/> and restarts the input history for it; ignored outside a match.</summary>
        public void SetControl(int slot, SlotControl control)
        {
            if (!InMatch) return;
            _director.Session.Controllers.Set(slot, control);
            if (_overlays.InputHistoryShown) _overlays.ShowInputHistory(true, _director.Session.Sim);
        }

        /// <summary>Whether the hitboxes and hurtboxes are drawn.</summary>
        public bool BoxesShown
        {
            get => _overlays.BoxesShown;
            set => _overlays.ShowBoxes(value);
        }

        /// <summary>Whether the input history is listed during a match.</summary>
        public bool InputHistoryShown
        {
            get => _overlays.InputHistoryShown;
            set => _overlays.ShowInputHistory(value, InMatch ? _director.Session.Sim : null);
        }

        /// <summary>Speed of the game clock; 1 is real time.</summary>
        public float TimeScale
        {
            get => _tick.TimeScale;
            set => _tick.TimeScale = value;
        }

        /// <summary>When false the match stands still until <see cref="StepOnce"/>.</summary>
        public bool AutoTick
        {
            get => _tick.AutoTick;
            set => _tick.AutoTick = value;
        }

        /// <summary>Takes one simulation step and draws it, while <see cref="AutoTick"/> is off.</summary>
        public void StepOnce() => _tick.StepOnce();

        /// <summary>Stops being <see cref="Current"/>.</summary>
        public void Dispose()
        {
            if (Current == this) Current = null;
        }
    }
}
