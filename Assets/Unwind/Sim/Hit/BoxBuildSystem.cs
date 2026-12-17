using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Fills each fighter's world hurtboxes from its pose, and its hitboxes while its hit is live.</summary>
    [BurstCompile]
    public partial struct BoxBuildSystem : ISystem
    {
        /// <summary>Rebuilds the boxes of both fighters.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (poses, body, move, hit, hurtboxes, hitboxes) in
                     SystemAPI.Query<RefRO<PoseBoxes>, RefRO<Body>, RefRO<MoveState>, RefRO<ActiveHit>, DynamicBuffer<Hurtbox>, DynamicBuffer<Hitbox>>())
            {
                var hurt = hurtboxes.Reinterpret<Box>();
                var strike = hitboxes.Reinterpret<Box>();
                if (!poses.ValueRO.Value.IsCreated)
                {
                    hurt.Clear();
                    strike.Clear();
                    continue;
                }

                ref var blob = ref poses.ValueRO.Value.Value;
                var poseId = move.ValueRO.PoseId;
                var origin = body.ValueRO.Position;
                var facing = body.ValueRO.Facing;
                PoseBoxRules.Place(ref blob.Boxes, blob.HurtRange(poseId), origin, facing, hurt);
                if (PoseBoxRules.HitboxesLive(hit.ValueRO, move.ValueRO))
                    PoseBoxRules.Place(ref blob.Boxes, blob.HitRange(poseId), origin, facing, strike);
                else
                    strike.Clear();
            }
        }
    }
}
