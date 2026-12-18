using System.Collections.Generic;
using UnityEngine;

namespace Unwind.Editor.Poses
{
    /// <summary>Names the bones of a skeleton by path, the key <see cref="Unwind.Data.BoneData.Name"/> uses.</summary>
    internal static class BonePaths
    {
        /// <summary>
        /// Every transform from <paramref name="root"/> down, depth first, each with its slash separated path
        /// starting at the root's own name (for example <c>Rig/CHARA_ROOT/Hips</c>).
        /// </summary>
        public static List<(string Path, Transform Bone)> Collect(Transform root)
        {
            var bones = new List<(string, Transform)>();
            Walk(root, root.name, bones);
            return bones;
        }

        private static void Walk(Transform bone, string path, List<(string, Transform)> bones)
        {
            bones.Add((path, bone));
            foreach (Transform child in bone) Walk(child, path + "/" + child.name, bones);
        }
    }
}
