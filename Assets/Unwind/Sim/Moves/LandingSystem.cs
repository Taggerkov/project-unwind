using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>After kinematics: a fighter that touched down this tick runs its move's landing behaviour.</summary>
    [BurstCompile]
    public partial struct LandingSystem : ISystem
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
                if (!a.Body.Landed) continue;
                var landMove = a.Runtime.LandMove;
                var started = MoveReactions.OnLanded(ref a, ref MoveFighters.Set(em, fighter), MoveFighters.LoadEnv(em, fighter, a.Body.Facing));
                MoveFighters.StoreActor(em, fighter, a);
                if (started) MoveFighters.Started(em, fighter, landMove, events);
            }
        }
    }
}
