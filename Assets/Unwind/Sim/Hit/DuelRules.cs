using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Shared by contact placement and resolution so a failed guard never enlarges a target.</summary>
    public static class DuelRules
    {
        public static DuelRole Role(EntityManager em, Entity fighter)
        {
            if (!em.HasComponent<MoveSet>(fighter)) return DuelRole.Standard;
            return MoveFighters.Set(em, fighter).RoleOf(em.GetComponentData<MoveState>(fighter).MoveId);
        }

        public static bool Blocks(in MoveState move, Direction held, bool guarded, DuelRole attack)
        {
            if (!move.CanBlock || (!guarded && !Directions.IsBack(held))) return false;
            bool low = move.Posture != Posture.Airborne && Directions.IsDown(held);
            return attack switch
            {
                DuelRole.Grab or DuelRole.Toss => false,
                DuelRole.Low or DuelRole.Trip => low,
                DuelRole.Overhead => !low,
                _ => true
            };
        }

        public static bool Protected(DuelRole role, int frame) => role switch
        {
            DuelRole.Down => true,
            DuelRole.Rise => frame < 14,
            DuelRole.Retreat => frame < 12,
            DuelRole.RisingStrike => frame < 6,
            _ => false
        };

        public static void Force(EntityManager em, Entity fighter, DuelRole role, DynamicBuffer<SimEvent> events)
        {
            ref var set = ref MoveFighters.Set(em, fighter);
            var id = set.FindRole(role);
            var actor = MoveFighters.LoadActor(em, fighter);
            MoveLifecycle.Start(ref actor, ref set, id, MoveFighters.LoadEnv(em, fighter, actor.Body.Facing));
            MoveFighters.StoreActor(em, fighter, actor);
            MoveFighters.Started(em, fighter, id, events);
        }

        public static void Separate(EntityManager em, Entity first, Entity second, DynamicBuffer<SimEvent> events)
        {
            Force(em, first, DuelRole.Break, events);
            Force(em, second, DuelRole.Break, events);
        }
    }
}
