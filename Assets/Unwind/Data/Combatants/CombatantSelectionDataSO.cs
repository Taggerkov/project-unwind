using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Unwind.Data
{
    /// <summary>What the character select screen shows for a character, and the data loaded once it is chosen.</summary>
    [CreateAssetMenu(fileName = "CombatantSelectionData", menuName = "Unwind/Data/Combatant Selection Data")]
    public class CombatantSelectionDataSO : ScriptableObject
    {
        /// <summary>Name on the selection card.</summary>
        public string combatantDisplayName;

        /// <summary>Portrait on the selection card.</summary>
        public Sprite combatantThumbnail;

        /// <summary>The character's data, loaded when it is chosen.</summary>
        public AssetReferenceT<CombatantDataSO> combatantDataReference;
    }
}
