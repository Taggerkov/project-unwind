using UnityEngine;

namespace Unwind.Audio
{
    /// <summary>Configuration of the audio player.</summary>
    [CreateAssetMenu(fileName = "AudioSettings", menuName = "Unwind/Audio/Settings", order = 1)]
    public sealed class AudioSettings : ScriptableObject
    {
        [SerializeField, Min(1), Tooltip("Audio sources created up front; the pool grows past it with a warning.")]
        private int poolSize = 24;

        /// <summary>Audio sources created up front.</summary>
        public int PoolSize => poolSize;
    }
}
