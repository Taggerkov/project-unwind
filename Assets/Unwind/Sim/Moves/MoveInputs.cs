namespace Unwind.Sim
{
    /// <summary>Matching a move's input entries against the input history.</summary>
    public static class MoveInputs
    {
        /// <summary>True when every condition of the entry holds this tick. An entry without conditions never matches.</summary>
        public static bool Matches(ref InputEntry entry, in InputView view)
        {
            ref var conditions = ref entry.Conditions;
            if (conditions.Length == 0) return false;
            for (var i = 0; i < conditions.Length; i++)
                if (!MotionMatcher.Matches(view, conditions[i].Motion, conditions[i].Buttons)) return false;
            return true;
        }

        /// <summary>Index of the highest-scoring matching entry (the first on a tie), or -1.</summary>
        public static int BestEntry(ref MoveDef move, in InputView view)
        {
            var best = -1;
            for (var i = 0; i < move.Inputs.Length; i++)
            {
                ref var entry = ref move.Inputs[i];
                if ((best < 0 || entry.Score > move.Inputs[best].Score) && Matches(ref entry, view)) best = i;
            }
            return best;
        }
    }
}
