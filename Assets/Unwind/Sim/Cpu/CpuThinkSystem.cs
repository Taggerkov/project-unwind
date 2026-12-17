using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Writes the <see cref="InputCommand"/> of each CPU-controlled fighter, player one first, drawing from the match's random state.</summary>
    [BurstCompile]
    public partial struct CpuThinkSystem : ISystem
    {
        EntityQuery _fighters;

        /// <summary>Builds the query of fighters with CPU data; runs only with a match.</summary>
        public void OnCreate(ref SystemState state)
        {
            _fighters = state.GetEntityQuery(
                ComponentType.ReadOnly<Combatant>(), ComponentType.ReadOnly<CpuProfile>(),
                ComponentType.ReadWrite<CpuState>(), ComponentType.ReadWrite<CpuCooldown>());
            state.RequireForUpdate<MatchState>();
        }

        /// <summary>One decision per CPU fighter.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var em = state.EntityManager;
            var match = SystemAPI.GetSingleton<MatchState>();
            using var fighters = MoveFighters.BySlot(_fighters, em);
            foreach (var fighter in fighters)
            {
                var combatant = em.GetComponentData<Combatant>(fighter);
                if (combatant.Controller != ControllerKind.Cpu) continue;
                var seen = CpuObservation.Of(match,
                    em.GetComponentData<Body>(fighter), em.GetComponentData<MoveState>(fighter),
                    em.GetComponentData<Body>(combatant.Opponent), em.GetComponentData<MoveState>(combatant.Opponent));
                var cpu = em.GetComponentData<CpuState>(fighter);
                var command = CpuBrain.Step(ref cpu, em.GetBuffer<CpuCooldown>(fighter).AsNativeArray(), seen,
                    ref em.GetComponentData<CpuProfile>(fighter).Value.Value, ref match.Rng);
                em.SetComponentData(fighter, cpu);
                em.SetComponentData(fighter, command);
            }
            SystemAPI.SetSingleton(match);
        }
    }
}
