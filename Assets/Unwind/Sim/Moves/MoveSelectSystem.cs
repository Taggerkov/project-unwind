using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Starts the move input asks for: move entry when no move runs, the cancel rules while one does.</summary>
    [BurstCompile]
    public partial struct MoveSelectSystem : ISystem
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
                ref var set = ref MoveFighters.Set(em, fighter);
                var choice = CancelRules.Choose(ref set, a.State, EntryGate.Of(a.State, env.Stats), env.Input);
                if (!choice.Found) continue;
                MoveLifecycle.Start(ref a, ref set, choice, env);
                MoveFighters.StoreActor(em, fighter, a);
                MoveFighters.Started(em, fighter, choice.MoveId, events);
            }
        }
    }
}
