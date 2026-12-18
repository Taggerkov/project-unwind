using UnityEditor;
using UnityEngine;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>The window section that picks the pose id: a block (collection) and, optionally, an offset in it.</summary>
    internal static class PoseIdPanel
    {
        private static readonly GUIContent BlockLabel = new("Move Block", "Each block holds 100 poses. Block 0 holds IDs 0 to 99, block 1 IDs 100 to 199, and so on.");
        private static readonly GUIContent OffsetLabel = new("Pose Offset", "Index within the block (0 to 99).");

        /// <summary>Draws the fields; returns whether the address changed.</summary>
        public static bool Draw(ref PoseAddress address, bool showOffset, bool exists, PoseEditorStyles styles)
        {
            EditorGUILayout.LabelField("Pose ID", EditorStyles.boldLabel);
            var changed = false;

            using (var check = new EditorGUI.ChangeCheckScope())
            {
                var block = EditorGUILayout.IntField(BlockLabel, address.Block);
                if (check.changed)
                {
                    address.Block = Mathf.Max(0, block);
                    changed = true;
                }
            }
            EditorGUILayout.LabelField(Describe((uint)address.Block), styles.Subtle);
            EditorGUILayout.Space(2);
            if (!showOffset) return changed;

            using (var check = new EditorGUI.ChangeCheckScope())
            {
                address.Offset = EditorGUILayout.IntSlider(OffsetLabel, address.Offset, 0, (int)PoseIds.PerCollection - 1);
                changed |= check.changed;
            }
            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField(
                exists ? $"ID:  {address.Id}   already exists, will overwrite" : $"ID:  {address.Id}",
                exists ? styles.Warning : styles.Subtle);
            return changed;
        }

        private static string Describe(uint block)
        {
            var range = $"Block {block}  covers IDs  {PoseIds.Global(block, 0)}  to  {PoseIds.Global(block, PoseIds.PerCollection - 1)}";
            return ReservedSlot.TryGet(block, out var slot)
                ? $"{range}  ({(slot.IsBlock ? "block" : "damage")} poses, hit level {slot.Level})"
                : range;
        }
    }
}
