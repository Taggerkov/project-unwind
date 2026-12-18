using UnityEngine;
using UnityEngine.UI;

namespace Unwind.Presentation
{
    /// <summary>The round wins of one fighter, as indicators that fade in when a round is won.</summary>
    public sealed class RoundCounter : MonoBehaviour
    {
        [SerializeField] private Image round1Indicator;
        [SerializeField] private Image round2Indicator;

        internal void Layout(RectTransform root, bool right)
        {
            for (int i = 0; i < 2; i++)
            {
                var image = i == 0 ? round1Indicator : round2Indicator;
                int x = 758 + i * 46;
                CombatHud.Position(image.rectTransform, root, right ? 1920-x : x, 118, 14, 14);
                image.rectTransform.localRotation = Quaternion.Euler(0,0,45);
                image.enabled = true;
                image.sprite = null;
                image.color = DuelGraphic.Gold;
            }
        }

        const float FadeSeconds = 0.5f;

        /// <summary>Shows <paramref name="wins"/> rounds won at once, the rest unlit.</summary>
        public void SetInstant(int wins)
        {
            round1Indicator.CrossFadeAlpha(wins >= 1 ? 1f : 0f, 0f, false);
            round2Indicator.CrossFadeAlpha(wins >= 2 ? 1f : 0f, 0f, false);
        }

        /// <summary>Fades in the indicator of the round that brought the wins to <paramref name="wins"/>.</summary>
        public void ShowWin(int wins)
        {
            var indicator = wins switch { 1 => round1Indicator, 2 => round2Indicator, _ => null };
            if (indicator) indicator.CrossFadeAlpha(1f, FadeSeconds, false);
        }
    }
}
