using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>What the CPU sees of the match, itself and its opponent at the start of a step.</summary>
    public struct CpuObservation
    {
        /// <summary>True while a round is fought; the CPU holds neutral otherwise.</summary>
        public bool Fighting;
        /// <summary>Current round.</summary>
        public int Round;
        /// <summary>The CPU fighter's X.</summary>
        public float SelfX;
        /// <summary>The opponent's X.</summary>
        public float OpponentX;
        /// <summary>The CPU fighter's facing.</summary>
        public sbyte Facing;
        /// <summary>The CPU fighter's phase.</summary>
        public CombatPhase Phase;
        /// <summary>The opponent's running move, or -1.</summary>
        public int OpponentMoveId;
        /// <summary>Ticks the opponent's move has run.</summary>
        public int OpponentFrame;

        /// <summary>The observation made from the match and both fighters' components.</summary>
        public static CpuObservation Of(in MatchState match, in Body self, in MoveState selfMove, in Body opponent, in MoveState opponentMove) => new()
        {
            Fighting = match.Phase == MatchPhase.Fighting,
            Round = match.Round,
            SelfX = self.Position.x,
            OpponentX = opponent.Position.x,
            Facing = self.Facing,
            Phase = selfMove.Phase,
            OpponentMoveId = opponentMove.MoveId,
            OpponentFrame = opponentMove.Frame,
        };

        /// <summary>Horizontal distance between the fighters.</summary>
        public readonly float Distance => math.abs(OpponentX - SelfX);

        /// <summary>Screen-space direction toward the opponent.</summary>
        public readonly Direction Toward => OpponentX > SelfX ? Direction.Forward : Direction.Back;

        /// <summary>Screen-space direction away from the opponent, the guard direction.</summary>
        public readonly Direction Away => OpponentX > SelfX ? Direction.Back : Direction.Forward;

        /// <summary>True in hitstun or blockstun.</summary>
        public readonly bool Stunned => Phase is CombatPhase.Hitstun or CombatPhase.Blockstun;
    }
}
