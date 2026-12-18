using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Axis-aligned rectangle.</summary>
    public struct Box
    {
        public float2 Min;
        public float2 Max;

        public readonly bool Overlaps(in Box other) =>
            Min.x <= other.Max.x && Max.x >= other.Min.x && Min.y <= other.Max.y && Max.y >= other.Min.y;

        /// <summary>A box given relative to a fighter (X forward) placed in the world.</summary>
        public readonly Box ToWorld(float2 origin, sbyte facing)
        {
            var x0 = origin.x + Min.x * facing;
            var x1 = origin.x + Max.x * facing;
            return new Box
            {
                Min = new float2(math.min(x0, x1), origin.y + Min.y),
                Max = new float2(math.max(x0, x1), origin.y + Max.y),
            };
        }
    }

    /// <summary>World-space hurtboxes of a fighter this tick.</summary>
    [InternalBufferCapacity(8)]
    public struct Hurtbox : IBufferElementData { public Box World; }

    /// <summary>World-space hitboxes of a fighter this tick.</summary>
    [InternalBufferCapacity(4)]
    public struct Hitbox : IBufferElementData { public Box World; }

    /// <summary>Hits of the running move that already struck someone. On the attacker; cleared when a move starts.</summary>
    [InternalBufferCapacity(4)]
    public struct HitMemory : IBufferElementData
    {
        public uint HitId;
        public byte VictimSlot;
    }

    /// <summary>Boxes of every pose of a character, relative to the fighter with X forward.</summary>
    public struct PoseBoxBlob
    {
        /// <summary>Global pose ids, ascending.</summary>
        public BlobArray<uint> PoseIds;
        /// <summary>Per pose: first index and count into Boxes for hurtboxes.</summary>
        public BlobArray<int2> Hurt;
        /// <summary>Per pose: first index and count into Boxes for hitboxes.</summary>
        public BlobArray<int2> Hit;
        public BlobArray<Box> Boxes;
        /// <summary>First index and count into Boxes used for hurtboxes of a pose the sheet does not have (the sheet's default pose).</summary>
        public int2 DefaultHurt;
        /// <summary>First index and count into Boxes used for hitboxes of a pose the sheet does not have.</summary>
        public int2 DefaultHit;

        /// <summary>Hurtbox range of a pose; the default range when the sheet has no such pose.</summary>
        public int2 HurtRange(uint poseId)
        {
            var index = IndexOf(poseId);
            return index < 0 ? DefaultHurt : Hurt[index];
        }

        /// <summary>Hitbox range of a pose; the default range when the sheet has no such pose.</summary>
        public int2 HitRange(uint poseId)
        {
            var index = IndexOf(poseId);
            return index < 0 ? DefaultHit : Hit[index];
        }

        /// <summary>Index of a pose, or -1 when the sheet has no such pose (the placeholder 999 poses, for one).</summary>
        public int IndexOf(uint poseId)
        {
            int lo = 0, hi = PoseIds.Length - 1;
            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                var id = PoseIds[mid];
                if (id == poseId) return mid;
                if (id < poseId) lo = mid + 1; else hi = mid - 1;
            }
            return -1;
        }
    }

    public struct PoseBoxes : IComponentData
    {
        public BlobAssetReference<PoseBoxBlob> Value;
    }
}
