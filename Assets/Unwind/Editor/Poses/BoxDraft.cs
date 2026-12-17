using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using Unwind.Data;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;
using Pose = Unwind.Data.Pose;

namespace Unwind.Editor.Poses
{
    /// <summary>
    /// The boxes of the pose being edited and the selected box. A hidden object of its own, so that Undo
    /// records box edits without touching the window's other state.
    /// </summary>
    internal sealed class BoxDraft : ScriptableObject
    {
        private static readonly AuthoredBox NewBox = new(new float3(-0.25f, 0f, -0.1f), new float3(0.25f, 0.5f, 0.1f));

        [SerializeField] private List<AuthoredBox> _hurtboxes = new();
        [SerializeField] private List<AuthoredBox> _hitboxes = new();
        [SerializeField] private BoxKind _selectedKind;
        [SerializeField] private int _selectedIndex = -1;

        /// <summary>A new draft that is neither shown nor saved.</summary>
        public static BoxDraft CreateHidden()
        {
            var draft = CreateInstance<BoxDraft>();
            draft.hideFlags = HideFlags.HideAndDontSave;
            return draft;
        }

        /// <summary>The boxes of one kind.</summary>
        public IReadOnlyList<AuthoredBox> Boxes(BoxKind kind) => List(kind);

        /// <summary>Whether the box at <paramref name="index"/> of <paramref name="kind"/> is selected.</summary>
        public bool IsSelected(BoxKind kind, int index) => _selectedIndex == index && _selectedKind == kind;

        /// <summary>The selected box, if any.</summary>
        public bool TryGetSelection(out BoxKind kind, out int index)
        {
            kind = _selectedKind;
            index = _selectedIndex;
            return index >= 0 && index < List(kind).Count;
        }

        /// <summary>Replaces the boxes with those of <paramref name="pose"/> and clears the selection.</summary>
        public void Load(in Pose pose)
        {
            Replace(_hurtboxes, pose.Hurtboxes);
            Replace(_hitboxes, pose.Hitboxes);
            ClearSelection();
        }

        /// <summary>Removes every box.</summary>
        public void Clear() => Load(default);

        /// <summary>Adds a default sized box and selects it.</summary>
        public void Add(BoxKind kind)
        {
            List(kind).Add(NewBox);
            Select(kind, List(kind).Count - 1);
        }

        /// <summary>Removes a box, keeping the selection on the same box where it still exists.</summary>
        public void RemoveAt(BoxKind kind, int index)
        {
            List(kind).RemoveAt(index);
            if (kind != _selectedKind) return;
            if (_selectedIndex == index) ClearSelection();
            else if (_selectedIndex > index) _selectedIndex--;
        }

        /// <summary>Replaces one box.</summary>
        public void Set(BoxKind kind, int index, in AuthoredBox box) => List(kind)[index] = box;

        /// <summary>Selects one box.</summary>
        public void Select(BoxKind kind, int index)
        {
            _selectedKind = kind;
            _selectedIndex = index;
        }

        /// <summary>The boxes as a pose with the given bones.</summary>
        public Pose ToPose(BoneData[] bones) => new()
        {
            Bones = bones,
            Hurtboxes = _hurtboxes.ToArray(),
            Hitboxes = _hitboxes.ToArray(),
        };

        private void ClearSelection() => _selectedIndex = -1;

        private List<AuthoredBox> List(BoxKind kind) => kind == BoxKind.Hurtbox ? _hurtboxes : _hitboxes;

        private static void Replace(List<AuthoredBox> list, AuthoredBox[] boxes)
        {
            list.Clear();
            list.AddRange(boxes ?? Array.Empty<AuthoredBox>());
        }
    }
}
