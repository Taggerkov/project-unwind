using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>A decaying Perlin-noise offset. Overlapping shakes keep the strongest strength and the longest time left.</summary>
    public struct ScreenShake
    {
        float _strength;
        float _duration;
        float _remaining;
        float _elapsed;

        /// <summary>Starts a shake, or extends the one running.</summary>
        /// <param name="strength">Largest offset in world units, at the start.</param>
        /// <param name="duration">Length in seconds.</param>
        public void Kick(float strength, float duration)
        {
            _strength = Mathf.Max(_strength, strength);
            _duration = duration;
            _remaining = Mathf.Max(_remaining, duration);
        }

        /// <summary>Stops any shake.</summary>
        public void Clear() => this = default;

        /// <summary>
        /// Advances the shake by <paramref name="deltaSeconds"/> and gives its offset, decaying linearly to
        /// zero. False with a zero offset when no shake runs.
        /// </summary>
        /// <param name="deltaSeconds">Time since the last call.</param>
        /// <param name="frequency">Noise sampling speed; higher is more chaotic.</param>
        /// <param name="offset">World offset on X and Y.</param>
        public bool Advance(float deltaSeconds, float frequency, out Vector2 offset)
        {
            offset = default;
            if (_remaining <= 0f) return false;

            _remaining -= deltaSeconds;
            _elapsed += deltaSeconds;

            var strength = _strength * Mathf.Clamp01(_remaining / _duration);
            var seed = _elapsed * frequency;
            offset = new Vector2(
                (Mathf.PerlinNoise(seed, 0f) - 0.5f) * 2f * strength,
                (Mathf.PerlinNoise(0f, seed) - 0.5f) * 2f * strength);

            if (_remaining <= 0f) _strength = 0f;
            return true;
        }
    }
}
