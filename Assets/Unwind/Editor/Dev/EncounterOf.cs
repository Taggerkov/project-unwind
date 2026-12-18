using UnityEditor;
using UnityEngine.AddressableAssets;
using Unwind.Data;
using Object = UnityEngine.Object;

namespace Unwind.Editor.Dev
{
    /// <summary>Builds an encounter from assets picked in the editor.</summary>
    internal static class EncounterOf
    {
        /// <summary>The encounter of two characters on a stage, named after the characters' names and the stage asset.</summary>
        public static CombatEncounterData Assets(CombatantDataSO playerOne, CombatantDataSO playerTwo, StageEntrySO stage) => new()
        {
            Combatant0 = Reference(playerOne),
            Combatant1 = Reference(playerTwo),
            Stage = Reference(stage),
            Combatant0Name = playerOne.combatantName,
            Combatant1Name = playerTwo.combatantName,
            StageName = stage.name,
        };

        static AssetReferenceT<T> Reference<T>(T asset) where T : Object =>
            new(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset)));
    }
}
