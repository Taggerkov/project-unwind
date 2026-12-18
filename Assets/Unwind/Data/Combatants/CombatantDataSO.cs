using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Unwind.Data
{
    /// <summary>A playable character: its identifiers and the prefab that shows it.</summary>
    [CreateAssetMenu(fileName = "CombatantData", menuName = "Unwind/Data/Combatant Data")]
    public class CombatantDataSO : ScriptableObject
    {
        /// <summary>Stable identifier, for example <c>Combatant_Redeemer</c>.</summary>
        public string combatantCode;

        /// <summary>Name shown to players.</summary>
        public string combatantName;

        /// <summary>Character prefab, instantiated when a session loads.</summary>
        public AssetReferenceGameObject combatantPrefabReference;
    }
}
