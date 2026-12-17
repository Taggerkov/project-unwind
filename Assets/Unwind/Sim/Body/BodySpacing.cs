using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>
    /// How the two bodies share the stage: walls that keep both inside <see cref="StageBounds.MaxSeparation"/>,
    /// and upright capsules (radius the half width) that push each other apart horizontally.
    /// </summary>
    public static class BodySpacing
    {
        /// <summary>
        /// The two walls of this step, centred on the fighters' midpoint and shifted to lie inside the stage,
        /// <see cref="StageBounds.MaxSeparation"/> apart (or the stage width when that is smaller).
        /// </summary>
        public static float2 Walls(in StageBounds stage, float midX)
        {
            var width = math.min(stage.MaxSeparation, stage.MaxX - stage.MinX);
            var left = math.clamp(midX - width * 0.5f, stage.MinX, stage.MaxX - width);
            return new float2(left, left + width);
        }

        /// <summary>Lowest and highest X a body of the given half width may take between the walls.</summary>
        public static float2 Limits(float2 walls, float halfWidth) => new(walls.x + halfWidth, walls.y - halfWidth);

        /// <summary>
        /// Horizontal distance between the centres of two upright capsules below which they touch. A capsule
        /// stands on its Y with radius halfWidth and the given height; zero when they are apart vertically.
        /// </summary>
        public static float ContactDistance(float y0, in CharacterStats a, float y1, in CharacterStats b)
        {
            var reach = a.BodyHalfWidth + b.BodyHalfWidth;
            var gap = math.max(0, math.max(AxisBottom(y0, a), AxisBottom(y1, b)) - math.min(AxisTop(y0, a), AxisTop(y1, b)));
            return gap >= reach ? 0 : math.sqrt(reach * reach - gap * gap);
        }

        /// <summary>
        /// Pushes two bodies apart horizontally so their centres are at least <paramref name="contact"/> apart.
        /// Each gives way in proportion to how far it moved toward the other this step (equally when neither
        /// did); a body held by its limits passes the rest to the other. Sides are those at the start of the
        /// step, slot 0 on the left when level. Bodies that do not touch (contact zero) pass each other freely.
        /// </summary>
        /// <param name="start">X of both bodies at the start of the step (slot 0, slot 1).</param>
        /// <param name="end">X of both bodies after moving.</param>
        /// <param name="contact">Distance at which they touch.</param>
        /// <param name="low">Lowest X of each body.</param>
        /// <param name="high">Highest X of each body.</param>
        public static float2 Separate(float2 start, float2 end, float contact, float2 low, float2 high)
        {
            var side = start.y >= start.x ? 1f : -1f;
            var overlap = contact - (end.y - end.x) * side;
            if (contact <= 0 || overlap <= 0) return end;

            var inward = math.max(0, new float2(end.x - start.x, start.y - end.y) * side);
            var total = inward.x + inward.y;
            var share = total > 0 ? inward.x / total : 0.5f;
            var x = math.clamp(end + new float2(-share, 1 - share) * overlap * side, low, high);

            x.y = math.clamp(x.y + math.max(0, contact - (x.y - x.x) * side) * side, low.y, high.y);
            x.x = math.clamp(x.x - math.max(0, contact - (x.y - x.x) * side) * side, low.x, high.x);
            return x;
        }

        static float AxisBottom(float y, in CharacterStats stats) => y + stats.BodyHalfWidth;

        static float AxisTop(float y, in CharacterStats stats) => y + math.max(stats.BodyHeight - stats.BodyHalfWidth, stats.BodyHalfWidth);
    }
}
