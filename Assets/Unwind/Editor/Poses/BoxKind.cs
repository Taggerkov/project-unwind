namespace Unwind.Editor.Poses
{
    /// <summary>The two box lists of a pose.</summary>
    internal enum BoxKind
    {
        /// <summary>A volume that can be hit.</summary>
        Hurtbox,

        /// <summary>A volume that hits while the move is active.</summary>
        Hitbox,
    }
}
