using System;
using Unity.Mathematics.Geometry;

namespace Unwind.Data
{
    /// <summary>
    /// One animation frame: bone transforms plus hurtboxes and hitboxes in the space of the fighter's
    /// facing root (local Z forward, local Y up, local X depth). <see cref="PoseBoxBaker"/> turns the
    /// boxes into simulation boxes.
    /// </summary>
    [Serializable]
    public struct Pose
    {
        /// <summary>Bone transforms of the frame.</summary>
        public BoneData[] Bones;

        /// <summary>Volumes that can be hit.</summary>
        public MinMaxAABB[] Hurtboxes;

        /// <summary>Volumes that hit while the move is active.</summary>
        public MinMaxAABB[] Hitboxes;
    }
}
