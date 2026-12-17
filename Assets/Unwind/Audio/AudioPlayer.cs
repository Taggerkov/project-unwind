using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unwind.Audio
{
    /// <summary>Plays sound events on pooled Unity audio sources, with clips loaded through Addressables.</summary>
    public sealed class AudioPlayer : IAudioPlayer, IDisposable
    {
        private readonly ClipBank _clips = new();
        private readonly CategoryLevels _levels = new();
        private readonly VoicePool _voices;
        private readonly CancellationTokenSource _lifetime = new();

        /// <summary>Creates the source pool and starts the per-frame update, which runs until <see cref="Dispose"/>.</summary>
        /// <param name="settings">Pool configuration.</param>
        public AudioPlayer(AudioSettings settings)
        {
            _voices = new VoicePool(settings.PoolSize, _levels);
            RunAsync(_lifetime.Token).Forget();
        }

        /// <inheritdoc/>
        public event Action<AudioHandle> Ended;

        /// <summary>Audio sources created up front, from the settings.</summary>
        public int PoolSize => _voices.InitialSize;

        /// <summary>Audio sources created so far, playing or free.</summary>
        public int VoiceCount => _voices.Count;

        /// <summary>Clips currently loaded or loading.</summary>
        public int LoadedClipCount => _clips.Count;

        /// <inheritdoc/>
        public UniTask PreloadAsync(AudioEvent audioEvent, CancellationToken cancellationToken = default) =>
            IsLoadable(audioEvent) ? _clips.LoadAsync(audioEvent.Key, cancellationToken) : UniTask.CompletedTask;

        /// <inheritdoc/>
        public UniTask PreloadAsync(IEnumerable<AudioEvent> audioEvents, CancellationToken cancellationToken = default)
        {
            var loads = new List<UniTask>();
            foreach (var audioEvent in audioEvents)
                if (IsLoadable(audioEvent)) loads.Add(_clips.LoadAsync(audioEvent.Key, cancellationToken));
            return UniTask.WhenAll(loads);
        }

        /// <inheritdoc/>
        public void Unload(AudioEvent audioEvent)
        {
            if (audioEvent != null && audioEvent.HasClip) _clips.Release(audioEvent.Key);
        }

        /// <inheritdoc/>
        public AudioHandle Play(AudioEvent audioEvent)
        {
            if (audioEvent == null)
            {
                AudioLog.Warn("Play was called with no event.");
                return default;
            }

            if (!audioEvent.HasClip || !_clips.TryGetClip(audioEvent.Key, out var clip))
            {
                AudioLog.Error($"'{audioEvent.name}' is not loaded; preload it before playing.");
                return default;
            }

            var voice = _voices.Rent();
            voice.Start(audioEvent, clip);
            return voice.Handle;
        }

        /// <inheritdoc/>
        public void Stop(AudioHandle handle, float fadeSeconds = 0f)
        {
            if (!_voices.TryGet(handle, out var voice)) return;
            if (fadeSeconds > 0f) voice.FadeTo(0f, fadeSeconds, stopAtEnd: true);
            else voice.Release();
        }

        /// <inheritdoc/>
        public void FadeTo(AudioHandle handle, float volume, float seconds)
        {
            if (_voices.TryGet(handle, out var voice)) voice.FadeTo(Mathf.Max(0f, volume), seconds, stopAtEnd: false);
        }

        /// <inheritdoc/>
        public bool IsPlaying(AudioHandle handle) => _voices.TryGet(handle, out _);

        /// <inheritdoc/>
        public float GetCategoryVolume(AudioCategory category) => _levels[category];

        /// <inheritdoc/>
        public void SetCategoryVolume(AudioCategory category, float volume) => FadeCategoryVolume(category, volume, 0f);

        /// <inheritdoc/>
        public void FadeCategoryVolume(AudioCategory category, float volume, float seconds) =>
            _levels.FadeTo(category, Mathf.Max(0f, volume), seconds);

        /// <summary>Describes the voice at <paramref name="index"/> when it plays, for diagnostics.</summary>
        /// <param name="index">A voice index below <see cref="VoiceCount"/>.</param>
        /// <param name="info">The description of the playing sound; default when the voice is free.</param>
        /// <returns>True when the voice plays a sound.</returns>
        public bool TryGetVoice(int index, out VoiceInfo info)
        {
            var voice = _voices[index];
            info = voice.IsActive ? voice.Describe() : default;
            return voice.IsActive;
        }

        /// <summary>Stops the update, every sound and every source, and releases every clip.</summary>
        public void Dispose()
        {
            if (_lifetime.IsCancellationRequested) return;
            _lifetime.Cancel();
            _lifetime.Dispose();
            Ended = null;
            _voices.Dispose();
            _clips.Dispose();
        }

        private static bool IsLoadable(AudioEvent audioEvent)
        {
            if (audioEvent == null)
            {
                AudioLog.Warn("Preload was given no event; skipped.");
                return false;
            }

            if (audioEvent.HasClip) return true;
            AudioLog.Error($"'{audioEvent.name}' has no Addressable clip; skipped.");
            return false;
        }

        private async UniTaskVoid RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                while (true)
                {
                    await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
                    Tick(Time.unscaledDeltaTime);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void Tick(float deltaSeconds)
        {
            _levels.Step(deltaSeconds);
            for (var i = 0; i < _voices.Count; i++)
            {
                var voice = _voices[i];
                if (!voice.IsActive) continue;

                var handle = voice.Handle;
                var state = voice.Step(deltaSeconds);
                if (state == VoiceState.Playing) continue;

                voice.Release();
                if (state == VoiceState.Ended) RaiseEnded(handle);
            }
            _levels.ClearChanges();
        }

        private void RaiseEnded(AudioHandle handle)
        {
            try
            {
                Ended?.Invoke(handle);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
