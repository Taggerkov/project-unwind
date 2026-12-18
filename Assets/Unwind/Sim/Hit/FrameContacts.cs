using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    public struct FrameContacts : IComponentData
    {
        public BlobAssetReference<ContactSheet> Value;
    }

    public struct ContactSheet
    {
        public BlobArray<ContactClip> Clips;
        public BlobArray<ContactFrame> Frames;
        public BlobArray<Box> Boxes;
    }

    public struct ContactFrame
    {
        // Body, blocking shield, and striking surfaces are contiguous in this order.
        public int First, Body, Shield, Strike;
    }

    public struct ContactClip
    {
        public int Start, Length;
        public bool Loop;

        public static int Index(int move, bool guarded) => math.max(0, move) * 2 + (guarded ? 1 : 0);

        // Animation and simulation must resample reactions identically, including shorter guarded stun.
        public readonly int Sample(in MoveState move, int stunTicks)
        {
            int frame = move.Frame;
            if (move.Phase is CombatPhase.Hitstun or CombatPhase.Blockstun && stunTicks > 1)
                frame = frame * (Length - 1) / (stunTicks - 1);
            return Loop ? frame % Length : math.min(frame, Length - 1);
        }
    }
}
