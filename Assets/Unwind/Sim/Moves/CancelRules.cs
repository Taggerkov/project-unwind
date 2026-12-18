namespace Unwind.Sim
{
    /// <summary>Which move, if any, input starts this tick: move entry when idle, cancels while a move runs.</summary>
    public static class CancelRules
    {
        /// <summary>Categories of plain move entry: everything but the neutral category.</summary>
        public const uint CombatMask =
            (1u << (int)MoveCategory.Movement) | (1u << (int)MoveCategory.Normal) |
            (1u << (int)MoveCategory.Special) | (1u << (int)MoveCategory.Overdrive);

        /// <summary>The move to start now, or <see cref="MoveChoice.None"/>.</summary>
        public static MoveChoice Choose(ref MoveSetBlob set, in MoveState state, in EntryGate gate, in InputView view)
        {
            if (state.MoveId < 0) return Enter(ref set, gate, view);
            ref var active = ref set.Moves[state.MoveId];
            return active.Commit == MoveCommit.Neutral
                ? FromNeutral(ref set, state.MoveId, gate, view)
                : FromActive(ref set, ref active, state, gate, view);
        }

        /// <summary>No move running: combat moves first, common moves only when none matched.</summary>
        public static MoveChoice Enter(ref MoveSetBlob set, in EntryGate gate, in InputView view)
        {
            var best = MoveChoice.None;
            MoveCandidates.FromCategories(ref set, CombatMask, gate, view, ref best);
            if (best.Found) return best;
            MoveCandidates.FromCommon(ref set, gate, view, ref best);
            return best;
        }

        /// <summary>Neutral commit is transparent: any combat move, or a different common move, replaces it.</summary>
        static MoveChoice FromNeutral(ref MoveSetBlob set, int activeId, in EntryGate gate, in InputView view)
        {
            var combat = MoveChoice.None;
            MoveCandidates.FromCategories(ref set, CombatMask, gate, view, ref combat);
            if (Other(combat, activeId)) return combat;
            var common = MoveChoice.None;
            MoveCandidates.FromCommon(ref set, gate, view, ref common);
            return Other(common, activeId) ? common : MoveChoice.None;
        }

        /// <summary>Active commit, in order: kara, IASA, gatling on a connected hit, whiff cancel from recovery.</summary>
        static MoveChoice FromActive(ref MoveSetBlob set, ref MoveDef active, in MoveState state, in EntryGate gate, in InputView view)
        {
            if (state.Has(MoveFlags.KaraWindowOpen))
            {
                var kara = MoveChoice.None;
                MoveCandidates.FromCategories(ref set, Ladder(active.Category), gate, view, ref kara);
                if (active.Category != MoveCategory.Overdrive)
                    MoveCandidates.FromCategories(ref set, MoveCandidates.Mask(active.Category), gate, view, ref kara);
                if (Other(kara, state.MoveId)) return kara;
            }
            if (state.Has(MoveFlags.Iasa))
            {
                var iasa = MoveChoice.None;
                MoveCandidates.FromCategories(ref set, CombatMask, gate, view, ref iasa);
                if (Other(iasa, state.MoveId)) return iasa;
            }
            var best = MoveChoice.None;
            if (state.Has(MoveFlags.HitConfirmed))
            {
                MoveCandidates.FromList(ref set, ref active.Gatlings, gate, view, ref best);
                MoveCandidates.FromCategories(ref set, Ladder(active.Category), gate, view, ref best);
            }
            else if (state.Phase == CombatPhase.Recovery)
                MoveCandidates.FromList(ref set, ref active.WhiffCancels, gate, view, ref best);
            return best;
        }

        /// <summary>Categories a connected hit always cancels into: every category above Movement, Normal or Special.</summary>
        public static uint Ladder(MoveCategory category)
        {
            if (category is MoveCategory.Neutral or MoveCategory.Overdrive) return 0;
            var mask = 0u;
            for (var above = category + 1; above <= MoveCategory.Overdrive; above++) mask |= MoveCandidates.Mask(above);
            return mask;
        }

        static bool Other(in MoveChoice choice, int activeId) => choice.Found && choice.MoveId != activeId;
    }
}
