using UnityEngine;

namespace Unwind.UI
{
    /// <summary>The full-screen fade overlay; its parent is the canvas shown only while fading or black.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class TransitionOverlay : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;

        /// <summary>The group whose alpha is faded between 0 (clear) and 1 (black).</summary>
        public CanvasGroup CanvasGroup => canvasGroup;
    }
}
