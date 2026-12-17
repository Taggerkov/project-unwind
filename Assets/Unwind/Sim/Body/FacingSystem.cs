using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Turns each fighter toward its opponent when its move state allows turning.</summary>
    [BurstCompile]
    public partial struct FacingSystem : ISystem
    {
        /// <summary>Applies auto-facing to both fighters.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (body, move, combatant) in SystemAPI.Query<RefRW<Body>, RefRO<MoveState>, RefRO<Combatant>>())
            {
                var opponentX = SystemAPI.GetComponent<Body>(combatant.ValueRO.Opponent).Position.x;
                body.ValueRW.Facing = Facing.Auto(move.ValueRO, body.ValueRO.Facing, body.ValueRO.Position.x, opponentX);
            }
        }
    }
}
