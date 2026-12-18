using UnityEngine;

namespace Unwind.Audio
{
    /// <summary>One pooled audio source and the sound it plays.</summary>
    internal sealed class Voice
    {
        private readonly AudioSource _source;
        private readonly CategoryLevels _levels;
        private readonly int _slot;
        private float _volume;
        private float _remainingSeconds;
        private VolumeFade _fade;
        private bool _stopAtFadeEnd;

        public Voice(AudioSource source, int slot, CategoryLevels levels)
        {
            _source = source;
            _slot = slot;
            _levels = levels;
        }

        /// <summary>The event being played; null while the voice is free.</summary>
        public AudioEvent Event { get; private set; }

        /// <summary>True while the voice plays a sound.</summary>
        public bool IsActive => Event != null;

        /// <summary>Counts the sounds this voice has played; stale handles carry an older value.</summary>
        public int Generation { get; private set; } = 1;

        /// <summary>The handle of the current sound.</summary>
        public AudioHandle Handle => new(_slot, Generation);

        /// <summary>Starts <paramref name="audioEvent"/> with its loaded <paramref name="clip"/>.</summary>
        public void Start(AudioEvent audioEvent, AudioClip clip)
        {
            Event = audioEvent;
            _volume = audioEvent.Volume;
            _remainingSeconds = audioEvent.Speed > 0f ? clip.length / audioEvent.Speed : 0f;
            _source.clip = clip;
            _source.loop = audioEvent.Loop;
            _source.pitch = audioEvent.Speed;
            ApplyVolume();
            _source.Play();
        }

        /// <summary>Fades the sound's own volume to <paramref name="target"/>, stopping it at the end when asked.</summary>
        public void FadeTo(float target, float seconds, bool stopAtEnd)
        {
            _fade = VolumeFade.Begin(ref _volume, target, seconds);
            _stopAtFadeEnd = stopAtEnd;
            ApplyVolume();
        }

        /// <summary>Advances fades and the end-of-clip countdown by <paramref name="deltaSeconds"/>.</summary>
        public VoiceState Step(float deltaSeconds)
        {
            if (_fade.IsRunning)
            {
                _volume = _fade.Step(deltaSeconds);
                if (!_fade.IsRunning && _stopAtFadeEnd) return VoiceState.FadedOut;
                ApplyVolume();
            }
            else if (_levels.Changed(Event.Category))
            {
                ApplyVolume();
            }

            if (Event.Loop) return VoiceState.Playing;
            _remainingSeconds -= deltaSeconds;
            return _remainingSeconds > 0f ? VoiceState.Playing : VoiceState.Ended;
        }

        /// <summary>Describes the current sound.</summary>
        public VoiceInfo Describe() =>
            new(Handle, Event, _volume, _source.time, _source.clip != null ? _source.clip.length : 0f);

        /// <summary>Stops the source and frees the voice, making its handle stale.</summary>
        public void Release()
        {
            _source.Stop();
            _source.clip = null;
            Event = null;
            _fade = default;
            _stopAtFadeEnd = false;
            Generation++;
        }

        private void ApplyVolume() => _source.volume = Mathf.Clamp01(_volume * _levels[Event.Category]);
    }
}
