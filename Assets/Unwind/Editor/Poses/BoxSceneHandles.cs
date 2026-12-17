using Unity.Mathematics;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.Rendering;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;

namespace Unwind.Editor.Poses
{
    /// <summary>
    /// Scene view drawing of a <see cref="BoxDraft"/>: wireframes, a move and resize handle on the selected
    /// box, and optionally the simulation rectangles. Boxes are axis aligned, offset by the character's position.
    /// </summary>
    internal sealed class BoxSceneHandles
    {
        private readonly BoxBoundsHandle _bounds = new();
        private readonly FighterBoxOverlay _overlay = new();

        /// <summary>Draws every box; returns whether the selected box was edited (recorded for Undo).</summary>
        public bool Draw(BoxDraft draft, float3 origin, bool showFighterBoxes)
        {
            var zTest = Handles.zTest;
            Handles.zTest = CompareFunction.Always;
            var changed = DrawKind(draft, BoxKind.Hurtbox, origin, showFighterBoxes);
            changed |= DrawKind(draft, BoxKind.Hitbox, origin, showFighterBoxes);
            Handles.zTest = zTest;
            return changed;
        }

        private bool DrawKind(BoxDraft draft, BoxKind kind, float3 origin, bool showFighterBoxes)
        {
            var boxes = draft.Boxes(kind);
            var changed = false;
            for (var i = 0; i < boxes.Count; i++)
            {
                if (showFighterBoxes) _overlay.Draw(origin, boxes[i], kind);
                if (draft.IsSelected(kind, i))
                {
                    changed |= DrawSelected(draft, kind, i, origin);
                    continue;
                }
                Handles.color = BoxColors.Wire(kind);
                Handles.DrawWireCube(origin + boxes[i].Center, boxes[i].Extents);
            }
            return changed;
        }

        private bool DrawSelected(BoxDraft draft, BoxKind kind, int index, float3 origin)
        {
            var box = draft.Boxes(kind)[index];
            Handles.color = BoxColors.Selected(kind);
            using var check = new EditorGUI.ChangeCheckScope();
            _bounds.center = Handles.PositionHandle(origin + box.Center, Quaternion.identity);
            _bounds.size = box.Extents;
            _bounds.DrawHandle();
            if (!check.changed) return false;

            Undo.RecordObject(draft, "Edit Box");
            draft.Set(kind, index, AuthoredBox.CreateFromCenterAndExtents((float3)_bounds.center - origin, _bounds.size));
            return true;
        }
    }
}
