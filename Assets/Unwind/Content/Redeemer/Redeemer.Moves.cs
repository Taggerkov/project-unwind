using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        public const short Sweep = AirForwardDash + 1;
        public const short Crush = Sweep + 1;
        public const short Bash = Crush + 1;
        public const short Shift = Bash + 1;
        public const short Dive = Shift + 1;

        static MoveBuilder DefineMoves(MoveSetBuilder set)
        {
            var light = set.Move(LightPunch, "5AtkP", MoveCategory.Normal).Effort(10)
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

            Rekka(set, Rekka1, "Rekka1", advance: 2, RedeemerHits.Rekka, lastPoseTicks: 19).GatlingInto(Rekka2);
            Rekka(set, Rekka2, "Rekka2", advance: 2, RedeemerHits.Rekka, lastPoseTicks: 19).GatlingInto(Rekka3);
            Rekka(set, Rekka3, "Rekka3", advance: 5, RedeemerHits.RekkaLauncher, lastPoseTicks: 3);

            set.Move(BackDash, "BDash", MoveCategory.Movement)
                .Input(Motion.DoubleTap4)
                .Pose(0, 3)
                .AddVelocity(MoveOperand.Stat(MoveStat.BackDashSpeed, -1), MoveStat.BackDashJump)
                .Become(Posture.Airborne).ForceUnground()
                .DisableFriction()
                .WaitForLanding(0)
                .RestoreFriction();

            set.Move(AirBackDash, "AirBDash", MoveCategory.Movement)
                .From(Posture.Airborne).Input(Motion.DoubleTap4).RequiresAirAction()
                .CloseKaraWindow().UseAirAction()
                .HaltMomentum().DisableFriction().DisableGravity()
                .AddVelocity(MoveOperand.Stat(MoveStat.AirBackDashSpeed, -1), 0)
                .Pose(0, MoveStat.AirBackDashTicks)
                .RestoreFriction().RestoreGravity();

            set.Move(AirForwardDash, "AirFDash", MoveCategory.Movement)
                .From(Posture.Airborne).Input(Motion.DoubleTap6).RequiresAirAction()
                .CloseKaraWindow().UseAirAction()
                .HaltMomentum().DisableFriction().DisableGravity()
                .Pose(0, MoveStat.AirForwardDashTicks)
                .AddVelocity(MoveStat.AirForwardDashSpeed, 0)
                .Pose(0, MoveStat.AirForwardDashBurstTicks)
                .RestoreFriction().RestoreGravity()
                .ScaleVelocityEachTick(MoveStat.AirForwardDashDecay)
                .Pose(0, 4);

            return light;
        }

        static void DefineWeapons(MoveSetBuilder set, MoveBuilder light)
        {
            light.GatlingInto(Sweep, Crush, Bash, KneeTap, CrownBreaker, Bulwark, WideHook);
            set.Move(Sweep, "Chain sweep", MoveCategory.Normal).Effort(18)
                .Input(Motion.None, Buttons.Medium).GatlingInto(LightPunch, Crush, Bash)
                .SoundOnHit(0).Pose(200, 8).BeginActive().Hit(RedeemerHits.Rekka with { Damage = 34, Hitstun = 15 })
                .Pose(201, 4).ClearHit().BeginRecovery().Pose(200, 10);

            set.Move(Crush, "Iron bell", MoveCategory.Normal).Effort(28)
                .Input(Motion.None, Buttons.Heavy).GatlingInto(Sweep, LightPunch)
                .SoundOnHit(0).Pose(100, 6).Pose(200, 8).BeginActive()
                .Hit(RedeemerHits.Rekka with { Damage = 60, Hitstun = 19, HitstopOnHit = 9, Level = HitLevel.Three })
                .Pose(201, 5).ClearHit().BeginRecovery().Pose(101, 17);

            set.Move(Bash, "Shield bash", MoveCategory.Normal).Effort(16)
                .Input(Motion.None, Buttons.Unique).GatlingInto(LightPunch, Sweep)
                .SoundOnHit(0).Pose(400, 6).AddVelocity(4, 0).BeginActive()
                .Hit(RedeemerHits.Light with { Damage = 28, Hitstun = 13 }).Pose(102, 4)
                .ClearHit().BeginRecovery().Pose(100, 12);

            set.Move(Shift, "Change guard", MoveCategory.Normal).Effort(0, swap: true)
                .Input(Motion.None, Buttons.Guard).CloseKaraWindow().Pose(400, 4).Pose(0, 6);

            set.Move(Dive, "Falling strike", MoveCategory.Normal).Effort(15)
                .From(Posture.Airborne).Input(Motion.None, Buttons.Light).OnLandStart((short)CommonMove.JumpLand)
                .SoundOnHit(0).Pose(100, 6).BeginActive().Hit(RedeemerHits.Light)
                .Pose(102, 6).ClearHit().BeginRecovery().Pose(101, 8);
        }

        /// <summary>One hit of the 214L rekka chain; the follow-ups close the kara window and come only from the previous hit.</summary>
        static MoveBuilder Rekka(MoveSetBuilder set, short id, string name, float advance, in HitSpec hit, int lastPoseTicks)
        {
            var move = set.Move(id, name, MoveCategory.Special).Effort(18).SoundOnHit(0).Input(Motion.QuarterBack, Buttons.Light);
            if (id != Rekka1) move.FollowUp().CloseKaraWindow();
            return move
                .AddVelocity(advance, 0)
                .Pose(200, 3).Pose(201, 3)
                .Hit(hit).BeginActive().Pose(201, 3)
                .ClearHit().BeginRecovery().Pose(201, 3).Pose(200, lastPoseTicks);
        }
    }
}
