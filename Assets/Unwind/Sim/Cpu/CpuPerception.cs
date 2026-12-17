using Unity.Collections;

namespace Unwind.Sim
{
    /// <summary>What the CPU learns between two decisions: a new round, the end of its blockstun, the opponent's moves, the passing of time.</summary>
    public static class CpuPerception
    {
        /// <summary>
        /// Updates <paramref name="state"/> from what changed since the last tick seen: a new round resets it
        /// and the cooldowns, a blockstun that ended frees the block commitment, and an opponent move that
        /// ended or started clears or raises the threat.
        /// </summary>
        public static void Observe(ref CpuState state, NativeArray<CpuCooldown> cooldowns, in CpuObservation seen, ref CpuBlob cpu)
        {
            if (seen.Round != state.Round)
            {
                state = CpuState.Begin(seen.Round);
                for (var i = 0; i < cooldowns.Length; i++) cooldowns[i] = default;
            }

            var blockstunned = seen.Phase == CombatPhase.Blockstun;
            if (state.WasBlockstunned && !blockstunned) BlockstunEnded(ref state);
            state.WasBlockstunned = blockstunned;

            var changed = seen.OpponentMoveId != state.OpponentMoveId || seen.OpponentFrame < state.OpponentFrame;
            if (changed && state.OpponentMoveId >= 0) OpponentMoveEnded(ref state);
            if (changed && seen.OpponentMoveId >= 0) OpponentMoveStarted(ref state, seen.OpponentMoveId, ref cpu);
            state.OpponentMoveId = seen.OpponentMoveId;
            state.OpponentFrame = seen.OpponentFrame;
        }

        /// <summary>Counts the global, reaction and per-hint cooldowns down by one tick; a finished global cooldown ends the CoolDown phase.</summary>
        public static void TickCooldowns(ref CpuState state, NativeArray<CpuCooldown> cooldowns)
        {
            if (state.GlobalCooldown > 0) state.GlobalCooldown--;
            if (state.ReactionDelay > 0) state.ReactionDelay--;
            if (state.Phase == CpuPhase.CoolDown && state.GlobalCooldown <= 0) state.Phase = CpuPhase.Reposition;
            for (var i = 0; i < cooldowns.Length; i++)
                if (cooldowns[i].Ticks > 0)
                    cooldowns[i] = new CpuCooldown { Ticks = cooldowns[i].Ticks - 1 };
        }

        /// <summary>The next threat gets a fresh guard roll rather than the one that caused this block.</summary>
        static void BlockstunEnded(ref CpuState state)
        {
            state.CommittedToBlock = false;
            ForgetGuardRoll(ref state);
        }

        static void OpponentMoveEnded(ref CpuState state)
        {
            state.ThreatActive = false;
            state.Defence = -1;
            ForgetGuardRoll(ref state);
        }

        /// <summary>A move with a defence hint other than Ignore is a threat; a new threat starts the reaction delay unless the guard roll is already made.</summary>
        static void OpponentMoveStarted(ref CpuState state, int moveId, ref CpuBlob cpu)
        {
            state.Defence = cpu.IndexOfDefence(moveId);
            state.ThreatActive = state.Defence >= 0 && cpu.Defences[state.Defence].Response != CpuDefenceResponse.Ignore;
            if (state.ThreatActive && !state.GuardDecided) state.ReactionDelay = cpu.Personality.ReactionDelayTicks;
        }

        /// <summary>Forgets the guard roll of the current threat.</summary>
        public static void ForgetGuardRoll(ref CpuState state)
        {
            state.GuardDecided = false;
            state.GuardThisThreat = false;
        }
    }
}
