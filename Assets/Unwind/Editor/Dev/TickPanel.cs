using UnityEditor;
using UnityEngine;
using Unwind.App;

namespace Unwind.Editor.Dev
{
    /// <summary>The tick panel: auto tick, a time scale while it runs, and a single step while it does not.</summary>
    internal sealed class TickPanel
    {
        static readonly float[] Scales = { 0.5f, 1f, 2f };
        static readonly string[] ScaleLabels = { "0.5x", "1x", "2x" };

        /// <summary>Draws the panel.</summary>
        public void Draw(DevControls controls)
        {
            EditorGUILayout.LabelField("Tick", EditorStyles.boldLabel);
            controls.AutoTick = EditorGUILayout.Toggle("Auto Tick", controls.AutoTick);

            using (new EditorGUI.DisabledScope(!controls.AutoTick))
            {
                var current = System.Array.IndexOf(Scales, controls.TimeScale);
                var chosen = GUILayout.Toolbar(current, ScaleLabels);
                if (chosen != current && chosen >= 0) controls.TimeScale = Scales[chosen];
            }

            using (new EditorGUI.DisabledScope(controls.AutoTick || !controls.InMatch))
                if (GUILayout.Button("Single Step")) controls.StepOnce();
        }
    }
}
