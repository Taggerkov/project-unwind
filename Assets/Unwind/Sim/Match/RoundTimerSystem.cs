using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Counts the round timer down and ends the round on time: the higher health fraction wins, ties to player one.</summary>
    [BurstCompile]
    public partial struct RoundTimerSystem : ISystem
    {
        /// <summary>Runs only with a match.</summary>
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        /// <summary>Counts one tick down; awards the round when time runs out.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var fighters = new FighterPair();
            foreach (var (combatant, entity) in SystemAPI.Query<RefRO<Combatant>>().WithEntityAccess())
                fighters.Set(combatant.ValueRO, entity);

            var p1 = SystemAPI.GetComponent<Health>(fighters.P1);
            var p2 = SystemAPI.GetComponent<Health>(fighters.P2);
            var match = SystemAPI.GetSingleton<MatchState>();
            if (MatchRules.RoundOver(match, p1, p2)) return;

            match = MatchRules.CountTimer(match);
            if (MatchRules.TimedOut(match))
            {
                match = MatchRules.EndRound(match, MatchRules.TimeoutWinner(p1, p2), RoundEndReason.Timeout, SystemAPI.GetSingleton<MatchConfig>().FirstTo);
                MatchEvents.AppendRoundEnd(SystemAPI.GetSingletonBuffer<SimEvent>(), match);
            }
            SystemAPI.SetSingleton(match);
        }
    }
}
