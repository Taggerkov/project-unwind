using UnityEditor;
using UnityEngine;

namespace Unwind.Editor.Poses
{
    /// <summary>The window section that saves the sheet's default pose.</summary>
    internal static class DefaultPosePanel
    {
        /// <summary>Draws a warning when no default pose exists and the save button; returns whether it was pressed.</summary>
        public static bool Draw(bool hasDefaultPose)
        {
            if (!hasDefaultPose)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.HelpBox("No default pose found!", MessageType.Warning);
            }
            EditorGUILayout.Space(4);
            return GUILayout.Button(
                new GUIContent("Save to Default Pose", "Saves the current bones and boxes as the default pose, then clears the boxes."),
                GUILayout.Height(28));
        }
    }
}
