using Unity.Mathematics;

namespace Unwind.Sim
{
    /// <summary>
    /// Playfield limits of the stage, taken from the fighting camera that used to enforce them: stage
    /// edges at plus and minus 20 units, and two walls following the camera at its widest framing. The
    /// walls stood half a frustum apart on each side of the camera, minus an inset: with a vertical field
    /// of view of 60 degrees, a 16:9 screen and a framing distance of at most 6.5 units, the half frustum
    /// is tan(30 degrees) * 16 / 9 * 6.5 = 6.672 units, the inset 0.3, so the walls stood 12.743 units apart.
    /// </summary>
    public static class StageDefaults
    {
        /// <summary>Left stage edge.</summary>
        public const float MinX = -20f;

        /// <summary>Right stage edge.</summary>
        public const float MaxX = 20f;

        /// <summary>Distance between the two walls that keep the fighters on screen: both bodies, edges included, fit inside it.</summary>
        public const float MaxSeparation = 12.743f;

        /// <summary>The stage with these limits, its ground line and its spawn points.</summary>
        public static StageBounds Bounds(float groundY, float2 spawnP1, float2 spawnP2) => new()
        {
            MinX = MinX,
            MaxX = MaxX,
            GroundY = groundY,
            MaxSeparation = MaxSeparation,
            SpawnP1 = spawnP1,
            SpawnP2 = spawnP2,
        };
    }
}
