using System;
using UnityEngine;

namespace Unwind.Data
{
    /// <summary>Local transform of one bone in a pose.</summary>
    [Serializable]
    public struct BoneData
    {
        /// <summary>Path of the bone below the skeleton root, for example <c>Rig/CHARA_ROOT/Hips</c>.</summary>
        public string Name;

        /// <summary>Position relative to the parent bone.</summary>
        public Vector3 LocalPosition;

        /// <summary>Rotation relative to the parent bone.</summary>
        public Quaternion LocalRotation;

        /// <summary>Scale relative to the parent bone.</summary>
        public Vector3 LocalScale;
    }
}
