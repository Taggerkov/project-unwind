using System;
using UnityEditor;
using UnityEngine;
using Unwind.Data;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;
using Pose = Unwind.Data.Pose;

namespace Unwind.Editor.Poses
{
    /// <summary>Samples every frame of an animation clip on the rig and saves each frame as a pose, keeping existing boxes.</summary>
    internal static class ClipBaker
    {
        /// <summary>Frames sampled from a clip, both ends included.</summary>
        public static int FrameCount(AnimationClip clip) => Mathf.RoundToInt(clip.length * clip.frameRate) + 1;

        /// <summary>Global id frame <paramref name="frame"/> is saved under, counting on from the block's first id.</summary>
        public static uint IdOfFrame(uint block, int frame) => PoseIds.Global(block, 0) + (uint)frame;

        /// <summary>
        /// Bakes the clip into consecutive ids from the block's first id on, then puts the rig back in the
        /// sheet's default pose, or in the pose it had before when the sheet has none.
        /// </summary>
        public static void Bake(CombatantPoseSheet sheet, PoseRig rig, AnimationClip clip, uint block)
        {
            var restore = sheet.HasDefaultPose ? sheet.DefaultPose : new Pose { Bones = rig.CaptureBones() };
            var frames = Sample(rig, clip, restore);
            var poses = new (uint Id, Pose Pose)[frames.Length];
            for (var frame = 0; frame < frames.Length; frame++)
            {
                var id = IdOfFrame(block, frame);
                var existing = sheet.TryGetPose(id, out var found) ? found : default;
                poses[frame] = (id, new Pose
                {
                    Bones = frames[frame],
                    Hurtboxes = existing.Hurtboxes ?? Array.Empty<AuthoredBox>(),
                    Hitboxes = existing.Hitboxes ?? Array.Empty<AuthoredBox>(),
                });
            }
            PoseSheetWriter.WritePoses(sheet, poses);
            Debug.Log($"[PoseEditor] Baked {frames.Length} frames from '{clip.name}' into '{sheet.name}', starting at block {block}.");
        }

        private static BoneData[][] Sample(PoseRig rig, AnimationClip clip, Pose restore)
        {
            var frames = new BoneData[FrameCount(clip)][];
            AnimationMode.StartAnimationMode();
            try
            {
                for (var frame = 0; frame < frames.Length; frame++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(rig.Model, clip, frame / clip.frameRate);
                    AnimationMode.EndSampling();
                    frames[frame] = rig.CaptureBones();
                }
            }
            finally
            {
                AnimationMode.StopAnimationMode();
                rig.Apply(restore);
                SceneView.RepaintAll();
            }
            return frames;
        }
    }
}
