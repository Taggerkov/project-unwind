using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unwind.Audio
{
    /// <summary>The menu and combat playlists.</summary>
    [CreateAssetMenu(fileName = "MusicSettings", menuName = "Unwind/Audio/Music Settings", order = 2)]
    public sealed class MusicSettings : ScriptableObject
    {
        [SerializeField, Tooltip("Played in the main menu and character select. Every event must be in the Music category.")]
        private AudioEvent[] menuPlaylist = Array.Empty<AudioEvent>();

        [SerializeField, Tooltip("Played in combat. Every event must be in the Music category.")]
        private AudioEvent[] combatPlaylist = Array.Empty<AudioEvent>();

        /// <summary>Returns the tracks of <paramref name="type"/>; empty for <see cref="PlaylistType.None"/>.</summary>
        /// <param name="type">The playlist to return.</param>
        public IReadOnlyList<AudioEvent> GetPlaylist(PlaylistType type) => type switch
        {
            PlaylistType.Menu => menuPlaylist ?? Array.Empty<AudioEvent>(),
            PlaylistType.Combat => combatPlaylist ?? Array.Empty<AudioEvent>(),
            _ => Array.Empty<AudioEvent>()
        };
    }
}
