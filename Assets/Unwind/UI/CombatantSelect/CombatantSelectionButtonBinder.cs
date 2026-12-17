using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unwind.Data;

namespace Unwind.UI
{
    /// <summary>
    /// A character button: shows the name and portrait of the <see cref="CombatantSelectionDataSO"/> in its
    /// <see cref="UIMetadata"/>, or "WiP" for a placeholder without data.
    /// </summary>
    [RequireComponent(typeof(UIMetadata))]
    public sealed class CombatantSelectionButtonBinder : MonoBehaviour
    {
        [SerializeField] private TMP_Text combatantNameText;
        [SerializeField] private Image combatantThumbnailImage;

        /// <summary>The character this button stands for; null for a placeholder.</summary>
        public CombatantSelectionDataSO Data => GetComponent<UIMetadata>().Value as CombatantSelectionDataSO;

        private void Start()
        {
            var data = Data;
            if (!data)
            {
                combatantNameText.text = "WiP";
                return;
            }

            combatantNameText.text = data.combatantDisplayName;
            if (combatantThumbnailImage) combatantThumbnailImage.sprite = data.combatantThumbnail;
        }

        private void OnValidate()
        {
            if (!combatantNameText) Debug.LogError($"{nameof(CombatantSelectionButtonBinder)} on {name}: {nameof(combatantNameText)} is not set.", this);
            if (!combatantThumbnailImage) Debug.LogError($"{nameof(CombatantSelectionButtonBinder)} on {name}: {nameof(combatantThumbnailImage)} is not set.", this);
            var value = GetComponent<UIMetadata>().Value;
            if (value && value is not CombatantSelectionDataSO)
                Debug.LogError($"{nameof(CombatantSelectionButtonBinder)} on {name}: the {nameof(UIMetadata)} value is not a {nameof(CombatantSelectionDataSO)}.", this);
        }
    }
}
