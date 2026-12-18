using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>Which damage or block slot of a sheet a reserved collection id names.</summary>
    internal readonly record struct ReservedSlot(bool IsBlock, uint Level)
    {
        /// <summary>The slot of a reserved collection id; false for a standard id.</summary>
        public static bool TryGet(uint collectionId, out ReservedSlot slot)
        {
            slot = default;
            if (!PoseIds.IsReserved(collectionId)) return false;
            var isBlock = collectionId >= PoseIds.BlockCollectionBase;
            slot = new ReservedSlot(isBlock, collectionId - (isBlock ? PoseIds.BlockCollectionBase : PoseIds.DamageCollectionBase) + 1);
            return true;
        }
    }
}
