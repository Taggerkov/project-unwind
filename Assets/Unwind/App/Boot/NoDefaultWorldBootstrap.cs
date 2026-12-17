using Unity.Entities;

namespace Unwind.App
{
    /// <summary>
    /// Keeps Entities from creating its default world in Play mode and in builds: the game steps its own
    /// simulation world by hand and needs no other. Returning true from <see cref="Initialize"/> tells world
    /// initialization that the bootstrap is done. The editor world is not affected.
    /// </summary>
    public sealed class NoDefaultWorldBootstrap : ICustomBootstrap
    {
        /// <summary>Creates no world.</summary>
        public bool Initialize(string defaultWorldName) => true;
    }
}
