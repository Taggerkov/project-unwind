using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Unwind.Audio.Editor
{
    /// <summary>Category volumes with mute and solo.</summary>
    internal sealed class MixerTab
    {
        private static readonly AudioCategory[] Categories = (AudioCategory[])Enum.GetValues(typeof(AudioCategory));
        private readonly Dictionary<AudioCategory, float> _mutedLevels = new();

        /// <summary>Draws the tab.</summary>
        public void Draw(AudioPlayer audio)
        {
            foreach (var category in Categories) DrawRow(audio, category);
            AudioGui.Separator();
            if (GUILayout.Button("Reset all to 1")) ResetAll(audio);
        }

        /// <summary>Forgets mute state, for when the player goes away.</summary>
        public void Reset() => _mutedLevels.Clear();

        private void DrawRow(AudioPlayer audio, AudioCategory category)
        {
            var muted = _mutedLevels.ContainsKey(category);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(muted))
                if (AudioGui.Slider(category.ToString(), audio.GetCategoryVolume(category), 2f, out var level))
                    audio.SetCategoryVolume(category, level);

            var mute = GUILayout.Toggle(muted, "M", EditorStyles.miniButton, GUILayout.Width(24));
            if (mute != muted) SetMuted(audio, category, mute);
            if (GUILayout.Button("Solo", EditorStyles.miniButton, GUILayout.Width(44))) Solo(audio, category);
            EditorGUILayout.EndHorizontal();
        }

        private void SetMuted(AudioPlayer audio, AudioCategory category, bool mute)
        {
            if (mute && !_mutedLevels.ContainsKey(category))
            {
                _mutedLevels[category] = audio.GetCategoryVolume(category);
                audio.SetCategoryVolume(category, 0f);
            }
            else if (!mute && _mutedLevels.Remove(category, out var previous))
            {
                audio.SetCategoryVolume(category, previous);
            }
        }

        private void Solo(AudioPlayer audio, AudioCategory soloed)
        {
            foreach (var category in Categories) SetMuted(audio, category, category != soloed);
        }

        private void ResetAll(AudioPlayer audio)
        {
            _mutedLevels.Clear();
            foreach (var category in Categories) audio.SetCategoryVolume(category, 1f);
        }
    }
}
