using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Unwind.Data
{
    /// <summary>What the stage select screen shows for a stage, and the entry loaded once it is chosen.</summary>
    [CreateAssetMenu(fileName = "StageSelectionData", menuName = "Unwind/Data/Stage Selection Data")]
    public class StageSelectionDataSO : ScriptableObject
    {
        /// <summary>Name on the selection card.</summary>
        public string stageDisplayName;

        /// <summary>Preview on the selection card.</summary>
        public Sprite stageThumbnail;

        /// <summary>The stage entry, loaded when the stage is chosen.</summary>
        public AssetReferenceT<StageEntrySO> stageEntryReference;
    }
}
