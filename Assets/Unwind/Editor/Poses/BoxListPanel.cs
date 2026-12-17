using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;

namespace Unwind.Editor.Poses
{
    /// <summary>The window section that lists the draft's boxes and edits the selected one; edits are recorded for Undo.</summary>
    internal static class BoxListPanel
    {
        private const float MinSize = 0.01f;

        /// <summary>Draws both lists and the selected box; returns whether boxes or the selection changed.</summary>
        public static bool Draw(BoxDraft draft, PoseEditorStyles styles)
        {
            EditorGUILayout.LabelField("Collision Boxes", EditorStyles.boldLabel);
            var changed = DrawList(draft, BoxKind.Hurtbox, styles);
            EditorGUILayout.Space(4);
            changed |= DrawList(draft, BoxKind.Hitbox, styles);
            return DrawSelected(draft) | changed;
        }

        private static bool DrawList(BoxDraft draft, BoxKind kind, PoseEditorStyles styles)
        {
            if (DrawHeader(kind))
            {
                Undo.RecordObject(draft, "Add Box");
                draft.Add(kind);
                return true;
            }

            var boxes = draft.Boxes(kind);
            using var indent = new EditorGUI.IndentLevelScope();
            if (boxes.Count == 0)
            {
                EditorGUILayout.LabelField("(none)", styles.Subtle);
                return false;
            }
            for (var i = 0; i < boxes.Count; i++)
            {
                var selected = draft.IsSelected(kind, i);
                using (new EditorGUILayout.HorizontalScope(selected ? styles.RowSelected : styles.RowNormal))
                {
                    if (GUILayout.Button($"{kind} {i}", selected ? EditorStyles.boldLabel : EditorStyles.label))
                    {
                        draft.Select(kind, i);
                        return true;
                    }
                    GUILayout.FlexibleSpace();
                    if (!GUILayout.Button("✕", GUILayout.Width(22), GUILayout.Height(16))) continue;
                }
                Undo.RecordObject(draft, "Remove Box");
                draft.RemoveAt(kind, i);
                return true;
            }
            return false;
        }

        /// <summary>The coloured title and the add button; returns whether add was pressed.</summary>
        private static bool DrawHeader(BoxKind kind)
        {
            using var row = new EditorGUILayout.HorizontalScope();
            var colour = GUI.color;
            GUI.color = BoxColors.Accent(kind);
            EditorGUILayout.LabelField($"● {kind}es", GUILayout.Width(90));
            GUI.color = colour;
            GUILayout.FlexibleSpace();
            return GUILayout.Button("+ Add", GUILayout.Width(54), GUILayout.Height(17));
        }

        private static bool DrawSelected(BoxDraft draft)
        {
            if (!draft.TryGetSelection(out var kind, out var index)) return false;
            var box = draft.Boxes(kind)[index];

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField($"Selected: {kind} [{index}]", EditorStyles.boldLabel);
            using var check = new EditorGUI.ChangeCheckScope();
            float3 center = EditorGUILayout.Vector3Field("Center", box.Center);
            float3 size = EditorGUILayout.Vector3Field("Size", box.Extents);
            if (!check.changed) return false;

            Undo.RecordObject(draft, "Edit Box");
            draft.Set(kind, index, AuthoredBox.CreateFromCenterAndExtents(center, math.max(size, MinSize)));
            return true;
        }
    }
}
