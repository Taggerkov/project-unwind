using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Unwind.Audio
{
    /// <summary>Loads and plays sound events, and controls category volumes.</summary>
    public interface IAudioPlayer
    {
        /// <summary>Raised when a sound reaches its natural end; never for a stopped sound.</summary>
        event Action<AudioHandle> Ended;

        /// <summary>Loads the clip of <paramref name="audioEvent"/>. Each preload is matched by one <see cref="Unload"/>.</summary>
        /// <param name="audioEvent">The event to load.</param>
        /// <param name="cancellationToken">Cancels the wait; the load is then counted as released.</param>
        UniTask PreloadAsync(AudioEvent audioEvent, CancellationToken cancellationToken = default);

        /// <summary>Loads the clips of every event in parallel; null entries are skipped.</summary>
        /// <param name="audioEvents">The events to load.</param>
        /// <param name="cancellationToken">Cancels the wait.</param>
        UniTask PreloadAsync(IEnumerable<AudioEvent> audioEvents, CancellationToken cancellationToken = default);

        /// <summary>Releases one preload of the clip of <paramref name="audioEvent"/>; the clip is freed when none remain.</summary>
        /// <param name="audioEvent">The event to release.</param>
        void Unload(AudioEvent audioEvent);

        /// <summary>Plays a preloaded event. Returns the default handle when the event is null or not loaded.</summary>
        /// <param name="audioEvent">The event to play.</param>
        AudioHandle Play(AudioEvent audioEvent);

        /// <summary>Stops a sound, at once or after fading it out. A stale handle is ignored.</summary>
        /// <param name="handle">The sound to stop.</param>
        /// <param name="fadeSeconds">Fade-out length; zero or less stops at once.</param>
        void Stop(AudioHandle handle, float fadeSeconds = 0f);

        /// <summary>Fades a sound's own volume to <paramref name="volume"/>. A stale handle is ignored.</summary>
        /// <param name="handle">The sound to fade.</param>
        /// <param name="volume">Target volume, zero or more.</param>
        /// <param name="seconds">Fade length; zero or less applies at once.</param>
        void FadeTo(AudioHandle handle, float volume, float seconds);

        /// <summary>True while the sound of <paramref name="handle"/> plays.</summary>
        /// <param name="handle">The sound to query.</param>
        bool IsPlaying(AudioHandle handle);

        /// <summary>Returns the volume of <paramref name="category"/>.</summary>
        /// <param name="category">The category to query.</param>
        float GetCategoryVolume(AudioCategory category);

        /// <summary>Sets the volume of <paramref name="category"/>, cancelling any fade of it.</summary>
        /// <param name="category">The category to change.</param>
        /// <param name="volume">Target volume, zero or more.</param>
        void SetCategoryVolume(AudioCategory category, float volume);

        /// <summary>Fades the volume of <paramref name="category"/> to <paramref name="volume"/>, replacing any fade of it.</summary>
        /// <param name="category">The category to change.</param>
        /// <param name="volume">Target volume, zero or more.</param>
        /// <param name="seconds">Fade length; zero or less applies at once.</param>
        void FadeCategoryVolume(AudioCategory category, float volume, float seconds);
    }
}
