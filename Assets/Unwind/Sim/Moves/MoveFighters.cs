using Unity.Collections;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Reads and writes the move-related components of fighters for the move systems.</summary>
    public static class MoveFighters
    {
        /// <summary>The query every move system iterates: fighters with a move set attached.</summary>
        public static EntityQuery Query(ref SystemState state) =>
            state.GetEntityQuery(ComponentType.ReadOnly<Combatant>(), ComponentType.ReadOnly<MoveSet>(), ComponentType.ReadWrite<MoveRuntime>());

        /// <summary>The fighters of the query, player one first.</summary>
        public static NativeArray<Entity> BySlot(EntityQuery query, EntityManager em)
        {
            var entities = query.ToEntityArray(Allocator.Temp);
            if (entities.Length == 2 && em.GetComponentData<Combatant>(entities[0]).Slot > em.GetComponentData<Combatant>(entities[1]).Slot)
                (entities[0], entities[1]) = (entities[1], entities[0]);
            return entities;
        }

        /// <summary>Reads the components a move writes.</summary>
        public static MoveActor LoadActor(EntityManager em, Entity fighter) => new MoveActor
        {
            State = em.GetComponentData<MoveState>(fighter),
            Runtime = em.GetComponentData<MoveRuntime>(fighter),
            Body = em.GetComponentData<Body>(fighter),
            Hit = em.GetComponentData<ActiveHit>(fighter),
        };

        /// <summary>Writes the components a move writes.</summary>
        public static void StoreActor(EntityManager em, Entity fighter, in MoveActor a)
        {
            em.SetComponentData(fighter, a.State);
            em.SetComponentData(fighter, a.Runtime);
            em.SetComponentData(fighter, a.Body);
            em.SetComponentData(fighter, a.Hit);
        }

        /// <summary>Stats, pending stun and the input history seen with the fighter's current facing.</summary>
        public static MoveEnv LoadEnv(EntityManager em, Entity fighter, sbyte facing) => new MoveEnv
        {
            Stats = MovementStats(em.GetComponentData<CharacterStats>(fighter), em.GetComponentData<Endurance>(fighter).Guarded),
            Stun = em.GetComponentData<Stun>(fighter),
            Input = new InputView(em.GetBuffer<InputSample>(fighter, true).AsNativeArray(), em.GetComponentData<InputCursor>(fighter), facing),
        };

        // Scale the movement commands only. Knockback, gravity and vertical jump stay unchanged.
        static CharacterStats MovementStats(CharacterStats stats, bool guarded)
        {
            if (!guarded) return stats;
            const float pace = .75f;
            // The drive target loses one fixed friction step before displacement.
            var friction = (1 - pace) * stats.GroundFriction * MatchConfig.TickSeconds;
            stats.ForwardWalkSpeed = stats.ForwardWalkSpeed * pace + friction;
            stats.BackWalkSpeed = stats.BackWalkSpeed * pace + friction;
            stats.ForwardDashInitialSpeed = stats.ForwardDashInitialSpeed * pace + friction;
            stats.ForwardDashSpeed = stats.ForwardDashSpeed * pace + friction;
            stats.BackDashSpeed *= pace;
            stats.AirForwardDashSpeed *= pace;
            stats.AirBackDashSpeed *= pace;
            stats.ForwardJumpDistance *= pace;
            stats.BackJumpDistance *= pace;
            return stats;
        }

        /// <summary>The fighter's move set.</summary>
        public static ref MoveSetBlob Set(EntityManager em, Entity fighter) => ref em.GetComponentData<MoveSet>(fighter).Value.Value;

        /// <summary>After a move started: forgets the hits of the previous move and reports the start.</summary>
        public static void Started(EntityManager em, Entity fighter, short moveId, DynamicBuffer<SimEvent> events)
        {
            em.GetBuffer<HitMemory>(fighter).Clear();
            events.Add(new SimEvent { Kind = SimEventKind.MoveStarted, Slot = em.GetComponentData<Combatant>(fighter).Slot, A = moveId });
        }
    }
}
