using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Advances each fighter's running move by one tick; a fighter without a move (a new round) gets fresh bookkeeping.</summary>
    [BurstCompile]
    public partial struct MoveAdvanceSystem : ISystem
    {
        EntityQuery _fighters;

        /// <summary>Builds the fighter query.</summary>
        public void OnCreate(ref SystemState state) => _fighters = MoveFighters.Query(ref state);

        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var em = state.EntityManager;
            using var fighters = MoveFighters.BySlot(_fighters, em);
            foreach (var fighter in fighters)
            {
                var a = MoveFighters.LoadActor(em, fighter);
                if (a.State.MoveId < 0)
                    a.Runtime = MoveRuntime.Begin(Direction.Neutral, Direction.Neutral, Buttons.None);
                else if (MoveProgram.Tick(ref a, ref MoveFighters.Set(em, fighter).Moves[a.State.MoveId], MoveFighters.LoadEnv(em, fighter, a.Body.Facing)))
                    MoveLifecycle.End(ref a);
                MoveFighters.StoreActor(em, fighter, a);
            }
        }
    }
}
