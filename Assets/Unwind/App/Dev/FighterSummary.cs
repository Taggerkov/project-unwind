using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>One line on what a fighter is doing, for development tools.</summary>
    public static class FighterSummary
    {
        /// <summary>The running move by name, the combat phase and the posture of the fighter in <paramref name="slot"/>.</summary>
        public static string Of(SimWorld sim, int slot)
        {
            var fighter = sim.Fighter(slot);
            var move = sim.Get<MoveState>(fighter);
            return $"{MoveName(sim, fighter, move.MoveId)}, {move.Phase}, {move.Posture}";
        }

        static string MoveName(SimWorld sim, Unity.Entities.Entity fighter, int moveId)
        {
            if (moveId < 0) return "no move";
            if (!sim.Entities.HasComponent<MoveSet>(fighter)) return $"move {moveId}";
            ref var moves = ref sim.Get<MoveSet>(fighter).Value.Value.Moves;
            return moveId < moves.Length ? moves[moveId].Name.ToString() : $"move {moveId}";
        }
    }
}
