using Cysharp.Threading.Tasks;

namespace Unwind.Audio
{
    /// <summary>Plays the music playlists.</summary>
    public interface IMusicPlayer
    {
        /// <summary>
        /// Stops the current playlist and releases its clips, then loads <paramref name="type"/> and plays it.
        /// Does nothing when that playlist already plays; <see cref="PlaylistType.None"/> only stops.
        /// A later call supersedes one still loading.
        /// </summary>
        /// <param name="type">The playlist to play.</param>
        UniTask ActivatePlaylistAsync(PlaylistType type);
    }
}
