using System;
using UnityEditor;
using UnityEngine;

namespace Unwind.Audio.Editor
{
    /// <summary>Pool status and the playing sounds, each with volume, progress, stop and fade-out.</summary>
    internal sealed class LiveTab
    {
        private const float FadeOutSeconds = 1f;
        private string _search = string.Empty;
        private Vector2 _scroll;

        /// <summary>Draws the tab.</summary>
        public void Draw(AudioPlayer audio)
        {
            EditorGUILayout.LabelField("Sources", $"{audio.VoiceCount} created, {audio.PoolSize} configured");
            EditorGUILayout.LabelField("Loaded clips", audio.LoadedClipCount.ToString());
            if (audio.VoiceCount > audio.PoolSize)
                EditorGUILayout.HelpBox("The source pool grew past its configured size. Raise AudioSettings.poolSize.",
                    MessageType.Warning);
            AudioGui.Separator();

            _search = EditorGUILayout.TextField("Search", _search);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            var shown = 0;
            for (var i = 0; i < audio.VoiceCount; i++)
            {
                if (!audio.TryGetVoice(i, out var voice) || !Matches(voice)) continue;
                DrawVoice(audio, voice);
                AudioGui.Separator();
                shown++;
            }
            if (shown == 0) EditorGUILayout.LabelField("No matching sounds.", EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.EndScrollView();
        }

        private bool Matches(VoiceInfo voice) =>
            _search.Length == 0 || voice.Event.name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;

        private static void DrawVoice(AudioPlayer audio, VoiceInfo voice)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(voice.Event.name, EditorStyles.boldLabel);
            var category = voice.Event.Loop ? $"{voice.Event.Category} (loop)" : voice.Event.Category.ToString();
            EditorGUILayout.LabelField(category, EditorStyles.miniLabel, GUILayout.Width(110));
            EditorGUILayout.EndHorizontal();

            if (AudioGui.Slider("Volume", voice.Volume, 2f, out var volume)) audio.FadeTo(voice.Handle, volume, 0f);
            if (!voice.Event.Loop && voice.Length > 0f)
            {
                var rect = EditorGUILayout.GetControlRect(false, 14);
                EditorGUI.ProgressBar(rect, Mathf.Clamp01(voice.Time / voice.Length), $"{voice.Time:0.0} / {voice.Length:0.0} s");
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Stop", EditorStyles.miniButton)) audio.Stop(voice.Handle);
            if (GUILayout.Button("Fade out", EditorStyles.miniButton)) audio.Stop(voice.Handle, FadeOutSeconds);
            EditorGUILayout.EndHorizontal();
        }
    }
}
