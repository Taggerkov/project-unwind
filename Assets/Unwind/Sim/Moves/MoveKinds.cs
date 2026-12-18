namespace Unwind.Sim
{
    /// <summary>Broad kind of a move. Drives the cancel ladder: Movement, then Normal, then Special, then Overdrive.</summary>
    public enum MoveCategory : byte { Neutral, Movement, Normal, Special, Overdrive }

    /// <summary>Whether a move is transparent to every other move or locks the fighter in until a cancel rule frees it.</summary>
    public enum MoveCommit : byte
    {
        /// <summary>Idle and locomotion: any combat move, or a different common move, preempts it.</summary>
        Neutral,
        /// <summary>Attacks and committed movement: only kara, IASA, gatling and whiff cancels leave it early.</summary>
        Active,
    }

    /// <summary>Which stun states allow entering a move.</summary>
    public enum StunGate : byte
    {
        /// <summary>Only outside hitstun and blockstun.</summary>
        NotStunned,
        /// <summary>Whatever the stun state.</summary>
        Any,
        /// <summary>Only in hitstun or blockstun.</summary>
        StunnedOnly,
        HitstunOnly,
        BlockstunOnly,
    }

    /// <summary>
    /// The common moves every character defines, with fixed ids at the start of its move set.
    /// Character moves follow from <see cref="Count"/>.
    /// </summary>
    public enum CommonMove : short
    {
        Stand, ForwardWalk, BackWalk, StandToCrouch, Crouch, CrouchToStand,
        JumpPre, Jump, JumpLand, Hitstun, Blockstun,
        /// <summary>Number of common moves; the id of the first character move.</summary>
        Count,
    }
}
