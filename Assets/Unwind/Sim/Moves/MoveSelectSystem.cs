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
                var stamina = em.GetComponentData<Endurance>(fighter);
                stamina.Recover(a.State.Phase);
                var gate = EntryGate.Of(a.State, env.Stats);
                gate.Guarded = stamina.Guarded;
                gate.Stamina = stamina.Reserve / 60;
                var choice = CancelRules.Choose(ref set, a.State, gate, env.Input);
                if (a.State.MoveId < 0 && set.RoleOf(a.State.LastMoveId) == DuelRole.Down)
                {
                    var wake = Directions.IsBack(env.Input.Current.Direction) ? DuelRole.Retreat : DuelRole.Rise;
                    var strike = set.FindRole(DuelRole.RisingStrike);
                    if ((env.Input.Current.Held & Buttons.Unique) != 0 && gate.Stamina >= set.Moves[strike].Cost)
                        wake = DuelRole.RisingStrike;
                    choice = MoveChoice.Forced(set.FindRole(wake));
                }
                var accepted = choice.Found && stamina.TryStart(set.Moves[choice.MoveId].Cost, set.Moves[choice.MoveId].Swap);
                em.SetComponentData(fighter, stamina);
                if (!accepted) continue;
                MoveLifecycle.Start(ref a, ref set, choice, env);
                MoveFighters.StoreActor(em, fighter, a);
                MoveFighters.Started(em, fighter, choice.MoveId, events);
            }
        }
    }
}
