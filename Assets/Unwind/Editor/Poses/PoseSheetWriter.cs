using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Unwind.Data;
using Pose = Unwind.Data.Pose;

namespace Unwind.Editor.Poses
{
    /// <summary>Reads and writes the poses of a sheet's collections through <see cref="SerializedObject"/>, with Undo, saving the assets.</summary>
    internal static class PoseSheetWriter
    {
        /// <summary>Whether the collection a global id resolves to holds that pose.</summary>
        public static bool Contains(CombatantPoseSheet sheet, uint id)
        {
            var collection = sheet.GetCollection(PoseIds.Collection(id));
            return collection && collection.poses.ContainsKey(PoseIds.Local(id));
        }

        /// <summary>
        /// Adds or replaces poses by global id as one undo step. A collection the sheet lacks is created
        /// first (<see cref="PoseCollectionAssets.Create"/>).
        /// </summary>
        public static void WritePoses(CombatantPoseSheet sheet, IReadOnlyList<(uint Id, Pose Pose)> poses)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Save Poses");
            var group = Undo.GetCurrentGroup();
            foreach (var byCollection in poses.GroupBy(p => PoseIds.Collection(p.Id)))
            {
                var collection = sheet.GetCollection(byCollection.Key);
                if (!collection) collection = PoseCollectionAssets.Create(sheet, byCollection.Key);

                var serialized = new SerializedObject(collection);
                var dictionary = serialized.FindProperty(nameof(CombatantPoseCollection.poses));
                foreach (var (id, pose) in byCollection)
                    SerializedDictionaryProperty.FindOrAddValue(dictionary, PoseIds.Local(id)).boxedValue = pose;
                serialized.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(collection);
            }
            Undo.CollapseUndoOperations(group);
        }

        /// <summary>Stores the sheet's fallback pose and marks it authored.</summary>
        public static void WriteDefault(CombatantPoseSheet sheet, in Pose pose)
        {
            var serialized = new SerializedObject(sheet);
            serialized.FindProperty(PoseSheetFields.DefaultPose).boxedValue = pose;
            serialized.FindProperty(PoseSheetFields.HasDefaultPose).boolValue = true;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(sheet);
        }
    }
}
