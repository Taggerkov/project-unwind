using System;
using Unity.Collections;
using Unity.Entities;
using Random = Unity.Mathematics.Random;

namespace Unwind.Sim.Tests.Cpu
{
    /// <summary>One CPU fighter driven by <see cref="CpuBrain.Step"/> without a world, with a fixed seed.</summary>
    sealed class CpuHarness : IDisposable
    {
        public const short Punch = 20, Special = 21, Dash = 22;
        public const short GuardedMove = 30, CounteredMove = 31, IgnoredMove = 32;

        public const int PunchHint = 0, SpecialHint = 1, DashHint = 2;

        readonly BlobAssetReference<CpuBlob> _blob;
        public NativeArray<CpuCooldown> Cooldowns;
        public CpuState State = CpuState.Begin(1);
        public CpuObservation Seen;
        public Random Rng = new(12345);

        /// <summary>
        /// A CPU with the given chances, three ticks of reaction delay, a global cooldown of 20, a preferred
        /// distance of 3 (tolerance 0.5), standing at 0 facing an opponent at 1, already in round 1.
        /// </summary>
        public CpuHarness(int aggression = 100, int guard = 100)
        {
            var personality = new CpuPersonality
            {
                PreferredDistance = 3,
                DistanceTolerance = 0.5f,
                Aggression = aggression,
                GuardSensitivity = guard,
                ReactionDelayTicks = 3,
                GlobalAttackCooldownTicks = 20,
            };
            ReadOnlySpan<CpuMoveHint> moves = stackalloc CpuMoveHint[]
            {
                new() { MoveId = Punch, Buttons = Buttons.Light, Motion = Motion.None, RangeMin = 0, RangeMax = 2, Priority = 50, CooldownTicks = 60 },
                new() { MoveId = Special, Buttons = Buttons.Light, Motion = Motion.QuarterForward, RangeMin = 0, RangeMax = 2, Priority = 80, CooldownTicks = 120 },
                new() { MoveId = Dash, Buttons = Buttons.None, Motion = Motion.DoubleTap4, RangeMin = 0, RangeMax = 0, Priority = 0, CooldownTicks = 0 },
            };
            ReadOnlySpan<CpuDefenceHint> defences = stackalloc CpuDefenceHint[]
            {
                new() { OpponentMoveId = GuardedMove, Response = CpuDefenceResponse.Guard, CounterMoveId = -1, Priority = 100 },
                new() { OpponentMoveId = CounteredMove, Response = CpuDefenceResponse.CounterMove, CounterMoveId = Dash, Priority = 100 },
                new() { OpponentMoveId = IgnoredMove, Response = CpuDefenceResponse.Ignore, CounterMoveId = -1, Priority = 100 },
            };
            _blob = CpuBlobBuilder.Build(personality, moves, defences);
            Cooldowns = new NativeArray<CpuCooldown>(moves.Length, Allocator.Persistent);
            Seen = new CpuObservation
            {
                Fighting = true,
                Round = 1,
                SelfX = 0,
                OpponentX = 1,
                Facing = 1,
                Phase = CombatPhase.Neutral,
                OpponentMoveId = -1,
            };
        }

        public ref CpuBlob Blob => ref _blob.Value;

        /// <summary>One tick of the CPU.</summary>
        public InputCommand Tick() => CpuBrain.Step(ref State, Cooldowns, Seen, ref _blob.Value, ref Rng);

        /// <summary>Ticks of the CPU written as numpad digits (5 neutral) with +L when Light is held, as in "2 2 3 6+L".</summary>
        public string Ticks(int count)
        {
            var text = new string[count];
            for (var i = 0; i < count; i++) text[i] = Format(Tick());
            return string.Join(" ", text);
        }

        /// <summary>Puts the hint on cooldown for a long time, so tests can rule it out.</summary>
        public void Block(int hint) => Cooldowns[hint] = new CpuCooldown { Ticks = 10000 };

        /// <summary>Lets the opponent start <paramref name="move"/> as seen on the next tick.</summary>
        public void OpponentStarts(short move)
        {
            Seen.OpponentMoveId = move;
            Seen.OpponentFrame = 0;
        }

        public static string Format(InputCommand command)
        {
            var digit = command.Direction == Direction.Neutral ? "5" : ((int)command.Direction).ToString();
            return (command.Buttons & Buttons.Light) != 0 ? digit + "+L" : digit;
        }

        public void Dispose()
        {
            Cooldowns.Dispose();
            _blob.Dispose();
        }
    }
}
