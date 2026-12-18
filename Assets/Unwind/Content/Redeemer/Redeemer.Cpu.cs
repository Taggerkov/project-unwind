using Unity.Collections;
using Unity.Entities;
using Unwind.Sim;

namespace Unwind.Content
{
    public static partial class Redeemer
    {
        public static BlobAssetReference<CpuBlob> BuildCpu(Allocator allocator = Allocator.Persistent) =>
            CpuBlobBuilder.Build(CpuPersonality, CpuMoves, CpuDefences, allocator);

        static readonly CpuPersonality CpuPersonality = new()
        {
            Adaptive = true,
            PreferredDistance = 1.08f,
            DistanceTolerance = .10f,
            Aggression = 7,
            GuardSensitivity = 55,
            ReactionDelayTicks = 3,
            GlobalAttackCooldownTicks = 16,
        };

        // Costs, posture, stance and cancel routes come from the live move set.
        static CpuMoveHint Hint(short id, Buttons buttons, Motion motion, int startup, float reach,
            int weight, int cooldown, CpuUse use = CpuUse.Strike) => new()
        {
            MoveId = id, Buttons = buttons, Motion = motion, Startup = startup,
            RangeMax = reach, Priority = weight, CooldownTicks = cooldown, Use = use
        };

        static readonly CpuMoveHint[] CpuMoves =
        {
            Hint(LightPunch, Buttons.Light, Motion.None, 6, 1.22f, 35, 25),
            Hint(Sweep, Buttons.Medium, Motion.None, 8, 2.69f, 20, 53),
            Hint(Crush, Buttons.Heavy, Motion.None, 14, 2.55f, 15, 80),
            Hint(Bash, Buttons.Unique, Motion.None, 6, 1.48f, 24, 45),
            Hint(KneeTap, Buttons.Light, Motion.Held2, 5, 1.19f, 20, 33),
            Hint(AnkleReap, Buttons.Medium, Motion.Held2, 11, 2.58f, 15, 92),
            Hint(CrownBreaker, Buttons.Heavy, Motion.Held6, 16, 2.46f, 12, 72),
            Hint(Bulwark, Buttons.Unique, Motion.Held6, 9, 1.72f, 35, 60),
            Hint(WideHook, Buttons.Unique, Motion.Held6, 10, 2.59f, 20, 65),
            Hint(Clinch, Buttons.Ability, Motion.None, 5, 1.12f, 16, 85),
            Hint(Rekka1, Buttons.Light, Motion.QuarterBack, 6, 2.52f, 22, 100),
            Hint(Rekka2, Buttons.Light, Motion.QuarterBack, 6, 2.58f, 1, 0, CpuUse.FollowUp),
            Hint(Rekka3, Buttons.Light, Motion.QuarterBack, 6, 2.62f, 1, 0, CpuUse.FollowUp),
            Hint(Dive, Buttons.Light, Motion.None, 6, 2.42f, 24, 38),
            Hint(AirShield, Buttons.Unique, Motion.None, 5, 1.52f, 42, 38),
            Hint(Plummet, Buttons.Heavy, Motion.None, 12, 2.33f, 31, 48),
            Hint(Parry, Buttons.Unique, Motion.Held4, 2, 0, 0, 90, CpuUse.Parry),
            Hint(Shift, Buttons.Guard, Motion.None, 0, 0, 0, 80, CpuUse.Swap),
            Hint(ForwardRun, Buttons.None, Motion.DoubleTap6, 0, 0, 0, 100, CpuUse.Run),
            Hint(BackDash, Buttons.None, Motion.DoubleTap4, 0, 0, 0, 105, CpuUse.BackStep),
            Hint((short)CommonMove.JumpPre, Buttons.None, Motion.Held8, 0, 0, 0, 150, CpuUse.Jump),
            Hint(AirForwardDash, Buttons.None, Motion.DoubleTap6, 0, 0, 0, 50, CpuUse.AirIn),
            Hint(AirBackDash, Buttons.None, Motion.DoubleTap4, 0, 0, 0, 50, CpuUse.AirOut),
            Hint(RisingShield, Buttons.Unique, Motion.None, 9, 1.5f, 0, 0, CpuUse.Reaction),
            Hint(Riposte, Buttons.None, Motion.None, 5, 2.6f, 0, 0, CpuUse.Reaction)
        };

        static CpuDefenceHint Guard(short move, short counter = -1) => new()
        {
            OpponentMoveId = move, CounterMoveId = counter, Priority = 100,
            Response = counter < 0 ? CpuDefenceResponse.Guard : CpuDefenceResponse.CounterMove
        };

        static readonly CpuDefenceHint[] CpuDefences =
        {
            Guard(LightPunch), Guard(Rekka1, BackDash), Guard(Rekka2), Guard(Rekka3),
            Guard(AirForwardDash, (short)CommonMove.JumpPre), Guard(AirShield), Guard(Plummet),
            Guard(Sweep), Guard(Crush), Guard(Bash), Guard(Dive), Guard(KneeTap), Guard(AnkleReap),
            Guard(CrownBreaker), Guard(Bulwark), Guard(WideHook), Guard(RisingShield), Guard(Riposte)
        };
    }
}
