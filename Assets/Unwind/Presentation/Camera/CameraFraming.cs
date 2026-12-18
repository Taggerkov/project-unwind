using Unity.Mathematics;

namespace Unwind.Presentation
{
    /// <summary>Where the fight camera wants to be to keep both fighters in frame without showing past the stage.</summary>
    public static class CameraFraming
    {
        /// <summary>
        /// The camera X and its distance from the fight plane. The distance fits both fighters plus
        /// <paramref name="padding"/> on each side, clamped to the zoom range; the X is their midpoint,
        /// clamped so the frustum stays inside the stage, or the stage centre when the stage is narrower
        /// than the frustum.
        /// </summary>
        /// <param name="x0">World X of player one.</param>
        /// <param name="x1">World X of player two.</param>
        /// <param name="padding">Margin beyond the outermost fighter on each side.</param>
        /// <param name="minDistance">Closest allowed distance.</param>
        /// <param name="maxDistance">Farthest allowed distance.</param>
        /// <param name="stageLeft">Left stage edge.</param>
        /// <param name="stageRight">Right stage edge.</param>
        /// <param name="halfWidthPerDistance">Half the frustum width at distance one: tan(vertical FOV / 2) times aspect.</param>
        /// <returns>X in <c>x</c>, distance in <c>y</c>.</returns>
        public static float2 Frame(float x0, float x1, float padding, float minDistance, float maxDistance,
            float stageLeft, float stageRight, float halfWidthPerDistance)
        {
            var left = math.min(x0, x1) - padding;
            var right = math.max(x0, x1) + padding;
            var distance = math.clamp((right - left) * 0.5f / halfWidthPerDistance, minDistance, maxDistance);

            var halfFrustum = halfWidthPerDistance * distance;
            var lo = stageLeft + halfFrustum;
            var hi = stageRight - halfFrustum;
            var x = lo <= hi ? math.clamp((left + right) * 0.5f, lo, hi) : (stageLeft + stageRight) * 0.5f;
            return new float2(x, distance);
        }
    }
}
