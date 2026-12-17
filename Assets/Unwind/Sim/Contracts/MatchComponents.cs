using Unity.Entities;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>The playfield, in world units. Y is up, the ground is a line.</summary>
    public struct StageBounds
    {
        public float MinX;
        public float MaxX;
        public float GroundY;
        /// <summary>Largest allowed distance between the two fighters (the camera walls of the old game).</summary>
        public float MaxSeparation;
        public float2 SpawnP1;
        public float2 SpawnP2;
    }

    /// <summary>Rules of a match. Singleton, set once before the match starts.</summary>
    public struct MatchConfig : IComponentData
    {
        /// <summary>Rounds needed to win the match.</summary>
        public int FirstTo;
        /// <summary>Length of a round in ticks.</summary>
        public int RoundTicks;
        public uint Seed;
        public StageBounds Stage;

        public const int TicksPerSecond = 60;
        public const float TickSeconds = 1f / TicksPerSecond;
    }

    /// <summary>Everything about the match that is not a fighter. Singleton.</summary>
    public struct MatchState : IComponentData
    {
        public MatchPhase Phase;
        /// <summary>Steps taken since the world was created.</summary>
        public uint Tick;
        /// <summary>Current round, from 1. 0 before the first round.</summary>
        public int Round;
        public int TimerTicks;
        /// <summary>Freeze ticks left. While above zero, fighters, physics and the timer stand still.</summary>
        public int HitstopTicks;
        /// <summary>True when this step began inside a hitstop: the begin group counted one tick down and nothing else moves.</summary>
        public bool Frozen;
        public int RoundsP1;
        public int RoundsP2;
        /// <summary>Slot that won the last finished round, or -1.</summary>
        public sbyte LastRoundWinner;
        public RoundEndReason LastRoundReason;
        /// <summary>Slot that won the match, or -1 while undecided.</summary>
        public sbyte MatchWinner;
        /// <summary>The only source of randomness in the simulation.</summary>
        public Random Rng;

        public readonly int Rounds(int slot) => slot == 0 ? RoundsP1 : RoundsP2;
        public readonly float TimerSeconds => TimerTicks * MatchConfig.TickSeconds;
    }
}
