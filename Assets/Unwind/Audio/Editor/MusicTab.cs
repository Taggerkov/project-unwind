using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Unwind.Audio.Editor
{
    /// <summary>The music player: playlist, track, skip, shuffle, activation and music volume.</summary>
    internal sealed class MusicTab
    {
        private float _fadeTarget = 1f;
        private float _fadeSeconds = 1f;

        /// <summary>Draws the tab; <paramref name="music"/> may be null when no music player is registered.</summary>
        public void Draw(MusicPlayer music, AudioPlayer audio)
        {
            if (music == null)
            {
                EditorGUILayout.HelpBox("No music player is registered.", MessageType.Warning);
                return;
            }

            var track = music.CurrentTrack;
            EditorGUILayout.LabelField("Playlist", music.ActivePlaylist.ToString());
            EditorGUILayout.LabelField("Track", track != null ? track.name : "none");
            EditorGUILayout.LabelField("State", music.IsPlaying ? "Playing" : "Stopped");
            music.Shuffle = EditorGUILayout.Toggle("Shuffle", music.Shuffle);
            if (GUILayout.Button("Next")) music.Next();
            AudioGui.Separator();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Activate", GUILayout.Width(60));
            if (GUILayout.Button("Menu")) music.ActivatePlaylistAsync(PlaylistType.Menu).Forget();
            if (GUILayout.Button("Combat")) music.ActivatePlaylistAsync(PlaylistType.Combat).Forget();
            if (GUILayout.Button("None")) music.ActivatePlaylistAsync(PlaylistType.None).Forget();
            EditorGUILayout.EndHorizontal();
            AudioGui.Separator();

            var level = audio.GetCategoryVolume(AudioCategory.Music);
            if (AudioGui.Slider("Volume", level, 1f, out var next)) audio.SetCategoryVolume(AudioCategory.Music, next);
            if (AudioGui.FadeControl(ref _fadeTarget, ref _fadeSeconds))
                audio.FadeCategoryVolume(AudioCategory.Music, _fadeTarget, _fadeSeconds);
        }
    }
}
