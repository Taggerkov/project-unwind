namespace Unwind.Sim
{
    /// <summary>
    /// Pools of moves to choose from. Each walker keeps the best match so far in <c>best</c> and replaces
    /// it only with a strictly higher score, so chaining walkers keeps the first of equal candidates.
    /// </summary>
    public static class MoveCandidates
    {
        /// <summary>Character moves of the given categories, lowest category first, then by id.</summary>
        public static void FromCategories(ref MoveSetBlob set, uint categoryMask, in EntryGate gate, in InputView view, ref MoveChoice best)
        {
            for (var category = MoveCategory.Neutral; category <= MoveCategory.Overdrive; category++)
            {
                if ((categoryMask & Mask(category)) == 0) continue;
                for (var id = (int)CommonMove.Count; id < set.Moves.Length; id++)
                    if (set.Moves[id].Category == category) Consider(ref set, id, gate, view, false, ref best);
            }
        }

        /// <summary>The common moves, by id.</summary>
        public static void FromCommon(ref MoveSetBlob set, in EntryGate gate, in InputView view, ref MoveChoice best)
        {
            for (var id = 0; id < (int)CommonMove.Count; id++) Consider(ref set, id, gate, view, false, ref best);
        }

        /// <summary>The moves of an explicit cancel list, in list order; follow-up moves allowed.</summary>
        public static void FromList(ref MoveSetBlob set, ref Unity.Entities.BlobArray<short> ids, in EntryGate gate, in InputView view, ref MoveChoice best)
        {
            for (var i = 0; i < ids.Length; i++) Consider(ref set, ids[i], gate, view, true, ref best);
        }

        /// <summary>Bit of a category in a category mask.</summary>
        public static uint Mask(MoveCategory category) => 1u << (int)category;

        static void Consider(ref MoveSetBlob set, int id, in EntryGate gate, in InputView view, bool allowFollowUp, ref MoveChoice best)
        {
            ref var move = ref set.Moves[id];
            if (!gate.Admits(ref move, allowFollowUp)) return;
            var entry = MoveInputs.BestEntry(ref move, view);
            if (entry < 0 || move.Inputs[entry].Score <= best.Score) return;
            ref var matched = ref move.Inputs[entry];
            best = new MoveChoice
            {
                MoveId = (short)id,
                Score = matched.Score,
                EntryButtons = matched.AnchorButtons,
                EntryDirection = MotionMatcher.EntryDirection(view, matched.AnchorMotion),
            };
        }
    }
}
