using UnityEditor;
using UnityEngine;

namespace Unwind.Audio.Editor
{
    /// <summary>Drawing helpers shared by the audio window tabs.</summary>
    internal static class AudioGui
    {
        private static readonly Color SeparatorColor = new(0.5f, 0.5f, 0.5f, 0.5f);

        /// <summary>Draws a one pixel separator line.</summary>
        public static void Separator()
        {
            EditorGUI.DrawRect(EditorGUILayout.GetControlRect(false, 1), SeparatorColor);
            EditorGUILayout.Space(4);
        }

        /// <summary>Draws a labelled slider; returns true and the new value when the user moved it.</summary>
        public static bool Slider(string label, float current, float max, out float next)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(label, GUILayout.Width(60));
            next = EditorGUILayout.Slider(current, 0f, max);
            EditorGUILayout.EndHorizontal();
            return !Mathf.Approximately(next, current);
        }

        /// <summary>Draws a fade target, a length and a button; returns true when the button was pressed.</summary>
        public static bool FadeControl(ref float target, ref float seconds)
        {
            EditorGUILayout.BeginHorizontal();
            target = EditorGUILayout.Slider("Fade to", target, 0f, 1f);
            seconds = Mathf.Max(0f, EditorGUILayout.FloatField(seconds, GUILayout.Width(40)));
            var pressed = GUILayout.Button("Fade", GUILayout.Width(50));
            EditorGUILayout.EndHorizontal();
            return pressed;
        }
    }
}
