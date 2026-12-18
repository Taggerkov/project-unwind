using Unity.Collections;
using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>
    /// The CPU's choice of input for one tick, the first that applies of: stunned, a motion in progress,
    /// defend, attack, reposition.
    /// </summary>
    public static class CpuDecision
    {
        /// <summary>The screen-space input of this tick. Updates the state and the per-hint cooldowns.</summary>
        public static InputCommand Decide(ref CpuState state, NativeArray<CpuCooldown> cooldowns, in CpuObservation seen, ref CpuBlob cpu, ref Random rng)
        {
            if (seen.Stunned) return WhileStunned(ref state, seen);
            if (state.Motion.Playing) return ContinueMotion(ref state, ref cpu);
            if (ShouldDefend(ref state, ref cpu, ref rng)) return Defend(ref state, cooldowns, seen, ref cpu);

            if (state.Phase != CpuPhase.CoolDown && state.GlobalCooldown <= 0 && state.ReactionDelay <= 0)
            {
                var hint = PickAttack(ref cpu, cooldowns, seen.Distance);
                if (hint >= 0 && Roll(ref rng, cpu.Personality.Aggression)) return BeginMove(ref state, cooldowns, seen, ref cpu, hint);
            }

            state.Phase = CpuPhase.Reposition;
            return Hold(Reposition(cpu.Personality, seen));
        }

        /// <summary>
        /// The highest-priority move hint, the earliest on ties, whose range holds <paramref name="distance"/>
        /// and whose cooldown is over; -1 when none.
        /// </summary>
        public static int PickAttack(ref CpuBlob cpu, NativeArray<CpuCooldown> cooldowns, float distance)
        {
            var best = -1;
            for (var i = 0; i < cpu.Moves.Length; i++)
            {
                ref var hint = ref cpu.Moves[i];
                if (cooldowns[i].Ticks > 0 || distance < hint.RangeMin || distance > hint.RangeMax) continue;
                if (best < 0 || hint.Priority > cpu.Moves[best].Priority) best = i;
            }
            return best;
        }

        /// <summary>Toward the opponent beyond the preferred distance and its tolerance, away inside it, neutral within the band.</summary>
        public static Direction Reposition(in CpuPersonality personality, in CpuObservation seen)
        {
            var distance = seen.Distance;
            if (distance > personality.PreferredDistance + personality.DistanceTolerance) return seen.Toward;
            if (distance < personality.PreferredDistance - personality.DistanceTolerance) return seen.Away;
            return Direction.Neutral;
        }

        /// <summary>Drops the attack being input; holds away when committed to block, neutral otherwise.</summary>
        internal static InputCommand WhileStunned(ref CpuState state, in CpuObservation seen)
        {
            state.Motion = default;
            state.Attack = -1;
            state.Phase = CpuPhase.Reposition;
            return Hold(state.CommittedToBlock ? seen.Away : Direction.Neutral);
        }

        /// <summary>The motion's next direction, with the attack's buttons on its last tick.</summary>
        internal static InputCommand ContinueMotion(ref CpuState state, ref CpuBlob cpu)
        {
            var direction = CpuMotionPlayer.Advance(ref state.Motion, out var last);
            var buttons = last && state.Attack >= 0 ? cpu.Moves[state.Attack].Buttons : Buttons.None;
            return new InputCommand { Direction = direction, Buttons = buttons };
        }

        /// <summary>
        /// True when the CPU defends this tick: a threat is active, its guard roll (made once per threat) passed,
        /// and the reaction delay is over. Without a threat the roll is forgotten.
        /// </summary>
        internal static bool ShouldDefend(ref CpuState state, ref CpuBlob cpu, ref Random rng)
        {
            if (!state.ThreatActive)
            {
                CpuPerception.ForgetGuardRoll(ref state);
                return false;
            }
            if (!state.GuardDecided)
            {
                state.GuardThisThreat = Roll(ref rng, cpu.Personality.GuardSensitivity);
                state.GuardDecided = true;
            }
            return state.GuardThisThreat && state.ReactionDelay <= 0;
        }

        /// <summary>Starts the counter move when the threat's hint asks for one that is ready, and guards otherwise.</summary>
        internal static InputCommand Defend(ref CpuState state, NativeArray<CpuCooldown> cooldowns, in CpuObservation seen, ref CpuBlob cpu)
        {
            ref var defence = ref cpu.Defences[state.Defence];
            if (defence.Response == CpuDefenceResponse.CounterMove)
            {
                var counter = cpu.IndexOfMove(defence.CounterMoveId);
                if (counter >= 0 && cooldowns[counter].Ticks <= 0)
                {
                    DismissThreat(ref state);
                    return BeginMove(ref state, cooldowns, seen, ref cpu, counter);
                }
                return Hold(seen.Away);
            }
            state.CommittedToBlock = true;
            return Hold(seen.Away);
        }

        /// <summary>Treats the threat as handled although the opponent's move may still run.</summary>
        static void DismissThreat(ref CpuState state)
        {
            state.ThreatActive = false;
            state.Defence = -1;
            CpuPerception.ForgetGuardRoll(ref state);
        }

        /// <summary>
        /// Starts the cooldowns of <paramref name="hint"/>, then presses its buttons at once when it has no motion
        /// (and cools down), or starts its motion and returns the motion's first tick.
        /// </summary>
        internal static InputCommand BeginMove(ref CpuState state, NativeArray<CpuCooldown> cooldowns, in CpuObservation seen, ref CpuBlob cpu, int hint)
        {
            ref var move = ref cpu.Moves[hint];
            state.Attack = hint;
            cooldowns[hint] = new CpuCooldown { Ticks = move.CooldownTicks };
            state.GlobalCooldown = cpu.Personality.GlobalAttackCooldownTicks;

            if (move.Motion == Motion.None)
            {
                state.Phase = CpuPhase.CoolDown;
                return new InputCommand { Direction = Direction.Neutral, Buttons = move.Buttons };
            }

            state.Phase = CpuPhase.ExecuteMotion;
            state.Motion = CpuMotionPlayer.Start(move.Motion, seen.Facing);
            return ContinueMotion(ref state, ref cpu);
        }

        /// <summary>True with a chance of <paramref name="percent"/> in a hundred.</summary>
        static bool Roll(ref Random rng, int percent) => rng.NextInt(0, 100) < percent;

        static InputCommand Hold(Direction direction) => new() { Direction = direction };
    }
}
