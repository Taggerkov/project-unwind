using UnityEditor;
using UnityEngine;

namespace Unwind.Editor.Poses
{
    /// <summary>The window row of box actions: copy boxes from other poses, save, clear.</summary>
    internal static class BoxActionsPanel
    {
        private static readonly GUIContent CopyFromLabel = new("Copy From...", "Copy the boxes of any pose, picked by id.");
        private static readonly GUIContent PreviousLabel = new("<-", "Copy the boxes of the previous pose in the block.");
        private static readonly GUIContent NextLabel = new("->", "Copy the boxes of the next pose in the block.");
        private static readonly GUIContent ClearLabel = new("Clear", "Remove every box.");

        /// <summary>Draws the row; returns the button pressed.</summary>
        public static BoxAction Draw(uint id)
        {
            GUILayout.Label("Box Edit Actions", EditorStyles.boldLabel);
            using var row = new EditorGUILayout.HorizontalScope();
            var action = BoxAction.None;
            if (Small(CopyFromLabel)) action = BoxAction.CopyFrom;
            if (Small(PreviousLabel)) action = BoxAction.CopyPrevious;
            if (GUILayout.Button($"Save Boxes →  ID {id}", GUILayout.Height(28))) action = BoxAction.Save;
            if (Small(NextLabel)) action = BoxAction.CopyNext;
            if (Small(ClearLabel)) action = BoxAction.Clear;
            return action;
        }

        private static bool Small(GUIContent label) => GUILayout.Button(label, GUILayout.ExpandWidth(false), GUILayout.Height(28));
    }
}
