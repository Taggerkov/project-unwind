namespace Unwind.Audio
{
    /// <summary>What a voice's update found.</summary>
    internal enum VoiceState
    {
        /// <summary>The sound goes on.</summary>
        Playing,

        /// <summary>The clip reached its end.</summary>
        Ended,

        /// <summary>A fade-out requested by a stop has finished.</summary>
        FadedOut
    }
}
