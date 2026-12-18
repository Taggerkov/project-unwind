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
        public float Life;
        public Endurance Meter;
        public bool AutoBlock;
        public int MoveId;
        public string AiState;
        public bool Saving;
        public int GuardHabit;
        public int Pressure;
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
        public bool Paused;
        public bool Intermission;
        public string Phase => Intermission ? "intermission" : TelemetryText.Of(Match.Phase);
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
        public static MatchSnapshot Read(SimWorld sim, in MatchInfo info, MoveNameCache movesP1, MoveNameCache movesP2, bool paused)
        {
            var match = sim.State;
            var healthP1 = sim.Get<Health>(sim.Fighter(0));
            var healthP2 = sim.Get<Health>(sim.Fighter(1));
            return new MatchSnapshot
            {
                Match = match,
                Paused = paused && match.Phase != MatchPhase.Over,
                Intermission = MatchRules.RoundOver(match, healthP1, healthP2),
                FirstTo = sim.Config.FirstTo,
                Stage = info.Stage,
                P1 = ReadFighter(sim, 0, match, healthP1, info.NameP1, info.CharacterP1, movesP1),
                P2 = ReadFighter(sim, 1, match, healthP2, info.NameP2, info.CharacterP2, movesP2),
            };
        }

        static FighterSnapshot ReadFighter(SimWorld sim, int slot, in MatchState match, in Health health, string name, string character,
            MoveNameCache moves)
        {
            Entity fighter = sim.Fighter(slot);
            var body = sim.Get<Body>(fighter);
            var move = sim.Get<MoveState>(fighter);
            var controller = sim.Get<Combatant>(fighter).Controller;
            var meter = sim.Get<Endurance>(fighter);
            var cpu = controller == ControllerKind.Cpu && sim.Entities.HasComponent<CpuState>(fighter)
                ? sim.Get<CpuState>(fighter) : default;
            // CPU observes the previous tick, so its round can lag the reset by one step.
            if (cpu.Round != match.Round) cpu = default;
            return new FighterSnapshot
            {
                Name = name,
                Character = character,
                Controller = TelemetryText.Of(controller),
                Life = health.Fraction,
                Meter = meter,
                AutoBlock = meter.Guarded && move.CanBlock,
                MoveId = move.MoveId,
                AiState = controller != ControllerKind.Cpu ? "none" :
                    cpu.Round == 0 ? "waiting" : TelemetryText.Of(cpu.Phase),
                Saving = cpu.Saving,
                GuardHabit = cpu.GuardHabit,
                Pressure = cpu.Pressure,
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
