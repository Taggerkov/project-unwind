using System;

namespace Unwind.Audio
{
    /// <summary>Chooses the track that follows another.</summary>
    internal static class PlaylistOrder
    {
        /// <summary>
        /// Returns the index after <paramref name="current"/>: the next one in order, or with
        /// <paramref name="shuffle"/> a uniformly drawn index other than <paramref name="current"/>.
        /// </summary>
        public static int Next(int current, int count, bool shuffle, Random random)
        {
            if (!shuffle || count < 2) return (current + 1) % count;
            var drawn = random.Next(count - 1);
            return drawn >= current ? drawn + 1 : drawn;
        }
    }
}
