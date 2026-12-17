using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>The Pose Baker tab: picks an imported model asset and one of its clips, and bakes the clip into a block.</summary>
    [Serializable]
    internal sealed class BakeTab
    {
        private const string PreviewClipPrefix = "__preview__";

        [SerializeField] private GameObject _modelAsset;
        [SerializeField] private AnimationClip _clip;
        [NonSerialized] private List<AnimationClip> _clips;

        /// <summary>Draws the tab; bakes into <paramref name="block"/> when asked.</summary>
        public void Draw(CombatantPoseSheet sheet, PoseRig rig, uint block)
        {
            EditorGUILayout.LabelField("Pose Baker", EditorStyles.boldLabel);
            if (!DrawSource()) return;
            if (!rig.CanSample)
            {
                EditorGUILayout.HelpBox("Assign the animated model to bake.", MessageType.Info);
                return;
            }

            var frameCount = ClipBaker.FrameCount(_clip);
            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(Summary(block, frameCount), MessageType.None);
            if (Enumerable.Range(0, frameCount).Any(frame => PoseSheetWriter.Contains(sheet, ClipBaker.IdOfFrame(block, frame))))
                EditorGUILayout.HelpBox("One or more IDs in this range already exist and will be overwritten.", MessageType.Warning);
            EditorGUILayout.Space(4);

            if (!GUILayout.Button($"Bake  {frameCount} frames  →  Block {block}", GUILayout.Height(28))) return;
            try
            {
                ClipBaker.Bake(sheet, rig, _clip, block);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>The model field and the clip navigator; returns whether a clip is chosen.</summary>
        private bool DrawSource()
        {
            var clips = Clips();
            if (_modelAsset) EditorGUILayout.HelpBox($"Selected FBX: '{_modelAsset.name}' with {clips.Count} clip(s) found.", MessageType.Info);

            var picked = (GameObject)EditorGUILayout.ObjectField("FBX Asset", _modelAsset, typeof(GameObject), false);
            if (picked != _modelAsset)
            {
                _modelAsset = picked;
                _clips = null;
                clips = Clips();
                _clip = clips.Count > 0 ? clips[0] : null;
            }
            if (clips.Count > 0) DrawClipNavigator(clips);
            return _clip;
        }

        private void DrawClipNavigator(List<AnimationClip> clips)
        {
            var index = Mathf.Clamp(clips.IndexOf(_clip), 0, clips.Count - 1);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("<", GUILayout.Width(28), GUILayout.Height(28))) index = (index - 1 + clips.Count) % clips.Count;
                EditorGUILayout.ObjectField("Clip to Bake", _clip, typeof(AnimationClip), false);
                if (GUILayout.Button(">", GUILayout.Width(28), GUILayout.Height(28))) index = (index + 1) % clips.Count;
            }
            _clip = clips[index];
        }

        private string Summary(uint block, int frameCount)
        {
            var blocks = (frameCount + (int)PoseIds.PerCollection - 1) / (int)PoseIds.PerCollection;
            return $"Clip: {_clip.name}\n" +
                   $"Frames to bake: {frameCount}  (frames 0 to {frameCount - 1})\n" +
                   $"IDs written: {ClipBaker.IdOfFrame(block, 0)} to {ClipBaker.IdOfFrame(block, frameCount - 1)}" +
                   (blocks > 1 ? $"  (spans {blocks} blocks)" : "");
        }

        /// <summary>The clips inside the model asset, without the importer's preview clips; read once per model.</summary>
        private List<AnimationClip> Clips() => _clips ??= _modelAsset
            ? AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(_modelAsset))
                .OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith(PreviewClipPrefix, StringComparison.Ordinal))
                .ToList()
            : new List<AnimationClip>();
    }
}
