using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        static void DefineCommonMoves(MoveSetBuilder set)
        {
            set.Common(CommonMove.Stand)
                .Loop(m => m.Pose(0, 9).Pose(1, 9).Pose(2, 9).Pose(1, 9));

            set.Common(CommonMove.ForwardWalk)
                .Drive(MoveStat.ForwardWalkSpeed, MoveStat.ForwardWalkAcceleration)
                .Loop(m => m.Pose(Placeholder, 1));

            set.Common(CommonMove.BackWalk)
                .Drive(MoveOperand.Stat(MoveStat.BackWalkSpeed, -1), MoveStat.BackWalkAcceleration)
                .Loop(m => m.Pose(Placeholder, 1));

            set.Common(CommonMove.StandToCrouch)
                .Become(Posture.Crouching)
                .Pose(301, 3).Pose(302, 3);

            set.Common(CommonMove.CrouchToStand)
                .Become(Posture.Standing)
                .Pose(302, 3).Pose(301, 3);

            set.Common(CommonMove.Crouch)
                .Loop(m => m.Pose(400, 9).Pose(401, 9).Pose(402, 9).Pose(401, 9));

            set.Common(CommonMove.JumpPre)
                .FrictionScale(2.8f)
                .Pose(Placeholder, 3)
                .RestoreFriction()
                .JumpKindFromEntry().AddJumpVelocity()
                .ForceUnground().Become(Posture.Airborne);

            set.Common(CommonMove.Jump)
                .OnLandStart((short)CommonMove.JumpLand)
                .Loop(m => m.Pose(Placeholder, 1));

            set.Common(CommonMove.JumpLand)
                .CloseKaraWindow().ResetAirActions().EnableIasa()
                .Pose(Placeholder, 5);

            set.Common(CommonMove.Hitstun)
                .BranchIf(MoveCondition.StunPoseOverride, "override")
                .BranchIf(MoveCondition.StunTicksAtMost, "short", 4)
                .Pose(PoseRef.Damage(0), 2).Pose(PoseRef.Damage(1), MoveOperand.StunTicks(-4)).Pose(PoseRef.Damage(0), 2).End()
                .Label("short").Pose(PoseRef.Damage(1), MoveOperand.StunTicks()).End()
                .Label("override").Pose(PoseRef.StunOverride, MoveOperand.StunTicks());

            set.Common(CommonMove.Blockstun)
                .Pose(PoseRef.Block(0), MoveOperand.StunTicks());
        }
    }
}
