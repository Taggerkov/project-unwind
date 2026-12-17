namespace Unwind.Sim
{
    /// <summary>How the running move reacts to hits and to landing.</summary>
    public static class MoveReactions
    {
        /// <summary>
        /// The attacker's side of a connected hit: opens the gatling window when the move hit or was
        /// blocked. Returns the sound to play for a hit dealt, or -1.
        /// </summary>
        public static int OnHitConnected(ref MoveActor a, in HitSignals signals)
        {
            if (a.State.MoveId < 0 || !(signals.DealtHit || signals.WasBlocked)) return -1;
            a.State.Set(MoveFlags.HitConfirmed, true);
            return signals.DealtHit ? a.Runtime.HitSound : -1;
        }

        /// <summary>
        /// The victim's side: a pending hit starts the hitstun move, a pending block the blockstun move,
        /// and the pending flag is consumed. Returns the id of the move started, or -1.
        /// </summary>
        public static short OnStunPending(ref MoveActor a, ref Stun stun, ref MoveSetBlob set, in MoveEnv env)
        {
            if (!stun.PendingHit && !stun.PendingBlock) return -1;
            var hit = stun.PendingHit;
            var move = (short)(hit ? CommonMove.Hitstun : CommonMove.Blockstun);
            stun.PendingHit = stun.PendingBlock = false;
            MoveLifecycle.Start(ref a, ref set, move, env);
            if (a.State.MoveId >= 0) a.State.Phase = hit ? CombatPhase.Hitstun : CombatPhase.Blockstun;
            return move;
        }

        /// <summary>Stun ticks left: the stun length less the ticks the stun move has run, while stunned; else 0.</summary>
        public static int StunTicksLeft(in MoveState state, in Stun stun) =>
            (state.Phase is CombatPhase.Hitstun or CombatPhase.Blockstun) && stun.Ticks > state.Frame ? stun.Ticks - state.Frame : 0;

        /// <summary>Touch-down: records it for the program and starts the move's landing move, if it has one. True when a move started.</summary>
        public static bool OnLanded(ref MoveActor a, ref MoveSetBlob set, in MoveEnv env)
        {
            if (a.State.MoveId < 0) return false;
            a.Runtime.Landed = true;
            if (a.Runtime.LandMove < 0) return false;
            MoveLifecycle.Start(ref a, ref set, a.Runtime.LandMove, env);
            return true;
        }
    }
}
