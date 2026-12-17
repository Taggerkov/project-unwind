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

        /// <summary>Starts the frame loop.</summary>
        public TickDriver(KerygmaTelemetry telemetry)
        {
            _telemetry = telemetry;
            RunAsync(_lifetime.Token).Forget();
        }

        /// <summary>Raised once, after the step that decided the attached match; the match is detached by then.</summary>
        public event Action MatchOver;

        /// <summary>Speed of the game clock; 1 is real time.</summary>
        public float TimeScale { get; set; } = 1f;

        /// <summary>When false the match stands still until <see cref="StepOnce"/>.</summary>
        public bool AutoTick { get; set; } = true;

        /// <summary>Starts stepping <paramref name="match"/> from the next frame.</summary>
        public void Attach(CombatSession match)
        {
            _match = match;
            _accumulator = 0f;
        }

        /// <summary>Stops stepping the attached match.</summary>
        public void Detach() => _match = null;

        /// <summary>Takes one step and draws it, while <see cref="AutoTick"/> is off.</summary>
        public void StepOnce()
        {
            if (AutoTick || _match == null) return;
            if (Steps(1) > 0) _match?.Render(1f);
        }

        /// <summary>Stops the frame loop.</summary>
        public void Dispose()
        {
            if (_lifetime.IsCancellationRequested) return;
            _lifetime.Cancel();
            _lifetime.Dispose();
            _match = null;
            MatchOver = null;
        }

        void Frame(float deltaSeconds)
        {
            if (_match == null || !AutoTick)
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
                if (!_match.IsOver) continue;
                _match = null;
                MatchOver?.Invoke();
                return i + 1;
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
