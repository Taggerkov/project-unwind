using System.Collections.Generic;

namespace Unwind.Audio
{
    /// <summary>Keeps the playlist entries that can be played, logging each one left out.</summary>
    internal static class PlaylistFilter
    {
        /// <summary>Returns the playable tracks of <paramref name="playlist"/>, in order.</summary>
        public static List<AudioEvent> Playable(IReadOnlyList<AudioEvent> playlist)
        {
            var playable = new List<AudioEvent>(playlist.Count);
            for (var i = 0; i < playlist.Count; i++)
                if (IsPlayable(playlist[i], i)) playable.Add(playlist[i]);
            return playable;
        }

        private static bool IsPlayable(AudioEvent track, int index)
        {
            if (track == null)
            {
                AudioLog.Error($"Playlist entry {index} is empty; skipped.");
                return false;
            }

            if (track.Category != AudioCategory.Music)
            {
                AudioLog.Warn($"'{track.name}' at {index} is not in the Music category; skipped.");
                return false;
            }

            if (!track.HasClip)
            {
                AudioLog.Error($"'{track.name}' at {index} has no Addressable clip; skipped.");
                return false;
            }

            if (track.Loop) AudioLog.Warn($"'{track.name}' at {index} loops; the playlist will not advance past it.");
            return true;
        }
    }
}
