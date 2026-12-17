using System.Linq;
using UnityEngine.AddressableAssets;
using Unwind.Data;
using Unwind.UI;

namespace Unwind.Tests
{
    /// <summary>Encounters built from what character select offers, as the screen builds them.</summary>
    public static class Encounters
    {
        /// <summary>The first character against itself on the first stage, from the buttons of character select.</summary>
        public static CombatEncounterData First()
        {
            var canvas = Game.Systems.CharacterSelectCanvas;
            var combatant = canvas.GetComponentsInChildren<CombatantSelectionButtonBinder>(true).First(button => button.Data).Data;
            var stage = canvas.GetComponentsInChildren<StageSelectionButtonBinder>(true).First(button => button.Data).Data;
            return new CombatEncounterData
            {
                Combatant0 = combatant.combatantDataReference,
                Combatant1 = combatant.combatantDataReference,
                Stage = stage.stageEntryReference,
                Combatant0Name = combatant.combatantDisplayName,
                Combatant1Name = combatant.combatantDisplayName,
                StageName = stage.stageDisplayName,
            };
        }

        /// <summary>The first encounter with a stage that names no asset, so its load fails.</summary>
        public static CombatEncounterData WithMissingStage()
        {
            var encounter = First();
            encounter.Stage = new AssetReferenceT<StageEntrySO>("0123456789abcdef0123456789abcdef");
            return encounter;
        }
    }
}
