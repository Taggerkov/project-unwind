using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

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
            foreach (var (poses, body, move, hit, hurtboxes, hitboxes, entity) in
                     SystemAPI.Query<RefRO<PoseBoxes>, RefRO<Body>, RefRO<MoveState>, RefRO<ActiveHit>, DynamicBuffer<Hurtbox>, DynamicBuffer<Hitbox>>().WithEntityAccess())
            {
                var hurt = hurtboxes.Reinterpret<Box>();
                var strike = hitboxes.Reinterpret<Box>();
                if (SystemAPI.HasComponent<FrameContacts>(entity))
                {
                    var data = SystemAPI.GetComponent<FrameContacts>(entity);
                    ref var sheet = ref data.Value.Value;
                    var guarded = SystemAPI.GetComponent<Endurance>(entity).Guarded;
                    var clip = sheet.Clips[ContactClip.Index(move.ValueRO.MoveId, guarded)];
                    var frame = sheet.Frames[clip.Start + clip.Sample(move.ValueRO, SystemAPI.GetComponent<Stun>(entity).Ticks)];
                    var input = new InputView(SystemAPI.GetBuffer<InputSample>(entity).AsNativeArray(),
                        SystemAPI.GetComponent<InputCursor>(entity), body.ValueRO.Facing);
                    var role = DuelRules.Role(state.EntityManager, entity);
                    var other = SystemAPI.GetComponent<Combatant>(entity).Opponent;
                    var attack = PoseBoxRules.HitboxesLive(SystemAPI.GetComponent<ActiveHit>(other),
                        SystemAPI.GetComponent<MoveState>(other)) ? DuelRules.Role(state.EntityManager, other) : DuelRole.Standard;
                    var block = DuelRules.Blocks(move.ValueRO, input.Current.Direction, guarded, attack)
                        || role == DuelRole.Parry && move.ValueRO.Phase == CombatPhase.Active && attack != DuelRole.Grab;
                    var targets = new int2(frame.First, frame.Body + (block ? frame.Shield : 0));
                    if (DuelRules.Protected(role, move.ValueRO.Frame)) targets.y = 0;
                    var attacks = new int2(frame.First + frame.Body + frame.Shield,
                        PoseBoxRules.HitboxesLive(hit.ValueRO, move.ValueRO) ? frame.Strike : 0);
                    PoseBoxRules.Place(ref sheet.Boxes, targets, body.ValueRO.Position, body.ValueRO.Facing, hurt);
                    PoseBoxRules.Place(ref sheet.Boxes, attacks, body.ValueRO.Position, body.ValueRO.Facing, strike);
                    continue;
                }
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
