namespace Unwind.Sim
{
    /// <summary>Stable hashes of move names, for finding a move in a <see cref="MoveSetBlob"/> without strings.</summary>
    public static class MoveNames
    {
        /// <summary>32-bit FNV-1a over the UTF-16 code units of the name.</summary>
        public static uint Hash(string name)
        {
            var hash = 2166136261u;
            foreach (var c in name) hash = (hash ^ c) * 16777619u;
            return hash;
        }
    }
}
