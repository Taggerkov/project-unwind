using Unwind.Data;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>A pose in a move script: a fixed global id, a damage or block pose of the pending stun's level, or the stun's override.</summary>
    public readonly struct PoseRef
    {
        /// <summary>Where the pose comes from.</summary>
        public readonly PoseSource Source;
        /// <summary>Global id; for by-level poses, the id at hit level one.</summary>
        public readonly uint Id;

        PoseRef(PoseSource source, uint id)
        {
            Source = source;
            Id = id;
        }

        /// <summary>A fixed global pose id.</summary>
        public static implicit operator PoseRef(uint id) => new PoseRef(PoseSource.Fixed, id);

        /// <summary>Damage pose <paramref name="index"/> of the pending stun's hit level.</summary>
        public static PoseRef Damage(uint index = 0) => new PoseRef(PoseSource.ByHitLevel, PoseIds.Damage(HitLevel.One, index));

        /// <summary>Block pose <paramref name="index"/> of the pending stun's hit level.</summary>
        public static PoseRef Block(uint index = 0) => new PoseRef(PoseSource.ByHitLevel, PoseIds.Block(HitLevel.One, index));

        /// <summary>The pose override carried by the pending stun.</summary>
        public static PoseRef StunOverride => new PoseRef(PoseSource.StunOverride, 0);
    }
}
