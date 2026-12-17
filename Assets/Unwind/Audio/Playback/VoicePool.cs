using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Unwind.Audio
{
    /// <summary>The audio sources, on one persistent game object, reused across sounds.</summary>
    internal sealed class VoicePool : IDisposable
    {
        private readonly GameObject _host;
        private readonly CategoryLevels _levels;
        private readonly List<Voice> _voices;

        public VoicePool(int initialSize, CategoryLevels levels)
        {
            InitialSize = initialSize;
            _levels = levels;
            _voices = new List<Voice>(initialSize);
            _host = new GameObject("Audio Voices");
            Object.DontDestroyOnLoad(_host);
            for (var i = 0; i < initialSize; i++) Add();
        }

        /// <summary>Sources created up front.</summary>
        public int InitialSize { get; }

        /// <summary>Sources created so far.</summary>
        public int Count => _voices.Count;

        /// <summary>The voice at <paramref name="index"/>.</summary>
        public Voice this[int index] => _voices[index];

        /// <summary>Returns a free voice, creating one with a warning when all are busy.</summary>
        public Voice Rent()
        {
            foreach (var voice in _voices)
                if (!voice.IsActive) return voice;

            if (_voices.Count == InitialSize)
                AudioLog.Warn($"The source pool grew past {InitialSize}; raise AudioSettings.poolSize to cover peak sounds.");
            return Add();
        }

        /// <summary>Returns the voice that still plays the sound of <paramref name="handle"/>.</summary>
        public bool TryGet(AudioHandle handle, out Voice voice)
        {
            voice = handle.Slot >= 0 && handle.Slot < _voices.Count ? _voices[handle.Slot] : null;
            return voice != null && voice.IsActive && voice.Generation == handle.Generation;
        }

        /// <summary>Stops every sound and destroys the sources.</summary>
        public void Dispose()
        {
            if (_host == null) return;
            foreach (var voice in _voices)
                if (voice.IsActive) voice.Release();
            Object.Destroy(_host);
        }

        private Voice Add()
        {
            var voice = new Voice(_host.AddComponent<AudioSource>(), _voices.Count, _levels);
            _voices.Add(voice);
            return voice;
        }
    }
}
