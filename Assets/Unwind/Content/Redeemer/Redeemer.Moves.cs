using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        static void DefineMoves(MoveSetBuilder set)
        {
            set.Move(LightPunch, "5AtkP", MoveCategory.Normal)
                .Input(Motion.DisallowAnyUp, Buttons.Light)
                .GatlingInto(ForwardRun, LightPunch)
                .SoundOnHit(0)
                .Pose(100, 3).Pose(101, 3)
                .BeginActive().Hit(RedeemerHits.Light).Pose(102, 3).ClearHit()
                .BeginRecovery().Pose(101, 3).Pose(100, 3);

            set.Move(ForwardRun, "ForwardRun", MoveCategory.Movement)
                .Input(Motion.DoubleTap6)
                .AddVelocity(MoveStat.ForwardDashInitialSpeed, 0)
                .Drive(MoveStat.ForwardDashSpeed, MoveStat.ForwardDashAcceleration)
                .EndOnRelease()
                .Loop(m => m.Pose(0, 1));

            Rekka(set, Rekka1, "Rekka1", advance: 2, RedeemerHits.Rekka, lastPoseTicks: 100).GatlingInto(Rekka2);
            Rekka(set, Rekka2, "Rekka2", advance: 2, RedeemerHits.Rekka, lastPoseTicks: 100).GatlingInto(Rekka3);
            Rekka(set, Rekka3, "Rekka3", advance: 5, RedeemerHits.RekkaLauncher, lastPoseTicks: 3);

            set.Move(BackDash, "BDash", MoveCategory.Movement)
                .Input(Motion.DoubleTap4)
                .Pose(Placeholder, 3)
                .AddVelocity(MoveOperand.Stat(MoveStat.BackDashSpeed, -1), MoveStat.BackDashJump)
                .Become(Posture.Airborne).ForceUnground()
                .DisableFriction()
                .WaitForLanding(Placeholder)
                .RestoreFriction();

            set.Move(AirBackDash, "AirBDash", MoveCategory.Movement)
                .From(Posture.Airborne).Input(Motion.DoubleTap4).RequiresAirAction()
                .CloseKaraWindow().UseAirAction()
                .HaltMomentum().DisableFriction().DisableGravity()
                .AddVelocity(MoveOperand.Stat(MoveStat.AirBackDashSpeed, -1), 0)
                .Pose(Placeholder, MoveStat.AirBackDashTicks)
                .RestoreFriction().RestoreGravity();

            set.Move(AirForwardDash, "AirFDash", MoveCategory.Movement)
                .From(Posture.Airborne).Input(Motion.DoubleTap6).RequiresAirAction()
                .CloseKaraWindow().UseAirAction()
                .HaltMomentum().DisableFriction().DisableGravity()
                .Pose(Placeholder, MoveStat.AirForwardDashTicks)
                .AddVelocity(MoveStat.AirForwardDashSpeed, 0)
                .Pose(Placeholder, MoveStat.AirForwardDashBurstTicks)
                .RestoreFriction().RestoreGravity()
                .ScaleVelocityEachTick(MoveStat.AirForwardDashDecay)
                .Pose(Placeholder, 4);
        }

        /// <summary>One hit of the 214L rekka chain; the follow-ups close the kara window and come only from the previous hit.</summary>
        static MoveBuilder Rekka(MoveSetBuilder set, short id, string name, float advance, in HitSpec hit, int lastPoseTicks)
        {
            var move = set.Move(id, name, MoveCategory.Special).Input(Motion.QuarterBack, Buttons.Light);
            if (id != Rekka1) move.FollowUp().CloseKaraWindow();
            return move
                .AddVelocity(advance, 0)
                .Pose(200, 3).Pose(201, 3)
                .Hit(hit).BeginActive().Pose(201, 3)
                .BeginRecovery().Pose(201, 3).Pose(200, lastPoseTicks);
        }
    }
}
