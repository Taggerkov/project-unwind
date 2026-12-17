using UnityEngine;

namespace Unwind.Editor.Poses
{
    /// <summary>Colours of each box kind in the window and in the scene view.</summary>
    internal static class BoxColors
    {
        /// <summary>Label colour of the kind's list in the window.</summary>
        public static Color Accent(BoxKind kind) => kind == BoxKind.Hurtbox ? new Color(0.25f, 0.85f, 0.25f) : new Color(0.85f, 0.25f, 0.25f);

        /// <summary>Wireframe colour of an unselected box.</summary>
        public static Color Wire(BoxKind kind) => Base(kind, 0.3f);

        /// <summary>Colour of the selected box and its handles.</summary>
        public static Color Selected(BoxKind kind) => Base(kind, 0.8f);

        /// <summary>Fill of the simulation rectangle.</summary>
        public static Color FighterFill(BoxKind kind) => Base(kind, 0.08f);

        /// <summary>Outline of the simulation rectangle.</summary>
        public static Color FighterOutline(BoxKind kind) => Base(kind, 0.6f);

        private static Color Base(BoxKind kind, float alpha) =>
            kind == BoxKind.Hurtbox ? new Color(0.2f, 1f, 0.2f, alpha) : new Color(1f, 0.2f, 0.2f, alpha);
    }
}
