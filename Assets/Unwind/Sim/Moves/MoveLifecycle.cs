namespace Unwind.Sim
{
    /// <summary>Starting and ending moves.</summary>
    public static class MoveLifecycle
    {
        /// <summary>
        /// Ends the running move, if any, and starts <paramref name="choice"/>'s move: fresh flags and
        /// bookkeeping, the phase its commit implies, no hit offered, then its program up to the first
        /// pose. The program may end the move at once.
        /// </summary>
        public static void Start(ref MoveActor a, ref MoveSetBlob set, in MoveChoice choice, in MoveEnv env)
        {
            if (a.State.MoveId >= 0) End(ref a);
            ref var move = ref set.Moves[choice.MoveId];
            ref var state = ref a.State;
            state.MoveId = choice.MoveId;
            state.Frame = 0;
            state.PoseTicksLeft = 0;
            state.Flags = (state.Flags & MoveFlags.TurningEnabled) | MoveFlags.KaraWindowOpen;
            state.Phase = move.Commit == MoveCommit.Active ? CombatPhase.Startup : CombatPhase.Neutral;
            a.Hit = default;
            a.Runtime = MoveRuntime.Begin(env.Input.Current.Direction, choice.EntryDirection, choice.EntryButtons);
            if (MoveProgram.Continue(ref a, ref move, env)) End(ref a);
        }

        /// <summary>Starts a move that no input chose (hitstun, blockstun, landing).</summary>
        public static void Start(ref MoveActor a, ref MoveSetBlob set, short moveId, in MoveEnv env) =>
            Start(ref a, ref set, MoveChoice.Forced(moveId), env);

        /// <summary>Ends the running move: per-move physics overrides back to neutral, no hit offered, no move, neutral phase.</summary>
        public static void End(ref MoveActor a)
        {
            a.Body.ResetOverrides();
            a.Hit = default;
            a.State.LastMoveId = a.State.MoveId;
            a.State.MoveId = -1;
            a.State.Phase = CombatPhase.Neutral;
        }
    }
}
