using Unity.Collections;
using Unity.Entities;
using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        /// <summary>
        /// Builds the CPU data: keeps three units away and rarely pokes with 5AtkP; guards 5AtkP, back dashes
        /// away from the rekka and jumps over the air dash. The caller owns the blob and disposes of it.
        /// </summary>
        public static BlobAssetReference<CpuBlob> BuildCpu(Allocator allocator = Allocator.Persistent) =>
            CpuBlobBuilder.Build(CpuPersonality, CpuMoves, CpuDefences, allocator);

        static readonly CpuPersonality CpuPersonality = new()
        {
            PreferredDistance = 3,
            DistanceTolerance = 0.5f,
            Aggression = 2,
            GuardSensitivity = 55,
            ReactionDelayTicks = 3,
            GlobalAttackCooldownTicks = 20,
        };

        static readonly CpuMoveHint[] CpuMoves =
        {
            new() { MoveId = LightPunch, Buttons = Buttons.Light, Motion = Motion.None, RangeMin = 0, RangeMax = 6, Priority = 100, CooldownTicks = 60 },
            new() { MoveId = BackDash, Buttons = Buttons.None, Motion = Motion.DoubleTap4, RangeMin = 0, RangeMax = 0, Priority = 0, CooldownTicks = 0 },
            new() { MoveId = (short)CommonMove.JumpPre, Buttons = Buttons.None, Motion = Motion.Held8, RangeMin = 0, RangeMax = 0, Priority = 0, CooldownTicks = 0 },
        };

        static readonly CpuDefenceHint[] CpuDefences =
        {
            new() { OpponentMoveId = LightPunch, Response = CpuDefenceResponse.Guard, CounterMoveId = -1, Priority = 100 },
            new() { OpponentMoveId = Rekka1, Response = CpuDefenceResponse.CounterMove, CounterMoveId = BackDash, Priority = 100 },
            new() { OpponentMoveId = AirForwardDash, Response = CpuDefenceResponse.CounterMove, CounterMoveId = (short)CommonMove.JumpPre, Priority = 100 },
        };
    }
}
