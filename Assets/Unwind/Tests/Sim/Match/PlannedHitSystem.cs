using Unity.Entities;

namespace Unwind.Sim.Tests.Match
{
    /// <summary>A hit a test plans for the next combat step, standing in for the hit module.</summary>
    public struct PlannedHit : IComponentData
    {
        /// <summary>Whether the hit lands in the next combat step.</summary>
        public bool Due;
        /// <summary>Health it removes.</summary>
        public float Damage;
        /// <summary>Hitstop it starts.</summary>
        public int Hitstop;
    }

    /// <summary>Lands the planned hits inside the combat step, before the knockout check.</summary>
    [DisableAutoCreation]
    public partial struct PlannedHitSystem : ISystem
    {
        /// <summary>Applies and clears every due hit.</summary>
        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingletonRW<MatchState>();
            foreach (var (plan, health) in SystemAPI.Query<RefRW<PlannedHit>, RefRW<Health>>())
            {
                if (!plan.ValueRO.Due) continue;
                health.ValueRW.Current -= plan.ValueRO.Damage;
                match.ValueRW.HitstopTicks = MatchRules.ExtendHitstop(match.ValueRO.HitstopTicks, plan.ValueRO.Hitstop);
                plan.ValueRW = default;
            }
        }
    }
}
