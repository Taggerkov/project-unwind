using Unity.Burst;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>
    /// Opens every step: counts the tick, clears the signals of the last step, begins the match and its
    /// rounds, and counts hitstop down.
    /// </summary>
    [BurstCompile]
    public partial struct MatchBeginSystem : ISystem
    {
        /// <summary>Runs only with a match.</summary>
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        /// <summary>Opens the step.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var match = SystemAPI.GetSingleton<MatchState>();
            var events = SystemAPI.GetSingletonBuffer<SimEvent>();
            match.Tick++;
            events.Clear();

            var fighters = new FighterPair();
            foreach (var (combatant, signals, body, entity) in
                     SystemAPI.Query<RefRO<Combatant>, RefRW<HitSignals>, RefRW<Body>>().WithEntityAccess())
            {
                fighters.Set(combatant.ValueRO, entity);
                signals.ValueRW = default;
                body.ValueRW.Landed = false;
                body.ValueRW.LeftGround = false;
            }

            if (match.Phase == MatchPhase.Starting)
            {
                match = MatchRules.BeginMatch(match);
                events.Add(MatchEvents.MatchStarted());
                match = BeginRound(ref state, match, fighters, events);
            }
            else if (MatchRules.RoundOver(match, SystemAPI.GetComponent<Health>(fighters.P1), SystemAPI.GetComponent<Health>(fighters.P2)))
            {
                match = BeginRound(ref state, match, fighters, events);
            }

            SystemAPI.SetSingleton(MatchRules.CountHitstop(match));
        }

        MatchState BeginRound(ref SystemState state, MatchState match, FighterPair fighters, DynamicBuffer<SimEvent> events)
        {
            var config = SystemAPI.GetSingleton<MatchConfig>();
            var stage = config.Stage;
            ResetFighter(ref state, fighters.P1, stage.SpawnP1.x, stage.SpawnP2.x, stage.GroundY);
            ResetFighter(ref state, fighters.P2, stage.SpawnP2.x, stage.SpawnP1.x, stage.GroundY);
            match = MatchRules.BeginRound(match, config.RoundTicks);
            events.Add(MatchEvents.RoundStarted(match.Round));
            return match;
        }

        void ResetFighter(ref SystemState state, Entity fighter, float spawnX, float opponentSpawnX, float groundY)
        {
            SystemAPI.SetComponent(fighter, RoundReset.Health(SystemAPI.GetComponent<CharacterStats>(fighter)));
            SystemAPI.SetComponent(fighter, RoundReset.Body(spawnX, opponentSpawnX, groundY));
            SystemAPI.SetComponent(fighter, RoundReset.Move());
            SystemAPI.SetComponent(fighter, RoundReset.Cursor(SystemAPI.GetComponent<InputCursor>(fighter)));
            SystemAPI.SetComponent(fighter, default(ActiveHit));
            SystemAPI.SetComponent(fighter, default(Stun));
            SystemAPI.SetComponent(fighter, Endurance.Fresh);
            SystemAPI.GetBuffer<HitMemory>(fighter).Clear();
        }
    }
}
