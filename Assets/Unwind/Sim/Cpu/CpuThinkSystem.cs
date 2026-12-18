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
                var body = em.GetComponentData<Body>(fighter);
                var other = em.GetComponentData<Body>(combatant.Opponent);
                var move = em.GetComponentData<MoveState>(fighter);
                var rival = em.GetComponentData<MoveState>(combatant.Opponent);
                var seen = CpuObservation.Of(match, body, move, other, rival);
                var cpu = em.GetComponentData<CpuState>(fighter);
                ref var profile = ref em.GetComponentData<CpuProfile>(fighter).Value.Value;
                var timers = em.GetBuffer<CpuCooldown>(fighter).AsNativeArray();
                var command = profile.Personality.Adaptive && em.HasComponent<MoveSet>(fighter)
                    ? CpuDuel.Step(ref cpu, timers, seen, ref profile, ref match.Rng,
                        ref MoveFighters.Set(em, fighter), move, rival, body, other,
                        em.GetComponentData<Endurance>(fighter), em.GetComponentData<Endurance>(combatant.Opponent),
                        em.GetComponentData<HitSignals>(fighter), match.HitstopTicks > 0)
                    : CpuBrain.Step(ref cpu, timers, seen, ref profile, ref match.Rng);
                em.SetComponentData(fighter, cpu);
                em.SetComponentData(fighter, command);
            }
            SystemAPI.SetSingleton(match);
        }
    }
}
