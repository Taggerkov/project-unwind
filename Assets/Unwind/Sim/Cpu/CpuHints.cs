namespace Unwind.Sim
{
    /// <summary>A character's CPU tunables: spacing, how often it attacks and guards, and how fast it reacts.</summary>
    public struct CpuPersonality
    {
        /// <summary>Distance to the opponent, in world units, the CPU walks toward.</summary>
        public float PreferredDistance;
        public bool Adaptive;
        /// <summary>Dead zone around the preferred distance inside which the CPU stands still.</summary>
        public float DistanceTolerance;
        /// <summary>Chance in percent, rolled each tick an attack is possible, to start it.</summary>
        public int Aggression;
        /// <summary>Chance in percent, rolled once per threat, to defend against it.</summary>
        public int GuardSensitivity;
        /// <summary>Ticks between the start of a threatening move and the CPU acting on it.</summary>
        public int ReactionDelayTicks;
        /// <summary>Ticks after any attack before the next one may start.</summary>
        public int GlobalAttackCooldownTicks;
    }

    public enum CpuUse : byte { Strike, Jump, Run, BackStep, AirIn, AirOut, Swap, Parry, FollowUp, Reaction }

    /// <summary>One move the CPU may start: how to input it, at which distance, how much it wants it and how often.</summary>
    public struct CpuMoveHint
    {
        /// <summary>The move this hint inputs, an id of the CPU's own move set.</summary>
        public short MoveId;
        public CpuUse Use;
        public int Startup;
        /// <summary>Buttons pressed on the last tick of the motion; None for a motion alone.</summary>
        public Buttons Buttons;
        /// <summary>Motion played before the buttons; None for an instant press.</summary>
        public Motion Motion;
        /// <summary>Smallest horizontal distance to the opponent at which the move is picked.</summary>
        public float RangeMin;
        /// <summary>Largest horizontal distance to the opponent at which the move is picked.</summary>
        public float RangeMax;
        /// <summary>Among hints in range, the highest priority wins; ties go to the earlier hint.</summary>
        public int Priority;
        /// <summary>Ticks after this move is started before it may be picked again.</summary>
        public int CooldownTicks;
    }

    /// <summary>What the CPU does about an opponent move.</summary>
    public enum CpuDefenceResponse : byte
    {
        /// <summary>Not a threat.</summary>
        Ignore,
        /// <summary>Hold away from the opponent.</summary>
        Guard,
        /// <summary>Start the counter move, guarding instead while it cools down or has no hint.</summary>
        CounterMove,
    }

    /// <summary>The CPU's answer to one opponent move.</summary>
    public struct CpuDefenceHint
    {
        /// <summary>Opponent move id given by a hint that answers every move the sheet does not name.</summary>
        public const short AnyMove = -1;

        /// <summary>The opponent move answered, an id of the opponent's move set, or <see cref="AnyMove"/>.</summary>
        public short OpponentMoveId;
        /// <summary>What the CPU does.</summary>
        public CpuDefenceResponse Response;
        /// <summary>For <see cref="CpuDefenceResponse.CounterMove"/>: the move started, found through the move hints.</summary>
        public short CounterMoveId;
        /// <summary>Among hints for the same move, the highest priority wins.</summary>
        public int Priority;
    }
}
