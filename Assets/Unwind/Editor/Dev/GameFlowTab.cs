using UnityEditor;
using UnityEngine;
using Unwind.App;
using Unwind.Data;

namespace Unwind.Editor.Dev
{
    /// <summary>The Game Flow tab: go to character select, or load a combat of chosen characters and stage.</summary>
    internal sealed class GameFlowTab
    {
        CombatantDataSO _playerOne;
        CombatantDataSO _playerTwo;
        StageEntrySO _stage;

        /// <summary>Draws the tab.</summary>
        public void Draw(DevControls controls)
        {
            if (GUILayout.Button("Begin Character Select")) controls.BeginCharacterSelect();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Combat", EditorStyles.boldLabel);
            _playerOne = AssetField("Player One", _playerOne);
            _playerTwo = AssetField("Player Two", _playerTwo);
            _stage = AssetField("Stage", _stage);

            using (new EditorGUI.DisabledScope(!_playerOne || !_playerTwo || !_stage))
                if (GUILayout.Button("Begin Combat")) controls.BeginCombat(EncounterOf.Assets(_playerOne, _playerTwo, _stage));
        }

        static T AssetField<T>(string label, T asset) where T : Object =>
            (T)EditorGUILayout.ObjectField(label, asset, typeof(T), false);
    }
}
