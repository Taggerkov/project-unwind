using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unwind.UI
{
    /// <summary>
    /// Fades the <see cref="TransitionOverlay"/> to black and back on unscaled time. A second request in
    /// the same direction is ignored; a request in the other direction takes over from the current alpha.
    /// </summary>
    internal sealed class FadeTransition : IDisposable
    {
        private const float ToBlackSeconds = 0.4f;
        private const float FromBlackSeconds = 0.6f;

        private readonly GameObject _canvas;
        private readonly CanvasGroup _group;
        private CancellationTokenSource _fade;
        private bool _black;

        /// <summary>Drives <paramref name="overlay"/> and its parent canvas.</summary>
        public FadeTransition(TransitionOverlay overlay)
        {
            if (!overlay) throw new ArgumentNullException(nameof(overlay));
            _canvas = overlay.transform.parent.gameObject;
            _group = overlay.CanvasGroup;
        }

        /// <summary>Fades to black and completes once black. Returns at once when already black or fading to black.</summary>
        /// <param name="cancellationToken">Stops the wait; the fade itself goes on.</param>
        public UniTask ToBlackAsync(CancellationToken cancellationToken)
        {
            if (_black) return UniTask.CompletedTask;
            _black = true;
            _canvas.SetActive(true);
            return FadeAsync(1f, ToBlackSeconds).AttachExternalCancellation(cancellationToken);
        }

        /// <summary>Starts fading back to clear without waiting. Ignored unless black or fading to black.</summary>
        public void FromBlack()
        {
            if (!_black) return;
            _black = false;
            FadeAsync(0f, FromBlackSeconds).Forget();
        }

        /// <summary>Stops a running fade where it is.</summary>
        public void Dispose() => CancelFade();

        private async UniTask FadeAsync(float to, float seconds)
        {
            CancelFade();
            _fade = new CancellationTokenSource();
            var cancellationToken = _fade.Token;

            var from = _group.alpha;
            var elapsed = 0f;
            _group.blocksRaycasts = true;

            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / seconds));
                if (await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken).SuppressCancellationThrow())
                {
                    HideIfClear();
                    return;
                }
            }

            _group.alpha = to;
            HideIfClear();
        }

        private void HideIfClear()
        {
            if (!_group || _group.alpha > 0f) return;
            _group.blocksRaycasts = false;
            _canvas.SetActive(false);
        }

        private void CancelFade()
        {
            _fade?.Cancel();
            _fade?.Dispose();
            _fade = null;
        }
    }
}
