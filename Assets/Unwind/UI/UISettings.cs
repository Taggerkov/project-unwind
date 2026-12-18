using UnityEngine;
using Unwind.Audio;

namespace Unwind.UI
{
    /// <summary>Menu sounds and player cursor colours.</summary>
    [CreateAssetMenu(fileName = "UISettings", menuName = "Unwind/UI/Settings", order = 0)]
    public sealed class UISettings : ScriptableObject
    {
        [SerializeField, Tooltip("Sound played when a player moves the cursor.")]
        private AudioEvent navigateSound;

        [SerializeField, Tooltip("Sound played when a player confirms a selection.")]
        private AudioEvent confirmSound;

        [SerializeField, Tooltip("Border colour of player one's cursor.")]
        private Color player0Colour = new(0f, 0.8f, 0.7647f, 1f);

        [SerializeField, Tooltip("Border colour of player two's cursor.")]
        private Color player1Colour = new(0.8f, 0f, 0f, 1f);

        /// <summary>Sound played when a player moves the cursor; may be null.</summary>
        public AudioEvent NavigateSound => navigateSound;

        /// <summary>Sound played when a player confirms a selection; may be null.</summary>
        public AudioEvent ConfirmSound => confirmSound;

        /// <summary>Border colour of player one's cursor.</summary>
        public Color Player0Colour => player0Colour;

        /// <summary>Border colour of player two's cursor.</summary>
        public Color Player1Colour => player1Colour;
    }
}
