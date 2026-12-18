namespace Unwind.Sim
{
    /// <summary>Character stats a move program may read.</summary>
    public enum MoveStat : byte
    {
        None,
        ForwardWalkSpeed, ForwardWalkAcceleration, BackWalkSpeed, BackWalkAcceleration,
        ForwardDashSpeed, ForwardDashInitialSpeed, ForwardDashAcceleration,
        BackDashSpeed, BackDashJump,
        AirForwardDashSpeed, AirForwardDashDecay, AirForwardDashTicks, AirForwardDashBurstTicks,
        AirBackDashSpeed, AirBackDashTicks,
        /// <summary>Length of the pending stun, in ticks.</summary>
        StunTicks,
    }

    /// <summary>A number in a move program: Offset, plus Scale times a stat when Source is not None.</summary>
    public struct MoveOperand
    {
        /// <summary>Stat read, or None for a constant.</summary>
        public MoveStat Source;
        /// <summary>Factor applied to the stat.</summary>
        public float Scale;
        /// <summary>Constant part.</summary>
        public float Offset;

        /// <summary>A constant.</summary>
        public static MoveOperand Constant(float value) => new MoveOperand { Offset = value };
        /// <summary>A stat times a scale.</summary>
        public static MoveOperand Stat(MoveStat stat, float scale = 1) => new MoveOperand { Source = stat, Scale = scale };
        /// <summary>The pending stun length plus an offset.</summary>
        public static MoveOperand StunTicks(int offset = 0) => new MoveOperand { Source = MoveStat.StunTicks, Scale = 1, Offset = offset };
        /// <summary>A constant.</summary>
        public static implicit operator MoveOperand(float value) => Constant(value);
        /// <summary>A stat as it is.</summary>
        public static implicit operator MoveOperand(MoveStat stat) => Stat(stat);

        /// <summary>The value for this fighter.</summary>
        public readonly float Resolve(in MoveEnv env) => Source == MoveStat.None ? Offset : Offset + Scale * Read(env, Source);

        /// <summary>The value as a tick count.</summary>
        public readonly int Ticks(in MoveEnv env) => (int)Resolve(env);

        static float Read(in MoveEnv env, MoveStat stat)
        {
            ref readonly var s = ref env.Stats;
            return stat switch
            {
                MoveStat.ForwardWalkSpeed => s.ForwardWalkSpeed,
                MoveStat.ForwardWalkAcceleration => s.ForwardWalkAcceleration,
                MoveStat.BackWalkSpeed => s.BackWalkSpeed,
                MoveStat.BackWalkAcceleration => s.BackWalkAcceleration,
                MoveStat.ForwardDashSpeed => s.ForwardDashSpeed,
                MoveStat.ForwardDashInitialSpeed => s.ForwardDashInitialSpeed,
                MoveStat.ForwardDashAcceleration => s.ForwardDashAcceleration,
                MoveStat.BackDashSpeed => s.BackDashSpeed,
                MoveStat.BackDashJump => s.BackDashJump,
                MoveStat.AirForwardDashSpeed => s.AirForwardDashSpeed,
                MoveStat.AirForwardDashDecay => s.AirForwardDashDecay,
                MoveStat.AirForwardDashTicks => s.AirForwardDashTicks,
                MoveStat.AirForwardDashBurstTicks => s.AirForwardDashBurstTicks,
                MoveStat.AirBackDashSpeed => s.AirBackDashSpeed,
                MoveStat.AirBackDashTicks => s.AirBackDashTicks,
                MoveStat.StunTicks => env.Stun.Ticks,
                _ => 0,
            };
        }
    }
}
