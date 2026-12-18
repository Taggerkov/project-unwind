using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>
    /// Moves both bodies one tick: ground contact, gravity, friction and velocity, then the walls and the
    /// pushing of one body by the other. Updates posture on landing and take-off and reports landings.
    /// Stands still in the tick a knockout ended the round.
    /// </summary>
    [BurstCompile]
    public partial struct KinematicsSystem : ISystem
    {
        /// <summary>Runs only with a match.</summary>
        public void OnCreate(ref SystemState state) => state.RequireForUpdate<MatchState>();

        /// <summary>Steps both bodies.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic)]
        public void OnUpdate(ref SystemState state)
        {
            var fighters = new FighterPair();
            foreach (var (combatant, entity) in SystemAPI.Query<RefRO<Combatant>>().WithEntityAccess())
                fighters.Set(combatant.ValueRO, entity);

            var match = SystemAPI.GetSingleton<MatchState>();
            if (MatchRules.RoundOver(match, SystemAPI.GetComponent<Health>(fighters.P1), SystemAPI.GetComponent<Health>(fighters.P2))) return;

            var stage = SystemAPI.GetSingleton<MatchConfig>().Stage;
            var stats0 = SystemAPI.GetComponent<CharacterStats>(fighters.P1);
            var stats1 = SystemAPI.GetComponent<CharacterStats>(fighters.P2);
            var body0 = SystemAPI.GetComponent<Body>(fighters.P1);
            var body1 = SystemAPI.GetComponent<Body>(fighters.P2);

            var start = new float2(body0.Position.x, body1.Position.x);
            var walls = BodySpacing.Walls(stage, (start.x + start.y) * 0.5f);
            var limits0 = BodySpacing.Limits(walls, stats0.BodyHalfWidth);
            var limits1 = BodySpacing.Limits(walls, stats1.BodyHalfWidth);
            var low = new float2(limits0.x, limits1.x);
            var high = new float2(limits0.y, limits1.y);

            body0 = Kinematics.Step(body0, stats0, stage.GroundY, MatchConfig.TickSeconds);
            body1 = Kinematics.Step(body1, stats1, stage.GroundY, MatchConfig.TickSeconds);
            var end = math.clamp(new float2(body0.Position.x, body1.Position.x), low, high);
            var contact = BodySpacing.ContactDistance(body0.Position.y, stats0, body1.Position.y, stats1);
            var x = BodySpacing.Separate(start, end, contact, low, high);
            body0.Position.x = x.x;
            body1.Position.x = x.y;

            var events = SystemAPI.GetSingletonBuffer<SimEvent>();
            Finish(ref state, fighters.P1, body0, 0, events);
            Finish(ref state, fighters.P2, body1, 1, events);
        }

        void Finish(ref SystemState state, Entity fighter, in Body body, byte slot, DynamicBuffer<SimEvent> events)
        {
            SystemAPI.SetComponent(fighter, body);
            var move = SystemAPI.GetComponent<MoveState>(fighter);
            move.Posture = Kinematics.PostureAfter(body, move.Posture);
            SystemAPI.SetComponent(fighter, move);
            if (body.Landed) events.Add(new SimEvent { Kind = SimEventKind.Landed, Slot = slot });
        }
    }
}
