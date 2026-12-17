namespace Unwind.Audio
{
    /// <summary>A read-only view of one playing sound, for diagnostics.</summary>
    /// <param name="Handle">The handle of the sound.</param>
    /// <param name="Event">The event being played.</param>
    /// <param name="Volume">The sound's own volume, before the category volume.</param>
    /// <param name="Time">The playback position in seconds.</param>
    /// <param name="Length">The clip length in seconds.</param>
    public readonly record struct VoiceInfo(AudioHandle Handle, AudioEvent Event, float Volume, float Time, float Length);
}
