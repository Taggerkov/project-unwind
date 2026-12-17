using UnityEditor;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>The serialized fields of a <see cref="CombatantPoseSheet"/>, which has no authoring methods of its own.</summary>
    internal static class PoseSheetFields
    {
        /// <summary>The fallback pose.</summary>
        public const string DefaultPose = "_defaultPose";

        /// <summary>Whether the fallback pose was authored.</summary>
        public const string HasDefaultPose = "_hasDefaultPose";

        private const string StandardCollections = "_poses";

        /// <summary>The object reference property a collection id is registered in: a damage or block slot, or a standard entry.</summary>
        public static SerializedProperty CollectionSlot(SerializedObject sheet, uint collectionId)
        {
            return ReservedSlot.TryGet(collectionId, out var slot)
                ? sheet.FindProperty($"_level{slot.Level}{(slot.IsBlock ? "Block" : "Damage")}Poses")
                : SerializedDictionaryProperty.FindOrAddValue(sheet.FindProperty(StandardCollections), collectionId);
        }
    }
}
