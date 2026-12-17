using UnityEditor;
using UnityEngine;
using Unwind.App;

namespace Unwind.Editor.Dev
{
    /// <summary>The Combat tab: who drives each fighter and what it is doing, and the hitbox and input history overlays.</summary>
    internal sealed class CombatTab
    {
        static readonly string[] SlotNames = { "Player One", "Player Two" };

        /// <summary>Draws the tab.</summary>
        public void Draw(DevControls controls)
        {
            var choices = ControllerChoices.Of(controls.Players);
            using (new GUILayout.HorizontalScope())
            {
                for (var slot = 0; slot < SlotNames.Length; slot++) DrawSlot(controls, choices, slot);
            }

            EditorGUILayout.Space();
            controls.InputHistoryShown = EditorGUILayout.Toggle("Input History", controls.InputHistoryShown);
            controls.BoxesShown = EditorGUILayout.Toggle("Hitboxes", controls.BoxesShown);
        }

        static void DrawSlot(DevControls controls, ControllerChoices choices, int slot)
        {
            using (new GUILayout.VerticalScope())
            {
                GUILayout.Label(SlotNames[slot], EditorStyles.boldLabel);
                var current = choices.IndexOf(controls.ControlOf(slot));
                var chosen = EditorGUILayout.Popup("Controller", current, choices.Labels);
                if (chosen != current) controls.SetControl(slot, choices[chosen]);
                GUILayout.Label(controls.Describe(slot));
            }
        }
    }
}
