using System.Collections.Generic;
using Unwind.Data;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>The bone hierarchy of a character, which poses are written to.</summary>
    public sealed class PoseRig : MonoBehaviour
    {
        [Tooltip("The root of the character's bone hierarchy.")]
        [SerializeField] private Transform skeletonRoot;

        Dictionary<string, Transform> _bonesByPath;

        /// <summary>
        /// Matches the bones of a pose to transforms of this skeleton by path (root name first, slash
        /// separated). Bones with no matching transform are left out; null bones give an empty pose.
        /// </summary>
        public BoundPose Bind(BoneData[] bones)
        {
            if (bones == null || bones.Length == 0) return default;
            _bonesByPath ??= MapBones(skeletonRoot);

            var targets = new List<Transform>(bones.Length);
            var matched = new List<BoneData>(bones.Length);
            foreach (var bone in bones)
            {
                if (bone.Name == null || !_bonesByPath.TryGetValue(bone.Name, out var target)) continue;
                targets.Add(target);
                matched.Add(bone);
            }
            return new BoundPose(targets.ToArray(), matched.ToArray());
        }

        static Dictionary<string, Transform> MapBones(Transform root)
        {
            var map = new Dictionary<string, Transform>();
            if (root) AddBones(map, root, root.name);
            return map;
        }

        static void AddBones(Dictionary<string, Transform> map, Transform bone, string path)
        {
            map[path] = bone;
            foreach (Transform child in bone)
                AddBones(map, child, path + "/" + child.name);
        }
    }
}
