using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Unwind.UI
{
    /// <summary>
    /// Scrolls a <see cref="ScrollRect"/> from two actions of every player on the screen: a fixed step on
    /// press, then a continuous scroll once held. The actions are enabled only while scrolling runs.
    /// </summary>
    internal sealed class HelpScroller
    {
        private const float TapPixels = 120f;
        private const float RepeatDelaySeconds = 0.35f;
        private const float RepeatPixelsPerSecond = 1200f;

        private readonly ScrollRect _scroll;
        private readonly string _upAction;
        private readonly string _downAction;
        private readonly List<InputAction> _up = new(2);
        private readonly List<InputAction> _down = new(2);
        private CancellationTokenSource _running;

        /// <summary>Drives <paramref name="scroll"/> from the actions named <paramref name="upAction"/> and <paramref name="downAction"/>.</summary>
        public HelpScroller(ScrollRect scroll, string upAction, string downAction)
        {
            _scroll = scroll;
            _upAction = upAction;
            _downAction = downAction;
        }

        /// <summary>(Re)starts scrolling from the actions of <paramref name="players"/>.</summary>
        public void Begin(IReadOnlyList<MenuPlayer> players)
        {
            Stop();
            for (var i = 0; i < players.Count; i++)
            {
                var actions = players[i].Linker.PlayerInput.actions;
                Borrow(actions.FindAction(_upAction), _up);
                Borrow(actions.FindAction(_downAction), _down);
            }

            if (_up.Count == 0 && _down.Count == 0) return;
            _running = new CancellationTokenSource();
            RunAsync(_running.Token).Forget();
        }

        /// <summary>Stops scrolling and disables the borrowed actions.</summary>
        public void Stop()
        {
            _running?.Cancel();
            _running?.Dispose();
            _running = null;

            foreach (var action in _up) action.Disable();
            foreach (var action in _down) action.Disable();
            _up.Clear();
            _down.Clear();
        }

        /// <summary>Shows the top of the content.</summary>
        public void ResetToTop() => _scroll.verticalNormalizedPosition = 1f;

        private static void Borrow(InputAction action, List<InputAction> into)
        {
            if (action == null) return;
            action.Enable();
            into.Add(action);
        }

        private async UniTaskVoid RunAsync(CancellationToken cancellationToken)
        {
            var upHeld = -1f;
            var downHeld = -1f;
            while (!cancellationToken.IsCancellationRequested)
            {
                var deltaTime = Time.unscaledDeltaTime;
                Step(AnyPressed(_up), 1f, ref upHeld, deltaTime);
                Step(AnyPressed(_down), -1f, ref downHeld, deltaTime);
                if (await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken).SuppressCancellationThrow()) return;
            }
        }

        private static bool AnyPressed(List<InputAction> actions)
        {
            foreach (var action in actions)
                if (action.IsPressed()) return true;
            return false;
        }

        /// <summary>One frame of one direction. <paramref name="heldSeconds"/> is negative while released.</summary>
        private void Step(bool pressed, float sign, ref float heldSeconds, float deltaTime)
        {
            if (!pressed)
            {
                heldSeconds = -1f;
                return;
            }

            if (heldSeconds < 0f)
            {
                heldSeconds = 0f;
                ScrollBy(sign * TapPixels);
                return;
            }

            heldSeconds += deltaTime;
            if (heldSeconds >= RepeatDelaySeconds) ScrollBy(sign * RepeatPixelsPerSecond * deltaTime);
        }

        private void ScrollBy(float pixels)
        {
            if (!_scroll.content || !_scroll.viewport) return;
            var scrollable = _scroll.content.rect.height - _scroll.viewport.rect.height;
            if (scrollable <= 0f) return;
            _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition + pixels / scrollable);
        }
    }
}
