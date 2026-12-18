using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>
    /// After hits resolve: the attacker's move notes the connection (gatling window, sound on hit), a
    /// fighter with a pending hit or block enters its hitstun or blockstun move, and the stun countdown
    /// is updated.
    /// </summary>
    [BurstCompile]
    public partial struct HitReactSystem : ISystem
    {
        EntityQuery _fighters;

        /// <summary>Builds the fighter query.</summary>
        public void OnCreate(ref SystemState state) => _fighters = MoveFighters.Query(ref state);

        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var em = state.EntityManager;
            var events = SystemAPI.GetSingletonBuffer<SimEvent>();
            using var fighters = MoveFighters.BySlot(_fighters, em);
            foreach (var fighter in fighters)
            {
                var a = MoveFighters.LoadActor(em, fighter);
                var env = MoveFighters.LoadEnv(em, fighter, a.Body.Facing);
                if (env.Stun.PendingHit)
                    env.Stun.Ticks = em.GetComponentData<Endurance>(fighter).HitFrames(env.Stun.Ticks);
                var stun = env.Stun;
                var sound = MoveReactions.OnHitConnected(ref a, em.GetComponentData<HitSignals>(fighter));
                if (sound >= 0)
                    events.Add(new SimEvent { Kind = SimEventKind.Sound, Slot = em.GetComponentData<Combatant>(fighter).Slot, A = sound });
                var started = MoveReactions.OnStunPending(ref a, ref stun, ref MoveFighters.Set(em, fighter), env);
                stun.TicksLeft = MoveReactions.StunTicksLeft(a.State, stun);
                MoveFighters.StoreActor(em, fighter, a);
                em.SetComponentData(fighter, stun);
                if (started >= 0) MoveFighters.Started(em, fighter, started, events);
            }
        }
    }
}
