namespace Unwind.Sim
{
    /// <summary>The components a move writes, gathered so pure functions can take and return them as one value.</summary>
    public struct MoveActor
    {
        /// <summary>Shared move state.</summary>
        public MoveState State;
        /// <summary>Interpreter bookkeeping.</summary>
        public MoveRuntime Runtime;
        /// <summary>Position, velocities and physics overrides.</summary>
        public Body Body;
        /// <summary>The hit the move offers.</summary>
        public ActiveHit Hit;
    }

    /// <summary>What a move reads and never writes: stats, the pending stun and the input history.</summary>
    public struct MoveEnv
    {
        /// <summary>The character's tunables.</summary>
        public CharacterStats Stats;
        /// <summary>The pending or current stun.</summary>
        public Stun Stun;
        /// <summary>Input history in character space.</summary>
        public InputView Input;
    }
}
