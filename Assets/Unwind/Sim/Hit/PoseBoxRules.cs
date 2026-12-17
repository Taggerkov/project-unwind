using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>World boxes of a fighter from the boxes of its current pose.</summary>
    public static class PoseBoxRules
    {
        /// <summary>Whether the hitboxes of the pose strike this tick: the move offers a hit and is in its active phase.</summary>
        public static bool HitboxesLive(in ActiveHit hit, in MoveState move) => hit.Enabled && move.Phase == CombatPhase.Active;

        /// <summary>Replaces <paramref name="into"/> with the boxes of a range placed at <paramref name="origin"/>, mirrored by facing.</summary>
        public static void Place(ref BlobArray<Box> boxes, int2 range, float2 origin, sbyte facing, DynamicBuffer<Box> into)
        {
            into.Clear();
            for (var i = 0; i < range.y; i++) into.Add(boxes[range.x + i].ToWorld(origin, facing));
        }
    }
}
