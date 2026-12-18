using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Unwind.Audio.Editor
{
    /// <summary>Preloads, plays, stops and unloads an AudioEvent or an AudioSheet entry.</summary>
    internal sealed class AuditionTab
    {
        private readonly HashSet<AudioEvent> _preloaded = new();
        private AudioEvent _event;
        private AudioSheet _sheet;
        private int _sheetIndex;
        private AudioHandle _playing;

        /// <summary>Draws the tab.</summary>
        public void Draw(AudioPlayer audio)
        {
            EditorGUILayout.LabelField("AudioEvent", EditorStyles.boldLabel);
            _event = (AudioEvent)EditorGUILayout.ObjectField("Event", _event, typeof(AudioEvent), false);
            DrawControls(audio, _event);
            AudioGui.Separator();

            EditorGUILayout.LabelField("AudioSheet", EditorStyles.boldLabel);
            _sheet = (AudioSheet)EditorGUILayout.ObjectField("Sheet", _sheet, typeof(AudioSheet), false);
            if (_sheet == null || _sheet.Entries.Count == 0)
            {
                EditorGUILayout.LabelField("Assign a sheet with entries to audition by id.", EditorStyles.centeredGreyMiniLabel);
                return;
            }

            var entries = _sheet.Entries.OrderBy(entry => entry.Key).ToArray();
            var labels = entries.Select(entry => $"{entry.Key}: {(entry.Value != null ? entry.Value.name : "(none)")}").ToArray();
            _sheetIndex = EditorGUILayout.Popup("Entry", Mathf.Clamp(_sheetIndex, 0, entries.Length - 1), labels);
            DrawControls(audio, entries[_sheetIndex].Value);
        }

        /// <summary>Forgets preloads and the playing sound, for when the player goes away.</summary>
        public void Reset()
        {
            _preloaded.Clear();
            _playing = default;
        }

        private void DrawControls(AudioPlayer audio, AudioEvent audioEvent)
        {
            var preloaded = audioEvent != null && _preloaded.Contains(audioEvent);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(audioEvent == null || preloaded))
                if (GUILayout.Button("Preload")) PreloadAsync(audio, audioEvent).Forget();
            using (new EditorGUI.DisabledScope(!preloaded))
                if (GUILayout.Button("Play")) _playing = audio.Play(audioEvent);
            using (new EditorGUI.DisabledScope(!audio.IsPlaying(_playing)))
                if (GUILayout.Button("Stop")) audio.Stop(_playing);
            using (new EditorGUI.DisabledScope(!preloaded))
                if (GUILayout.Button("Unload")) Unload(audio, audioEvent);
            EditorGUILayout.EndHorizontal();
        }

        private async UniTaskVoid PreloadAsync(AudioPlayer audio, AudioEvent audioEvent)
        {
            if (!_preloaded.Add(audioEvent)) return;
            try
            {
                await audio.PreloadAsync(audioEvent);
            }
            catch
            {
                _preloaded.Remove(audioEvent);
                throw;
            }
        }

        private void Unload(AudioPlayer audio, AudioEvent audioEvent)
        {
            if (_preloaded.Remove(audioEvent)) audio.Unload(audioEvent);
        }
    }
}
