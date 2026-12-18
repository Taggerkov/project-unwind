using System.IO;
using UnityEditor;
using UnityEngine;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>Creates the collection asset of a sheet that lacks one and registers it under its id.</summary>
    internal static class PoseCollectionAssets
    {
        /// <summary>
        /// Creates <c>Poses/&lt;first id&gt;/PoseCollection_&lt;first&gt;-&lt;last&gt;.asset</c> next to the sheet and
        /// registers it: in the damage or block slot for a reserved id, in the standard collections otherwise.
        /// </summary>
        public static CombatantPoseCollection Create(CombatantPoseSheet sheet, uint collectionId)
        {
            var first = PoseIds.Global(collectionId, 0).ToString("D3");
            var last = PoseIds.Global(collectionId, PoseIds.PerCollection - 1).ToString("D3");
            var sheetFolder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(sheet))!.Replace('\\', '/');
            var folder = EnsureFolder(EnsureFolder(sheetFolder, "Poses"), first);

            var collection = ScriptableObject.CreateInstance<CombatantPoseCollection>();
            AssetDatabase.CreateAsset(collection, $"{folder}/PoseCollection_{first}-{last}.asset");

            var serialized = new SerializedObject(sheet);
            PoseSheetFields.CollectionSlot(serialized, collectionId).objectReferenceValue = collection;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(sheet);
            return collection;
        }

        private static string EnsureFolder(string parent, string name)
        {
            var path = $"{parent}/{name}";
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
            return path;
        }
    }
}
