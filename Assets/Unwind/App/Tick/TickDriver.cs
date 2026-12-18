using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Unwind.Telemetry;

namespace Unwind.App
{
    /// <summary>
    /// Steps the running match at a fixed 60 Hz from the frame loop (see <see cref="TickClock"/>) and draws
    /// it each frame. Telemetry follows every step, and is served on every frame without one, in menus and
    /// while paused too. Runs from construction until <see cref="Dispose"/>.
    /// </summary>
    public sealed class TickDriver : IDisposable
    {
        readonly KerygmaTelemetry _telemetry;
        readonly CancellationTokenSource _lifetime = new();
        CombatSession _match;
        float _accumulator;
        DuelOverlay _overlay;

        /// <summary>Starts the frame loop.</summary>
        public TickDriver(KerygmaTelemetry telemetry)
        {
            _telemetry = telemetry;
            RunAsync(_lifetime.Token).Forget();
        }

        /// <summary>Raised after leaving a paused or completed match.</summary>
        public event Action MatchOver;

        /// <summary>Speed of the game clock; 1 is real time.</summary>
        public float TimeScale { get; set; } = 1f;

        /// <summary>When false the match stands still until <see cref="StepOnce"/>.</summary>
        public bool AutoTick { get; set; } = true;

        /// <summary>Starts stepping <paramref name="match"/> from the next frame.</summary>
        public void Attach(CombatSession match)
        {
            Detach();
            _telemetry.EnterMatch(match.Sim, match.Info);
            _overlay = new GameObject("Duel overlay").AddComponent<DuelOverlay>();
            _overlay.Session = match;
            _match = match;
            _accumulator = 0f;
        }

        /// <summary>Stops stepping the attached match.</summary>
        public void Detach()
        {
            ClearOverlay();
            _telemetry.LeaveMatch();
            _match = null;
        }

        void ClearOverlay()
        {
            if (!_overlay) return;
            _overlay.Session = null;
            UnityEngine.Object.Destroy(_overlay.gameObject);
            _overlay = null;
        }

        /// <summary>Takes one step and draws it, while <see cref="AutoTick"/> is off.</summary>
        public void StepOnce()
        {
            if (AutoTick || _match == null) return;
            _telemetry.SetPaused(true);
            if (Steps(1) > 0) _match?.Render(1f);
        }

        /// <summary>Stops the frame loop.</summary>
        public void Dispose()
        {
            if (_lifetime.IsCancellationRequested) return;
            _lifetime.Cancel();
            _lifetime.Dispose();
            Detach();
            MatchOver = null;
        }

        void Frame(float deltaSeconds)
        {
            if (_overlay && _overlay.Leave)
            {
                Detach();
                MatchOver?.Invoke();
                return;
            }
            bool paused = _match != null && !_match.IsOver && (!AutoTick || TimeScale <= 0f || (_overlay && _overlay.Paused));
            _telemetry.SetPaused(paused);
            if (_match == null || paused || _match.IsOver)
            {
                _telemetry.Tick();
                return;
            }

            var advance = TickClock.Advance(_accumulator, deltaSeconds, TimeScale);
            _accumulator = advance.Accumulator;
            if (Steps(advance.Steps) == 0) _telemetry.Tick();
            _match?.Render(advance.Alpha);
        }

        /// <summary>Takes up to <paramref name="count"/> steps, stopping after the one that decides the match. Returns the steps taken.</summary>
        int Steps(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _match.Step();
                _telemetry.AfterStep();
                if (_match.IsOver) return i + 1;
            }
            return count;
        }

        async UniTaskVoid RunAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken).SuppressCancellationThrow()) return;
                try
                {
                    Frame(Time.deltaTime);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
