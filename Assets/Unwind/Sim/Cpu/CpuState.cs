using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>What the CPU is busy with, which gates whether it may start an attack.</summary>
    public enum CpuPhase : byte
    {
        /// <summary>Walking to the preferred distance; also where a defence or a cooldown ends.</summary>
        Reposition,
        /// <summary>Playing the motion of an attack.</summary>
        ExecuteMotion,
        /// <summary>Waiting for the global attack cooldown after an instant press.</summary>
        CoolDown,
    }

    /// <summary>A CPU fighter's decision state. Reset at the start of every round.</summary>
    public struct CpuState : IComponentData
    {
        /// <summary>Round the state belongs to; a different round resets it.</summary>
        public int Round;
        /// <summary>Current phase.</summary>
        public CpuPhase Phase;
        /// <summary>Ticks before any attack may start.</summary>
        public int GlobalCooldown;
        /// <summary>Ticks before the CPU acts on the current threat.</summary>
        public int ReactionDelay;
        /// <summary>True once the guard roll was made for the current threat.</summary>
        public bool GuardDecided;
        /// <summary>The guard roll's result for the current threat.</summary>
        public bool GuardThisThreat;
        /// <summary>True while the opponent's move is a threat.</summary>
        public bool ThreatActive;
        /// <summary>Defence hint found for the opponent's last started move, or -1.</summary>
        public int Defence;
        /// <summary>True after choosing to guard, until a blockstun ends; the CPU then holds away while stunned.</summary>
        public bool CommittedToBlock;
        /// <summary>True when the fighter was in blockstun on the last tick seen.</summary>
        public bool WasBlockstunned;
        /// <summary>Move hint of the attack being input, or -1.</summary>
        public int Attack;
        /// <summary>The motion being played.</summary>
        public CpuMotionPlayback Motion;
        /// <summary>Opponent's move id on the last tick seen.</summary>
        public int OpponentMoveId;
        /// <summary>Opponent's move frame on the last tick seen.</summary>
        public int OpponentFrame;

        // Evidence decays when the opponent leaves guard or takes the initiative.
        public int GuardHabit, Pressure;
        public bool Saving, TriedCancel, ParryPlanned;
        public int LastMove, LastFrame, MobilityDelay;
        public InputCommand Held;

        /// <summary>The state at the start of <paramref name="round"/>: repositioning, no threat, no attack.</summary>
        public static CpuState Begin(int round) => new()
        {
            Round = round,
            LastMove = -1,
            Defence = -1,
            Attack = -1,
            OpponentMoveId = -1,
        };
    }

    /// <summary>Ticks before one move hint may be picked again; a fighter has one per hint of its <see cref="CpuBlob"/>.</summary>
    [InternalBufferCapacity(8)]
    public struct CpuCooldown : IBufferElementData
    {
        /// <summary>Ticks left.</summary>
        public int Ticks;
    }
}
