using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Unwind.Audio
{
    /// <summary>A sound asset: an Addressables clip with its category, volume, speed and loop flag.</summary>
    [CreateAssetMenu(fileName = "AudioEvent", menuName = "Unwind/Audio/Audio Event", order = 0)]
    public sealed class AudioEvent : ScriptableObject
    {
        [SerializeField, Tooltip("Addressable AudioClip played by this event.")]
        private AssetReferenceT<AudioClip> clip;

        [SerializeField, Tooltip("Category whose volume applies to this event.")]
        private AudioCategory category = AudioCategory.Sfx;

        [SerializeField, Min(0f), Tooltip("Playback volume before the category volume.")]
        private float volume = 1f;

        [SerializeField, Tooltip("Pitch multiplier; 1 is normal speed.")]
        private float speed = 1f;

        [SerializeField, Tooltip("Loops until stopped through its handle.")]
        private bool loop;

        /// <summary>The Addressables key (asset GUID) of the clip.</summary>
        public string Key => clip?.AssetGUID;

        /// <summary>True when a valid Addressables clip is assigned.</summary>
        public bool HasClip => clip != null && clip.RuntimeKeyIsValid();

        /// <summary>The category whose volume applies to this event.</summary>
        public AudioCategory Category => category;

        /// <summary>Playback volume before the category volume.</summary>
        public float Volume => volume;

        /// <summary>Pitch multiplier; 1 is normal speed.</summary>
        public float Speed => speed;

        /// <summary>True when the sound loops until stopped.</summary>
        public bool Loop => loop;
    }
}
