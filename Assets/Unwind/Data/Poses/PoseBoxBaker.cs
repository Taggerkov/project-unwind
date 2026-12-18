using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unwind.Sim;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;

namespace Unwind.Data
{
    /// <summary>
    /// Bakes the hurtboxes and hitboxes of a pose sheet into a <see cref="PoseBoxBlob"/>.
    /// </summary>
    /// <remarks>
    /// Authored boxes live in the space of the fighter's facing root. That root is turned 90 degrees
    /// about world Y at spawn, so with the fighter facing right local +Z is world +X and local +Y is
    /// world +Y, while local X runs along world Z, the depth axis. Facing left turned the root a further
    /// 180 degrees, sending local +Z to world -X: a mirror of the forward axis only. Hence a simulation
    /// box takes X from local Z (forward) and Y from local Y (up), drops local X, and
    /// <see cref="Box.ToWorld"/> applies facing by multiplying X.
    /// </remarks>
    public static class PoseBoxBaker
    {
        /// <summary>Bakes every reachable pose of a sheet, with its default pose (if authored) as the fallback range.</summary>
        public static BlobAssetReference<PoseBoxBlob> Bake(CombatantPoseSheet sheet, Allocator allocator)
        {
            var ids = new List<uint>();
            var poses = new List<Pose>();
            foreach (var (id, pose) in sheet.AllPoses())
            {
                ids.Add(id);
                poses.Add(pose);
            }
            return Bake(ids.ToArray(), poses.ToArray(), allocator, sheet.HasDefaultPose ? sheet.DefaultPose : null);
        }

        /// <summary>
        /// Bakes poses given with their global ids, in any order. Ids must be distinct; null box arrays count as empty.
        /// The boxes of <paramref name="defaultPose"/> serve poses the blob lacks; without one those get no boxes.
        /// </summary>
        public static BlobAssetReference<PoseBoxBlob> Bake(uint[] poseIds, Pose[] poses, Allocator allocator, Pose? defaultPose = null)
        {
            if (poseIds.Length != poses.Length)
                throw new ArgumentException("Every pose needs exactly one id.", nameof(poses));

            var order = SortedOrder(poseIds);
            var fallback = defaultPose ?? default;
            var boxCount = Count(fallback.Hurtboxes) + Count(fallback.Hitboxes);
            foreach (var pose in poses) boxCount += Count(pose.Hurtboxes) + Count(pose.Hitboxes);

            using var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<PoseBoxBlob>();
            var ids = builder.Allocate(ref root.PoseIds, poses.Length);
            var hurt = builder.Allocate(ref root.Hurt, poses.Length);
            var hit = builder.Allocate(ref root.Hit, poses.Length);
            var boxes = builder.Allocate(ref root.Boxes, boxCount);

            var next = 0;
            for (var i = 0; i < order.Length; i++)
            {
                var pose = poses[order[i]];
                ids[i] = poseIds[order[i]];
                hurt[i] = Append(boxes, ref next, pose.Hurtboxes);
                hit[i] = Append(boxes, ref next, pose.Hitboxes);
            }
            root.DefaultHurt = Append(boxes, ref next, fallback.Hurtboxes);
            root.DefaultHit = Append(boxes, ref next, fallback.Hitboxes);
            return builder.CreateBlobAssetReference<PoseBoxBlob>(allocator);
        }

        /// <summary>An authored box as a simulation box: X from local Z (forward), Y from local Y (up).</summary>
        public static Box ToFighterBox(in AuthoredBox authored) => new()
        {
            Min = math.min(authored.Min.zy, authored.Max.zy),
            Max = math.max(authored.Min.zy, authored.Max.zy),
        };

        /// <summary>Indices into <paramref name="ids"/> by ascending id; throws on a duplicate.</summary>
        private static int[] SortedOrder(uint[] ids)
        {
            var keys = (uint[])ids.Clone();
            var order = new int[ids.Length];
            for (var i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(keys, order);
            for (var i = 1; i < keys.Length; i++)
                if (keys[i] == keys[i - 1])
                    throw new ArgumentException($"Pose id {keys[i]} appears twice.", nameof(ids));
            return order;
        }

        /// <summary>Writes boxes from <paramref name="next"/> on and returns their first index and count.</summary>
        private static int2 Append(BlobBuilderArray<Box> boxes, ref int next, AuthoredBox[] authored)
        {
            var range = new int2(next, Count(authored));
            for (var i = 0; i < range.y; i++) boxes[next++] = ToFighterBox(authored[i]);
            return range;
        }

        private static int Count(AuthoredBox[] boxes) => boxes?.Length ?? 0;
    }
}
