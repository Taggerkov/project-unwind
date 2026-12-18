using System;
using UnityEditor;
using UnityEngine;

namespace Unwind.Editor.Poses
{
    /// <summary>Small utility window that picks a global pose id with a slider and confirms it.</summary>
    internal sealed class PosePickerWindow : EditorWindow
    {
        private const int MaxId = 99999;

        private int _id;
        private Action<uint> _onConfirm;

        /// <summary>Opens the picker at <paramref name="initialId"/>; <paramref name="onConfirm"/> receives the chosen id.</summary>
        public static void Open(uint initialId, Action<uint> onConfirm)
        {
            var window = GetWindow<PosePickerWindow>(true, "Copy Boxes From Pose", true);
            window.minSize = window.maxSize = new Vector2(800, 120);
            window._id = (int)initialId;
            window._onConfirm = onConfirm;
            window.ShowUtility();
        }

        private void OnGUI()
        {
            if (_onConfirm == null)
            {
                Close(); // the callback does not survive a code reload
                return;
            }
            EditorGUILayout.Space(10);
            _id = EditorGUILayout.IntSlider("Pose ID", _id, 0, MaxId);
            EditorGUILayout.Space(10);
            if (!GUILayout.Button("Confirm", GUILayout.Height(28))) return;
            _onConfirm((uint)_id);
            Close();
        }
    }
}
