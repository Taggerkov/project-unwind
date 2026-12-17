using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Unwind.Audio
{
    /// <summary>Plays the menu and combat playlists, advancing in order or shuffled when a track ends.</summary>
    public sealed class MusicPlayer : IMusicPlayer, IDisposable
    {
        private readonly IAudioPlayer _audio;
        private readonly MusicSettings _settings;
        private readonly System.Random _random;
        private CancellationTokenSource _activation;
        private AudioEvent[] _tracks = Array.Empty<AudioEvent>();
        private int _index;
        private AudioHandle _playing;

        /// <summary>Creates the player and subscribes to track ends until <see cref="Dispose"/>.</summary>
        /// <param name="audio">Plays and loads the tracks.</param>
        /// <param name="settings">The playlists.</param>
        /// <param name="random">Draws shuffled tracks; seed it for a reproducible order.</param>
        public MusicPlayer(IAudioPlayer audio, MusicSettings settings, System.Random random)
        {
            _audio = audio;
            _settings = settings;
            _random = random;
            _audio.Ended += OnEnded;
        }

        /// <summary>The playlist that plays; <see cref="PlaylistType.None"/> while stopped or loading.</summary>
        public PlaylistType ActivePlaylist { get; private set; }

        /// <summary>The current track; null when no playlist is active.</summary>
        public AudioEvent CurrentTrack => _tracks.Length > 0 ? _tracks[_index] : null;

        /// <summary>True while a track plays.</summary>
        public bool IsPlaying => _audio.IsPlaying(_playing);

        /// <summary>When true (the default), the next track is drawn at random, never the current one.</summary>
        public bool Shuffle { get; set; } = true;

        /// <inheritdoc/>
        public async UniTask ActivatePlaylistAsync(PlaylistType type)
        {
            if (type == ActivePlaylist && IsPlaying) return;

            var cancellationToken = BeginActivation();
            Clear();
            if (type == PlaylistType.None) return;

            var candidates = PlaylistFilter.Playable(_settings.GetPlaylist(type));
            if (candidates.Count == 0)
            {
                AudioLog.Warn($"The {type} playlist has no playable track.");
                return;
            }

            var loaded = await PreloadAsync(candidates, cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                Unload(loaded);
                return;
            }

            if (loaded.Length == 0)
            {
                Debug.LogError($"[Audio] No track of the {type} playlist could be loaded.");
                return;
            }

            _tracks = loaded;
            _index = 0;
            ActivePlaylist = type;
            PlayCurrent();
        }

        /// <summary>Skips to the next track, shuffled or in order.</summary>
        public void Next()
        {
            if (_tracks.Length == 0) return;
            _index = PlaylistOrder.Next(_index, _tracks.Length, Shuffle, _random);
            PlayCurrent();
        }

        /// <summary>Cancels a pending activation, stops the music and releases its clips.</summary>
        public void Dispose()
        {
            _audio.Ended -= OnEnded;
            CancelActivation();
            Clear();
        }

        private void OnEnded(AudioHandle handle)
        {
            if (handle == _playing) Next();
        }

        private void PlayCurrent()
        {
            _audio.Stop(_playing);
            _playing = _audio.Play(_tracks[_index]);
        }

        private void Clear()
        {
            _audio.Stop(_playing);
            _playing = default;
            Unload(_tracks);
            _tracks = Array.Empty<AudioEvent>();
            _index = 0;
            ActivePlaylist = PlaylistType.None;
        }

        private void Unload(AudioEvent[] tracks)
        {
            foreach (var track in tracks) _audio.Unload(track);
        }

        private CancellationToken BeginActivation()
        {
            CancelActivation();
            _activation = new CancellationTokenSource();
            return _activation.Token;
        }

        private void CancelActivation()
        {
            if (_activation == null) return;
            _activation.Cancel();
            _activation.Dispose();
            _activation = null;
        }

        private async UniTask<AudioEvent[]> PreloadAsync(List<AudioEvent> tracks, CancellationToken cancellationToken)
        {
            var loads = new UniTask<bool>[tracks.Count];
            for (var i = 0; i < tracks.Count; i++) loads[i] = TryPreloadAsync(tracks[i], cancellationToken);
            var succeeded = await UniTask.WhenAll(loads);

            var loaded = new List<AudioEvent>(tracks.Count);
            for (var i = 0; i < tracks.Count; i++)
                if (succeeded[i]) loaded.Add(tracks[i]);
            return loaded.ToArray();
        }

        private async UniTask<bool> TryPreloadAsync(AudioEvent track, CancellationToken cancellationToken)
        {
            try
            {
                await _audio.PreloadAsync(track, cancellationToken);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Audio] Could not load '{track.name}': {exception.Message}");
                return false;
            }
        }
    }
}
