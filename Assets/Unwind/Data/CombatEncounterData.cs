using UnityEngine.AddressableAssets;

namespace Unwind.Data
{
    /// <summary>Everything needed to start a combat session: both characters, the stage, and their display names.</summary>
    public struct CombatEncounterData
    {
        /// <summary>Data of the character in slot 0 (player one).</summary>
        public AssetReferenceT<CombatantDataSO> Combatant0;

        /// <summary>Data of the character in slot 1 (player two).</summary>
        public AssetReferenceT<CombatantDataSO> Combatant1;

        /// <summary>Stage to load.</summary>
        public AssetReferenceT<StageEntrySO> Stage;

        /// <summary>Display name of the character in slot 0.</summary>
        public string Combatant0Name;

        /// <summary>Display name of the character in slot 1.</summary>
        public string Combatant1Name;

        /// <summary>Display name of the stage.</summary>
        public string StageName;
    }
}
