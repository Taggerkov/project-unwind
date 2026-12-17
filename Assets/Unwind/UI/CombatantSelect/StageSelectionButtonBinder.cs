using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Unwind.Data;

namespace Unwind.UI
{
    /// <summary>
    /// A stage button: shows the preview and name of the <see cref="StageSelectionDataSO"/> in its
    /// <see cref="UIMetadata"/>, or a black preview for a placeholder without data.
    /// </summary>
    [RequireComponent(typeof(UIMetadata))]
    public sealed class StageSelectionButtonBinder : MonoBehaviour
    {
        [SerializeField] private Image stageImage;
        [SerializeField] private TMP_Text stageNameText;

        [SerializeField, Tooltip("Shown instead of the stage's own name when set, for a placeholder that borrows a real stage.")]
        private string displayNameOverride;

        /// <summary>The stage this button stands for; null for a placeholder.</summary>
        public StageSelectionDataSO Data => GetComponent<UIMetadata>().Value as StageSelectionDataSO;

        private void Start()
        {
            var data = Data;
            if (!data)
            {
                stageImage.color = Color.black;
                return;
            }

            stageImage.sprite = data.stageThumbnail;
            if (stageNameText) stageNameText.text = string.IsNullOrEmpty(displayNameOverride) ? data.stageDisplayName : displayNameOverride;
        }

        private void OnValidate()
        {
            if (!stageImage) Debug.LogError($"{nameof(StageSelectionButtonBinder)} on {name}: {nameof(stageImage)} is not set.", this);
            if (!stageNameText) Debug.LogError($"{nameof(StageSelectionButtonBinder)} on {name}: {nameof(stageNameText)} is not set.", this);
            var value = GetComponent<UIMetadata>().Value;
            if (value && value is not StageSelectionDataSO)
                Debug.LogError($"{nameof(StageSelectionButtonBinder)} on {name}: the {nameof(UIMetadata)} value is not a {nameof(StageSelectionDataSO)}.", this);
        }
    }
}
