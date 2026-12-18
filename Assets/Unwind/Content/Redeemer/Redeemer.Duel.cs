using Unity.Mathematics;
using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        // Stable indices shared with the Blender action and contact exporters.
        public const short KneeTap = Dive + 1, AnkleReap = 25, CrownBreaker = 26, AirShield = 27,
            Plummet = 28, Bulwark = 29, WideHook = 30, Parry = 31, Riposte = 32, Clinch = 33,
            Break = 34, Knockdown = 35, StandUp = 36, RollBack = 37, RisingShield = 38,
            Caught = 39, ShoulderToss = 40;

        static void DefineDuel(MoveSetBuilder set)
        {
            MoveBuilder Action(short id, string name, DuelRole role = DuelRole.Standard, byte cost = 0) =>
                set.Move(id, name, MoveCategory.Normal).As(role).Effort(cost);

            MoveBuilder Forced(short id, string name, DuelRole role, byte cost = 0) =>
                Action(id, name, role, cost).FollowUp().CloseKaraWindow().Become(Posture.Standing);

            static MoveBuilder Strike(MoveBuilder move, int startup, int active, int recovery, int damage, int stun,
                float push = 2.5f, bool heavy = false) =>
                move.SoundOnHit(0).Pose(100, startup).BeginActive().Hit(RedeemerHits.Light with {
                    Damage = damage, Hitstun = stun, HitKnockback = new float2(push, 0),
                    HitstopOnHit = heavy ? 8 : 4, Blockstun = heavy ? 9 : 5,
                    Level = heavy ? HitLevel.Three : HitLevel.One
                }).Pose(102, active).ClearHit().BeginRecovery().Pose(100, recovery);

            Strike(Action(KneeTap, "Knee tap", DuelRole.Low, 9).From(Posture.Any)
                .Input(Motion.HeldAnyDown, Buttons.Light).Become(Posture.Crouching)
                .GatlingInto(KneeTap, AnkleReap), 5, 3, 9, 16, 10);
            Strike(Action(AnkleReap, "Ankle reap", DuelRole.Trip, 24).From(Posture.Any)
                .Input(Motion.HeldAnyDown, Buttons.Medium).Become(Posture.Crouching), 11, 4, 16, 32, 16, 4, true);
            Strike(Action(CrownBreaker, "Crown breaker", DuelRole.Overhead, 26)
                .Input(Motion.Held6, Buttons.Heavy), 16, 4, 16, 48, 20, 4, true);

            Strike(Action(AirShield, "Air shield", DuelRole.Overhead, 14).From(Posture.Airborne)
                .Input(Motion.None, Buttons.Unique).OnLandStart((short)CommonMove.JumpLand), 5, 5, 10, 24, 12);
            Strike(Action(Plummet, "Plummet", DuelRole.Overhead, 23).From(Posture.Airborne)
                .Input(Motion.None, Buttons.Heavy).OnLandStart((short)CommonMove.JumpLand), 12, 5, 12, 44, 18, 4, true);

            Strike(Action(Bulwark, "Bulwark", DuelRole.GuardPress, 20).Input(Motion.Held6, Buttons.Unique)
                .AddVelocity(5, 0).GatlingInto(LightPunch, Bash), 9, 5, 12, 32, 17, 5);
            Strike(Action(WideHook, "Wide hook", DuelRole.OpenHook, 22).Input(Motion.Held6, Buttons.Unique)
                .GatlingInto(Crush, Sweep), 10, 4, 14, 38, 17);
            Action(Parry, "Parry", DuelRole.Parry, 14).Input(Motion.Held4, Buttons.Unique)
                .CloseKaraWindow().Pose(400, 2).BeginActive().Pose(400, 5).BeginRecovery().Pose(400, 15);
            Strike(Forced(Riposte, "Riposte", DuelRole.Riposte).GatlingInto(Sweep, Crush), 5, 4, 12, 36, 18);

            Strike(Action(Clinch, "Clinch", DuelRole.Grab, 18).From(Posture.Any)
                .Input(Motion.None, Buttons.Ability).CloseKaraWindow().Become(Posture.Standing), 5, 3, 16, 0, 0);
            Forced(Break, "Break", DuelRole.Break).HaltMomentum().AddVelocity(-4, 0).Pose(100, 14);
            Forced(Knockdown, "Knockdown", DuelRole.Down).Pose(400, 26);
            Forced(StandUp, "Stand up", DuelRole.Rise).Pose(400, 14);
            Forced(RollBack, "Roll back", DuelRole.Retreat).AddVelocity(-6, 0).Pose(400, 20);
            Strike(Forced(RisingShield, "Rising shield", DuelRole.RisingStrike, 20), 9, 4, 13, 30, 14, 5);
            Forced(Caught, "Caught", DuelRole.Caught).HaltMomentum().Pose(100, 10);
            Strike(Forced(ShoulderToss, "Shoulder toss", DuelRole.Toss).HaltMomentum(), 8, 1, 17, 46, 18, 6, true);
        }
    }
}
