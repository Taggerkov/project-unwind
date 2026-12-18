using Reflex.Core;
using UnityEditor;
using UnityEngine;

namespace Unwind.Audio.Editor
{
    /// <summary>
    /// Play-mode window that inspects and drives the audio player and the music player registered in the
    /// root container. Open from Unwind, Audio, Player.
    /// </summary>
    public sealed class AudioWindow : EditorWindow
    {
        private const string TabStateKey = "Unwind.Audio.Window.Tab";
        private static readonly string[] TabLabels = { "Live", "Music", "Mixer", "Audition" };

        private readonly LiveTab _live = new();
        private readonly MusicTab _music = new();
        private readonly MixerTab _mixer = new();
        private readonly AuditionTab _audition = new();
        private int _tab;
        private AudioPlayer _audioPlayer;
        private MusicPlayer _musicPlayer;

        /// <summary>Opens the window.</summary>
        [MenuItem("Unwind/Audio/Player")]
        public static void Open() => GetWindow<AudioWindow>("Audio").Show();

        private void OnEnable()
        {
            _tab = SessionState.GetInt(TabStateKey, 0);
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.update += RepaintWhilePlaying;
        }

        private void OnDisable()
        {
            SessionState.SetInt(TabStateKey, _tab);
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.update -= RepaintWhilePlaying;
            Forget();
        }

        private void OnGUI()
        {
            _tab = GUILayout.Toolbar(_tab, TabLabels);
            AudioGui.Separator();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode to use this window.", MessageType.Info);
                return;
            }

            if (!TryResolve())
            {
                EditorGUILayout.HelpBox("No audio player is registered in the root container.", MessageType.Warning);
                return;
            }

            switch (_tab)
            {
                case 0: _live.Draw(_audioPlayer); break;
                case 1: _music.Draw(_musicPlayer, _audioPlayer); break;
                case 2: _mixer.Draw(_audioPlayer); break;
                default: _audition.Draw(_audioPlayer); break;
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Forget();
        }

        private void RepaintWhilePlaying()
        {
            if (Application.isPlaying) Repaint();
        }

        private bool TryResolve()
        {
            if (_audioPlayer != null) return true;
            var root = Container.RootContainer;
            if (root == null || !root.HasBinding<IAudioPlayer>()) return false;
            _audioPlayer = root.Resolve<IAudioPlayer>() as AudioPlayer;
            _musicPlayer = root.HasBinding<IMusicPlayer>() ? root.Resolve<IMusicPlayer>() as MusicPlayer : null;
            return _audioPlayer != null;
        }

        private void Forget()
        {
            _audioPlayer = null;
            _musicPlayer = null;
            _mixer.Reset();
            _audition.Reset();
            Repaint();
        }
    }
}
