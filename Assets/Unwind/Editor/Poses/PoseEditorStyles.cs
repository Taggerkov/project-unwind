using UnityEditor;
using UnityEngine;

namespace Unwind.Editor.Poses
{
    /// <summary>Text and row styles of the pose editor; build it inside OnGUI, where editor styles exist.</summary>
    internal sealed class PoseEditorStyles
    {
        /// <summary>Bold orange mini label for overwrite warnings.</summary>
        public readonly GUIStyle Warning = new(EditorStyles.miniLabel)
        {
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.6f, 0.1f) },
        };

        /// <summary>Dimmed mini label for secondary information.</summary>
        public readonly GUIStyle Subtle = new(EditorStyles.miniLabel)
        {
            normal = { textColor = new Color(0.65f, 0.65f, 0.65f) },
        };

        /// <summary>Background of the selected box row.</summary>
        public readonly GUIStyle RowSelected = new(EditorStyles.helpBox);

        /// <summary>Background of an unselected box row.</summary>
        public readonly GUIStyle RowNormal = GUIStyle.none;
    }
}
