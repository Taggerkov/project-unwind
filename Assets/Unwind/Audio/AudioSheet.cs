using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unwind.Audio
{
    /// <summary>A character's sounds, keyed by the numeric id its moves use.</summary>
    [CreateAssetMenu(fileName = "AudioSheet", menuName = "Unwind Database/Audio/AudioSheet")]
    public sealed class AudioSheet : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("AudioEvents")]
        private SerializedDictionary<uint, AudioEvent> audioEvents = new();

        /// <summary>Every entry of the sheet, id to event.</summary>
        public IReadOnlyDictionary<uint, AudioEvent> Entries => audioEvents;

        /// <summary>Returns the event registered under <paramref name="soundId"/>, or null with a warning.</summary>
        /// <param name="soundId">The id assigned in the inspector.</param>
        public AudioEvent Get(uint soundId)
        {
            if (audioEvents.TryGetValue(soundId, out var audioEvent)) return audioEvent;
            AudioLog.Warn($"{name}: sound id {soundId} is not registered.");
            return null;
        }
    }
}
