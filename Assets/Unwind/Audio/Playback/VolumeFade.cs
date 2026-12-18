using UnityEngine;

namespace Unwind.Audio
{
    /// <summary>A linear volume fade advanced by elapsed time.</summary>
    internal struct VolumeFade
    {
        private float _from;
        private float _to;
        private float _seconds;
        private float _elapsed;

        /// <summary>True until the fade has reached its target.</summary>
        public bool IsRunning { get; private set; }

        /// <summary>Starts a fade of <paramref name="level"/> to <paramref name="target"/>; with no length, sets the level and returns no fade.</summary>
        public static VolumeFade Begin(ref float level, float target, float seconds)
        {
            if (seconds > 0f) return new VolumeFade { _from = level, _to = target, _seconds = seconds, IsRunning = true };
            level = target;
            return default;
        }

        /// <summary>Advances the fade by <paramref name="deltaSeconds"/> and returns the new level.</summary>
        public float Step(float deltaSeconds)
        {
            _elapsed += deltaSeconds;
            var progress = Mathf.Clamp01(_elapsed / _seconds);
            IsRunning = progress < 1f;
            return Mathf.Lerp(_from, _to, progress);
        }
    }
}
