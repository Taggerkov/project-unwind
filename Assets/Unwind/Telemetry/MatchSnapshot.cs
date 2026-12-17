using Unity.Entities;
using Unity.Mathematics;
using Unwind.Sim;

namespace Unwind.Telemetry
{
    /// <summary>The public state of one fighter at one moment, as the surface proclaims it.</summary>
    struct FighterSnapshot
    {
        public string Name;
        public string Character;
        public string Controller;
        /// <summary>Health left, never below zero.</summary>
        public float Health;
        public float MaxHealth;
        public int Rounds;
        public CombatPhase Phase;
        public Posture Posture;
        public float2 Position;
        public sbyte Facing;
        public string Move;
        public int MoveFrame;
        /// <summary>Ticks of hitstun or blockstun left.</summary>
        public int StunTicks;
        public int AirActionsLeft;
    }

    /// <summary>The public state of a match at one moment: what every state channel reads from.</summary>
    struct MatchSnapshot
    {
        public MatchState Match;
        public int FirstTo;
        public string Stage;
        public FighterSnapshot P1;
        public FighterSnapshot P2;

        /// <summary>The fighter in <paramref name="slot"/>.</summary>
        public readonly FighterSnapshot Fighter(int slot) => slot == 0 ? P1 : P2;
    }

    /// <summary>Reads a <see cref="MatchSnapshot"/> out of the simulation without allocating.</summary>
    static class SnapshotReader
    {
        /// <summary>The state of <paramref name="sim"/> now, with the names of <paramref name="info"/>.</summary>
        public static MatchSnapshot Read(SimWorld sim, in MatchInfo info, MoveNameCache movesP1, MoveNameCache movesP2)
        {
            var match = sim.State;
            return new MatchSnapshot
            {
                Match = match,
                FirstTo = sim.Config.FirstTo,
                Stage = info.Stage,
                P1 = ReadFighter(sim, 0, match, info.NameP1, info.CharacterP1, movesP1),
                P2 = ReadFighter(sim, 1, match, info.NameP2, info.CharacterP2, movesP2),
            };
        }

        static FighterSnapshot ReadFighter(SimWorld sim, int slot, in MatchState match, string name, string character,
            MoveNameCache moves)
        {
            Entity fighter = sim.Fighter(slot);
            var health = sim.Get<Health>(fighter);
            var body = sim.Get<Body>(fighter);
            var move = sim.Get<MoveState>(fighter);
            return new FighterSnapshot
            {
                Name = name,
                Character = character,
                Controller = TelemetryText.Of(sim.Get<Combatant>(fighter).Controller),
                Health = math.max(0, health.Current),
                MaxHealth = health.Max,
                Rounds = match.Rounds(slot),
                Phase = move.Phase,
                Posture = move.Posture,
                Position = body.Position,
                Facing = body.Facing,
                Move = moves.Of(move.MoveId),
                MoveFrame = move.Frame,
                StunTicks = sim.Get<Stun>(fighter).TicksLeft,
                AirActionsLeft = math.max(0, sim.Get<CharacterStats>(fighter).MaxAirActions - move.AirActionsUsed),
            };
        }
    }
}
