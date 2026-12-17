using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>Runs move programs: one tick at a time, instructions between poses run at once.</summary>
    public static class MoveProgram
    {
        /// <summary>Ticks from the start of a move during which a kara cancel may replace it.</summary>
        public const int KaraTicks = 3;

        /// <summary>Global pose ids per collection; by-level poses move one collection per hit level.</summary>
        const uint PosesPerCollection = 100;

        /// <summary>
        /// Advances the running move by one tick: frame count, kara window, per-tick drivers, then the
        /// pose timer and, when it runs out, the next instructions. True when the move ended.
        /// </summary>
        public static bool Tick(ref MoveActor a, ref MoveDef move, in MoveEnv env)
        {
            a.State.Frame++;
            if (a.State.Frame >= KaraTicks) a.State.Set(MoveFlags.KaraWindowOpen, false);
            if (RunDrivers(ref a, env)) return true;
            return --a.State.PoseTicksLeft <= 0 && Continue(ref a, ref move, env);
        }

        /// <summary>
        /// Runs instructions from the program counter until one shows a pose. True when the program ran
        /// out, or looped without showing a pose (which would never end), so the move ended.
        /// </summary>
        public static bool Continue(ref MoveActor a, ref MoveDef move, in MoveEnv env)
        {
            ref var program = ref move.Program;
            for (var steps = 0; steps <= program.Length; steps++)
            {
                if (a.Runtime.Pc >= program.Length) return true;
                ref var instruction = ref program[a.Runtime.Pc++];
                if (Execute(ref a, ref move, instruction, env)) return false;
            }
            return true;
        }

        /// <summary>Runs one instruction. True when it shows a pose, ending the tick's run.</summary>
        static bool Execute(ref MoveActor a, ref MoveDef move, in MoveInstruction i, in MoveEnv env)
        {
            ref var state = ref a.State;
            ref var body = ref a.Body;
            ref var runtime = ref a.Runtime;
            switch (i.Op)
            {
                case MoveOp.Pose:
                    state.PoseId = PoseOf(i, env.Stun);
                    state.PoseTicksLeft = i.A.Ticks(env);
                    return true;
                case MoveOp.Goto:
                    runtime.Pc = i.Index;
                    break;
                case MoveOp.BranchIf:
                    if (Holds((MoveCondition)i.Kind, i.A, a, env)) runtime.Pc = i.Index;
                    break;
                case MoveOp.SetPhase:
                    state.Phase = (CombatPhase)i.Kind;
                    break;
                case MoveOp.SetHit:
                    a.Hit = new ActiveHit { Enabled = true, HitId = ++runtime.HitCount, Spec = move.Hits[i.Index] };
                    break;
                case MoveOp.ClearHit:
                    a.Hit = default;
                    break;
                case MoveOp.AddVelocity:
                    body.FreeVelocity += new float2(i.A.Resolve(env) * body.Facing, i.B.Resolve(env));
                    break;
                case MoveOp.AddJumpVelocity:
                    body.FreeVelocity += new float2(JumpDistance(state.Jump, env.Stats) * body.Facing, env.Stats.JumpHeight);
                    break;
                case MoveOp.DriveVelocity:
                    runtime.Drivers |= MoveDrivers.DriveVelocity;
                    runtime.DriveSpeed = i.A.Resolve(env);
                    runtime.DriveAcceleration = i.B.Resolve(env);
                    break;
                case MoveOp.ScaleVelocity:
                    runtime.Drivers |= MoveDrivers.ScaleVelocity;
                    runtime.ScaleFactor = i.A.Resolve(env);
                    break;
                case MoveOp.HaltMomentum:
                    body.FreeVelocity = float2.zero;
                    break;
                case MoveOp.FrictionScale:
                    body.FrictionScale = i.A.Resolve(env);
                    body.IgnoreFriction = false;
                    break;
                case MoveOp.DisableFriction:
                    body.IgnoreFriction = true;
                    break;
                case MoveOp.DisableGravity:
                    body.IgnoreGravity = true;
                    break;
                case MoveOp.RestoreGravity:
                    body.IgnoreGravity = false;
                    break;
                case MoveOp.ForceUnground:
                    body.UngroundTicks = (byte)math.clamp(i.A.Ticks(env), 0, byte.MaxValue);
                    break;
                case MoveOp.SetPosture:
                    state.Posture = (Posture)i.Kind;
                    break;
                case MoveOp.CloseKaraWindow:
                    state.Set(MoveFlags.KaraWindowOpen, false);
                    break;
                case MoveOp.EnableIasa:
                    state.Set(MoveFlags.Iasa, true);
                    break;
                case MoveOp.UseAirAction:
                    state.AirActionsUsed++;
                    break;
                case MoveOp.ResetAirActions:
                    state.AirActionsUsed = 0;
                    break;
                case MoveOp.JumpKindFromEntry:
                    state.Jump = runtime.EntryStick switch
                    {
                        Direction.UpBack => JumpKind.Backward,
                        Direction.UpForward => JumpKind.Forward,
                        _ => JumpKind.Neutral,
                    };
                    break;
                case MoveOp.SoundOnHit:
                    runtime.HitSound = i.Index;
                    break;
                case MoveOp.EndOnRelease:
                    runtime.Drivers |= MoveDrivers.EndOnRelease;
                    break;
                case MoveOp.LandInto:
                    runtime.LandMove = i.Index;
                    break;
            }
            return false;
        }

        /// <summary>Applies the drivers switched on by the program. True when a negative edge ends the move.</summary>
        static bool RunDrivers(ref MoveActor a, in MoveEnv env)
        {
            ref var runtime = ref a.Runtime;
            ref var velocity = ref a.Body.FreeVelocity;
            if (runtime.Has(MoveDrivers.DriveVelocity))
                velocity.x = Approach(velocity.x, runtime.DriveSpeed * a.Body.Facing, runtime.DriveAcceleration * MatchConfig.TickSeconds);
            if (runtime.Has(MoveDrivers.ScaleVelocity))
                velocity.x *= runtime.ScaleFactor;
            return runtime.Has(MoveDrivers.EndOnRelease) && Released(runtime, env.Input);
        }

        /// <summary>The entry button or the entry direction was let go this tick.</summary>
        static bool Released(in MoveRuntime runtime, in InputView input) =>
            MotionMatcher.Released(input, runtime.EdgeButtons) ||
            (runtime.EdgeDirection != Direction.Neutral && MotionMatcher.Left(input, runtime.EdgeDirection));

        static float Approach(float value, float target, float maxStep) =>
            value + math.clamp(target - value, -maxStep, maxStep);

        static float JumpDistance(JumpKind kind, in CharacterStats stats) => kind switch
        {
            JumpKind.Forward => stats.ForwardJumpDistance,
            JumpKind.Backward => -stats.BackJumpDistance,
            _ => 0,
        };

        static uint PoseOf(in MoveInstruction i, in Stun stun) => (PoseSource)i.Kind switch
        {
            PoseSource.ByHitLevel => i.Pose + (uint)stun.Level * PosesPerCollection,
            PoseSource.StunOverride => stun.PoseOverride,
            _ => i.Pose,
        };

        static bool Holds(MoveCondition condition, in MoveOperand operand, in MoveActor a, in MoveEnv env) => condition switch
        {
            MoveCondition.Landed => a.Runtime.Landed,
            MoveCondition.StunPoseOverride => env.Stun.OverridePose,
            MoveCondition.StunTicksAtMost => env.Stun.Ticks <= operand.Ticks(env),
            _ => false,
        };
    }
}
