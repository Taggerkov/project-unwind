using UnityEditor;
using UnityEngine;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>The window section that picks the pose sheet and the scene rig.</summary>
    internal static class SourcePanel
    {
        private static readonly GUIContent SheetLabel = new("Pose Sheet", "The sheet poses are read from and saved into.");
        private static readonly GUIContent CharacterLabel = new("Character (scene)", "Its position is the origin of the boxes.");
        private static readonly GUIContent SkeletonLabel = new("Skeleton Root", "Root of the bone hierarchy; bones are found by path below it.");
        private static readonly GUIContent ModelLabel = new("Animated Model", "The imported model the clips bind to; needed only to bake clips.");

        /// <summary>Draws the fields; changes apply directly.</summary>
        public static void Draw(ref CombatantPoseSheet sheet, PoseRig rig)
        {
            EditorGUILayout.LabelField("Source", EditorStyles.boldLabel);
            sheet = (CombatantPoseSheet)EditorGUILayout.ObjectField(SheetLabel, sheet, typeof(CombatantPoseSheet), false);
            rig.Character = (Transform)EditorGUILayout.ObjectField(CharacterLabel, rig.Character, typeof(Transform), true);
            rig.Skeleton = (Transform)EditorGUILayout.ObjectField(SkeletonLabel, rig.Skeleton, typeof(Transform), true);
            rig.Model = (GameObject)EditorGUILayout.ObjectField(ModelLabel, rig.Model, typeof(GameObject), true);
        }
    }
}
