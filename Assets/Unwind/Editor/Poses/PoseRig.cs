using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using Unwind.Data;
using Pose = Unwind.Data.Pose;

namespace Unwind.Editor.Poses
{
    /// <summary>The scene objects a pose is captured from and applied to, chosen by the author.</summary>
    [Serializable]
    internal sealed class PoseRig
    {
        /// <summary>Scene object whose position is the origin of the boxes.</summary>
        [field: SerializeField] public Transform Character { get; set; }

        /// <summary>Root of the bone hierarchy; bone paths start at its name.</summary>
        [field: SerializeField] public Transform Skeleton { get; set; }

        /// <summary>Scene object animation clips are sampled on (the imported model the clips bind to).</summary>
        [field: SerializeField] public GameObject Model { get; set; }

        /// <summary>Whether poses can be captured, applied and boxes placed.</summary>
        public bool IsBound => Character && Skeleton;

        /// <summary>Whether clips can also be sampled.</summary>
        public bool CanSample => IsBound && Model;

        /// <summary>World position of the box origin.</summary>
        public float3 Origin => Character.position;

        /// <summary>The current local transform of every bone.</summary>
        public BoneData[] CaptureBones()
        {
            var bones = BonePaths.Collect(Skeleton);
            var data = new BoneData[bones.Count];
            for (var i = 0; i < data.Length; i++)
            {
                var (path, bone) = bones[i];
                data[i] = new BoneData
                {
                    Name = path,
                    LocalPosition = bone.localPosition,
                    LocalRotation = bone.localRotation,
                    LocalScale = bone.localScale,
                };
            }
            return data;
        }

        /// <summary>Sets every bone the pose names to its stored transform; bones the skeleton lacks are skipped.</summary>
        public void Apply(in Pose pose)
        {
            if (pose.Bones == null) return;
            var byPath = new Dictionary<string, Transform>();
            foreach (var (path, bone) in BonePaths.Collect(Skeleton)) byPath[path] = bone;
            foreach (var data in pose.Bones)
            {
                if (!byPath.TryGetValue(data.Name, out var bone)) continue;
                bone.localPosition = data.LocalPosition;
                bone.localRotation = data.LocalRotation;
                bone.localScale = data.LocalScale;
            }
        }
    }
}
