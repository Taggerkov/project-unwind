using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Ends the round in the tick a fighter's health is depleted.</summary>
    [BurstCompile]
    public partial struct KnockoutSystem : ISystem
    {
        /// <summary>Runs only with a match.</summary>
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        /// <summary>Awards the round on a knockout.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var fighters = new FighterPair();
            foreach (var (combatant, entity) in SystemAPI.Query<RefRO<Combatant>>().WithEntityAccess())
                fighters.Set(combatant.ValueRO, entity);

            var winner = MatchRules.KnockoutWinner(SystemAPI.GetComponent<Health>(fighters.P1), SystemAPI.GetComponent<Health>(fighters.P2));
            if (winner < 0) return;

            var match = MatchRules.EndRound(SystemAPI.GetSingleton<MatchState>(), winner, RoundEndReason.Knockout, SystemAPI.GetSingleton<MatchConfig>().FirstTo);
            MatchEvents.AppendRoundEnd(SystemAPI.GetSingletonBuffer<SimEvent>(), match);
            SystemAPI.SetSingleton(match);
        }
    }
}
