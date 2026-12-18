using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unwind.Audio;
using Unwind.Data;
using Unwind.Telemetry;
using Unwind.UI;

namespace Unwind.App
{
    /// <summary>
    /// Runs the game flow: feeds events to <see cref="GameFlow.Reduce"/> one at a time and performs the
    /// effects it returns, in order, before taking the next event. Owns the combat session while one exists.
    /// </summary>
    public sealed class GameDirector : IDisposable
    {
        readonly UIManager _ui;
        readonly MainMenuScreen _mainMenu;
        readonly CombatantSelectScreen _select;
        readonly IMusicPlayer _music;
        readonly CombatSessionLoader _loader;
        readonly TickDriver _tick;
        readonly KerygmaTelemetry _telemetry;
        readonly Queue<GameFlowEvent> _events = new();
        readonly CancellationTokenSource _lifetime = new();
        GameFlowState _state = GameFlowState.Initial;
        bool _running;

        /// <summary>Listens to the screens and the tick driver until <see cref="Dispose"/>. Nothing is shown before <see cref="Start"/>.</summary>
        public GameDirector(UIManager ui, MainMenuScreen mainMenu, CombatantSelectScreen select, IMusicPlayer music,
            CombatSessionLoader loader, TickDriver tick, KerygmaTelemetry telemetry)
        {
            _ui = ui;
            _mainMenu = mainMenu;
            _select = select;
            _music = music;
            _loader = loader;
            _tick = tick;
            _telemetry = telemetry;
            _mainMenu.PlayRequested += OnPlayRequested;
            _mainMenu.QuitRequested += OnQuitRequested;
            _select.EncounterReady += OnEncounterReady;
            _tick.MatchOver += OnMatchOver;
        }

        /// <summary>Raised after the phase changed.</summary>
        public event Action PhaseChanged;

        /// <summary>Where the game is in its flow.</summary>
        public GamePhase Phase => _state.Phase;

        /// <summary>The loaded combat session; null outside loading and combat.</summary>
        public CombatSession Session { get; private set; }

        /// <summary>Shows the first screen.</summary>
        public void Start() => Dispatch(GameFlowEventKind.Started);

        /// <summary>Queues an event; events are applied in the order they arrive, each after the effects of the one before.</summary>
        public void Dispatch(GameFlowEvent flowEvent)
        {
            if (_lifetime.IsCancellationRequested) return;
            _events.Enqueue(flowEvent);
            if (!_running) RunAsync(_lifetime.Token).Forget();
        }

        /// <summary>Stops the flow, stops listening and releases the session, if any.</summary>
        public void Dispose()
        {
            if (_lifetime.IsCancellationRequested) return;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _mainMenu.PlayRequested -= OnPlayRequested;
            _mainMenu.QuitRequested -= OnQuitRequested;
            _select.EncounterReady -= OnEncounterReady;
            _tick.MatchOver -= OnMatchOver;
            PhaseChanged = null;
            ReleaseSession()?.DisposeAsync().Forget();
        }

        void OnPlayRequested() => Dispatch(GameFlowEventKind.PlayRequested);

        void OnQuitRequested() => Dispatch(GameFlowEventKind.QuitRequested);

        void OnEncounterReady(CombatEncounterData encounter) => Dispatch(GameFlowEvent.Chosen(encounter));

        void OnMatchOver() => Dispatch(GameFlowEventKind.MatchOver);

        async UniTaskVoid RunAsync(CancellationToken cancellationToken)
        {
            _running = true;
            try
            {
                while (_events.TryDequeue(out var flowEvent)) await ApplyAsync(flowEvent, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            finally
            {
                _running = false;
            }
        }

        async UniTask ApplyAsync(GameFlowEvent flowEvent, CancellationToken cancellationToken)
        {
            var transition = GameFlow.Reduce(_state, flowEvent);
            if (transition.State == _state && transition.Effects.Count == 0) return;

            _state = transition.State;
            var proclaimed = GameFlow.ProclaimedName(_state.Phase);
            if (proclaimed != null) _telemetry.SetGameState(proclaimed);
            PhaseChanged?.Invoke();

            foreach (var effect in transition.Effects)
            {
                try
                {
                    await PerformAsync(effect, cancellationToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    Debug.LogException(exception);
                }
            }
        }

        UniTask PerformAsync(GameEffect effect, CancellationToken cancellationToken)
        {
            switch (effect)
            {
                case GameEffect.ShowMainMenu:
                    return _ui.ShowAsync(_mainMenu, cancellationToken);
                case GameEffect.ShowCharacterSelect:
                    return _ui.ShowAsync(_select, cancellationToken);
                case GameEffect.PlayMenuMusic:
                    _music.ActivatePlaylistAsync(PlaylistType.Menu).Forget();
                    return UniTask.CompletedTask;
                case GameEffect.PlayCombatMusic:
                    _music.ActivatePlaylistAsync(PlaylistType.Combat).Forget();
                    return UniTask.CompletedTask;
                case GameEffect.LoadSession:
                    return LoadSessionAsync(cancellationToken);
                case GameEffect.StartMatch:
                    StartMatch();
                    return UniTask.CompletedTask;
                case GameEffect.EndSession:
                    return EndSessionAsync(cancellationToken);
                case GameEffect.Quit:
                    AppQuit.Quit();
                    return UniTask.CompletedTask;
                default:
                    throw new ArgumentOutOfRangeException(nameof(effect), effect, null);
            }
        }

        /// <summary>Fades to black, hides the screen and loads the session; reports the outcome as the next event.</summary>
        async UniTask LoadSessionAsync(CancellationToken cancellationToken)
        {
            await _ui.FadeToBlackAsync(cancellationToken);
            _ui.Hide();
            try
            {
                Session = await _loader.LoadAsync(_state.Encounter, cancellationToken);
                Dispatch(GameFlowEventKind.SessionLoaded);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                Debug.LogException(exception);
                Dispatch(GameFlowEventKind.SessionFailed);
            }
        }

        void StartMatch()
        {
            Session.Start();
            _tick.Attach(Session);
            _ui.FadeFromBlack();
        }

        /// <summary>Stops the match and its overlay at once, fades to black, then releases the session.</summary>
        async UniTask EndSessionAsync(CancellationToken cancellationToken)
        {
            var session = ReleaseSession();
            if (session == null) return;
            session.Hide();
            try
            {
                await _ui.FadeToBlackAsync(cancellationToken);
            }
            finally
            {
                await session.DisposeAsync();
            }
        }

        /// <summary>Detaches the session from the tick and forgets it; returns it, or null when there was none.</summary>
        CombatSession ReleaseSession()
        {
            var session = Session;
            Session = null;
            if (session != null) _tick.Detach();
            return session;
        }
    }
}
