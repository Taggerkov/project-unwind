using System;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>
    /// What every character's common move is, apart from its script: category, entry posture, commit
    /// and input. A character only writes the scripts.
    /// </summary>
    static class CommonSlots
    {
        /// <summary>A builder for <paramref name="slot"/> with the slot's fixed definition applied.</summary>
        public static MoveBuilder Create(CommonMove slot) => slot switch
        {
            CommonMove.Stand => Neutral(slot, MoveCategory.Neutral, Posture.Standing).Input(Motion.None),
            CommonMove.ForwardWalk => Neutral(slot, MoveCategory.Movement, Posture.Standing).Input(Motion.Held6),
            CommonMove.BackWalk => Neutral(slot, MoveCategory.Movement, Posture.Standing).Input(Motion.Held4),
            CommonMove.StandToCrouch => Neutral(slot, MoveCategory.Movement, Posture.Standing).Input(Motion.HeldAnyDown),
            CommonMove.Crouch => Neutral(slot, MoveCategory.Neutral, Posture.Crouching).Input(Motion.HeldAnyDown),
            CommonMove.CrouchToStand => Neutral(slot, MoveCategory.Movement, Posture.Crouching).Input(Motion.DisallowAnyDown),
            CommonMove.JumpPre => new MoveBuilder((short)slot, slot.ToString(), MoveCategory.Movement).From(Posture.Standing).Input(Motion.HeldAnyUp),
            CommonMove.Jump => Neutral(slot, MoveCategory.Movement, Posture.Airborne).Input(Motion.None),
            CommonMove.JumpLand => Neutral(slot, MoveCategory.Movement, Posture.Airborne),
            CommonMove.Hitstun or CommonMove.Blockstun => Neutral(slot, MoveCategory.Normal, Posture.Any).EnterWhen(StunGate.Any),
            _ => throw new ArgumentOutOfRangeException(nameof(slot)),
        };

        static MoveBuilder Neutral(CommonMove slot, MoveCategory category, Posture posture) =>
            new MoveBuilder((short)slot, slot.ToString(), category).From(posture).NeutralCommit();
    }
}
