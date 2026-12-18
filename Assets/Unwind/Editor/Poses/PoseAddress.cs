using System;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>The pose being edited, as a collection (block) and an index within it.</summary>
    [Serializable]
    internal struct PoseAddress
    {
        /// <summary>Collection id, never negative.</summary>
        public int Block;

        /// <summary>Index within the collection, 0 to 99.</summary>
        public int Offset;

        /// <summary>Global pose id.</summary>
        public readonly uint Id => PoseIds.Global((uint)Block, (uint)Offset);

        /// <summary>Global id of the pose <paramref name="step"/> places away in the same collection, wrapping around.</summary>
        public readonly uint Neighbour(int step)
        {
            const int size = (int)PoseIds.PerCollection;
            return PoseIds.Global((uint)Block, (uint)(((Offset + step) % size + size) % size));
        }
    }
}
