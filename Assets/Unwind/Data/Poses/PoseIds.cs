using Unwind.Sim;

namespace Unwind.Data
{
    /// <summary>
    /// Global pose ids: collection * 100 + pose. Collections 50 to 54 hold the damage poses and 55 to 59
    /// the block poses, one collection per hit level.
    /// </summary>
    public static class PoseIds
    {
        /// <summary>Poses one collection can address.</summary>
        public const uint PerCollection = 100;

        /// <summary>Collection of the damage poses of hit level one.</summary>
        public const uint DamageCollectionBase = 50;

        /// <summary>Collection of the block poses of hit level one.</summary>
        public const uint BlockCollectionBase = 55;

        /// <summary>Number of hit levels, and so of damage and of block collections.</summary>
        public const uint HitLevelCount = 5;

        /// <summary>Global id of a pose in a collection.</summary>
        public static uint Global(uint collection, uint pose) => collection * PerCollection + pose;

        /// <summary>Collection part of a global id.</summary>
        public static uint Collection(uint id) => id / PerCollection;

        /// <summary>Pose part of a global id.</summary>
        public static uint Local(uint id) => id % PerCollection;

        /// <summary>Global id of a damage pose.</summary>
        public static uint Damage(HitLevel level, uint index = 0) => Global(DamageCollectionBase + (uint)level, index);

        /// <summary>Global id of a block pose.</summary>
        public static uint Block(HitLevel level, uint index = 0) => Global(BlockCollectionBase + (uint)level, index);

        /// <summary>Whether a collection id is one of the damage or block collections.</summary>
        public static bool IsReserved(uint collection) =>
            collection >= DamageCollectionBase && collection < BlockCollectionBase + HitLevelCount;
    }
}
