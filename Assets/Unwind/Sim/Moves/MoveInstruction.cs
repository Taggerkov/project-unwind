namespace Unwind.Sim
{
    /// <summary>What a <see cref="MoveInstruction"/> does. The comment names the fields it reads.</summary>
    public enum MoveOp : byte
    {
        /// <summary>Shows a pose and waits. Kind: <see cref="PoseSource"/>. Pose: global id (level one for by-level poses). A: ticks.</summary>
        Pose,
        /// <summary>Continues at Index.</summary>
        Goto,
        /// <summary>Continues at Index when the condition holds. Kind: <see cref="MoveCondition"/>. A: its operand.</summary>
        BranchIf,
        /// <summary>Sets the combat phase (startup, active, recovery). Kind: <see cref="CombatPhase"/>.</summary>
        SetPhase,
        /// <summary>Offers the move's hit number Index under a new hit id.</summary>
        SetHit,
        /// <summary>Withdraws the offered hit.</summary>
        ClearHit,
        /// <summary>Adds (A forward, B up) to the free velocity.</summary>
        AddVelocity,
        /// <summary>Adds the jump velocity of the current <see cref="JumpKind"/>.</summary>
        AddJumpVelocity,
        /// <summary>From the next tick on, drives the forward free velocity toward speed A at acceleration B per second.</summary>
        DriveVelocity,
        /// <summary>From the next tick on, multiplies the horizontal free velocity by A each tick.</summary>
        ScaleVelocity,
        /// <summary>Zeroes the free velocity.</summary>
        HaltMomentum,
        /// <summary>Sets the friction scale to A and turns friction back on.</summary>
        FrictionScale,
        DisableFriction,
        DisableGravity,
        /// <summary>Turns gravity back on, keeping its scale.</summary>
        RestoreGravity,
        /// <summary>Ignores ground contact for A ticks.</summary>
        ForceUnground,
        /// <summary>Sets the posture. Kind: <see cref="Posture"/>.</summary>
        SetPosture,
        CloseKaraWindow,
        EnableIasa,
        UseAirAction,
        ResetAirActions,
        /// <summary>Sets the jump kind from the stick at entry: 7 backward, 9 forward, else neutral.</summary>
        JumpKindFromEntry,
        /// <summary>From now on, a hit dealt by this move plays sound Index.</summary>
        SoundOnHit,
        /// <summary>From the next tick on, the move ends when its entry button or direction is let go.</summary>
        EndOnRelease,
        /// <summary>From now on, landing starts move Index.</summary>
        LandInto,
    }

    /// <summary>Where the pose of a <see cref="MoveOp.Pose"/> comes from.</summary>
    public enum PoseSource : byte
    {
        /// <summary>The instruction's pose id.</summary>
        Fixed,
        /// <summary>The instruction's pose id moved by one collection per hit level of the pending stun.</summary>
        ByHitLevel,
        /// <summary>The pose override of the pending stun.</summary>
        StunOverride,
    }

    /// <summary>What a <see cref="MoveOp.BranchIf"/> tests.</summary>
    public enum MoveCondition : byte
    {
        /// <summary>The fighter touched down while this move ran.</summary>
        Landed,
        /// <summary>The pending stun carries a pose override.</summary>
        StunPoseOverride,
        /// <summary>The pending stun lasts at most A ticks.</summary>
        StunTicksAtMost,
    }

    /// <summary>One fixed-size step of a move program.</summary>
    public struct MoveInstruction
    {
        /// <summary>What the instruction does.</summary>
        public MoveOp Op;
        /// <summary>A small enum operand; its type depends on <see cref="Op"/>.</summary>
        public byte Kind;
        /// <summary>Jump target, hit number, sound index or move id, depending on <see cref="Op"/>.</summary>
        public short Index;
        /// <summary>Global pose id for <see cref="MoveOp.Pose"/>.</summary>
        public uint Pose;
        /// <summary>First number operand.</summary>
        public MoveOperand A;
        /// <summary>Second number operand.</summary>
        public MoveOperand B;
    }
}
