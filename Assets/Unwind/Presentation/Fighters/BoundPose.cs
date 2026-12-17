using Unwind.Data;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>A pose whose bones are already matched to the transforms of one skeleton.</summary>
    public readonly struct BoundPose
    {
        readonly Transform[] _targets;
        readonly BoneData[] _bones;

        /// <summary>Pairs each target transform with the bone data at the same index.</summary>
        public BoundPose(Transform[] targets, BoneData[] bones)
        {
            _targets = targets;
            _bones = bones;
        }

        /// <summary>Writes the local position, rotation and scale of every matched bone.</summary>
        public void Apply()
        {
            if (_targets == null) return;
            for (var i = 0; i < _targets.Length; i++)
            {
                var target = _targets[i];
                ref readonly var bone = ref _bones[i];
                target.SetLocalPositionAndRotation(bone.LocalPosition, bone.LocalRotation);
                target.localScale = bone.LocalScale;
            }
        }
    }
}
