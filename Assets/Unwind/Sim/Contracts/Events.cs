using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>What a <see cref="SimEvent"/> reports. The comment gives the meaning of its fields.</summary>
    public enum SimEventKind : byte
    {
        /// <summary>No payload.</summary>
        MatchStarted,
        /// <summary>A: round number.</summary>
        RoundStarted,
        /// <summary>Slot: fighter. A: move id.</summary>
        MoveStarted,
        /// <summary>Slot: attacker. Other: victim. A: hit level (0 to 4). B: 1 for a launcher. X: damage dealt. Y: victim health after.</summary>
        Hit,
        /// <summary>Slot: attacker. Other: victim. A: hit level (0 to 4).</summary>
        Blocked,
        /// <summary>Slot: fighter. A: index in the character's audio sheet.</summary>
        Sound,
        /// <summary>Slot: fighter.</summary>
        Landed,
        /// <summary>Slot: winner. A: winner's rounds. B: reason (<see cref="RoundEndReason"/>).</summary>
        RoundEnded,
        /// <summary>Slot: winner. A: rounds of player one. B: rounds of player two.</summary>
        MatchEnded,
    }

    /// <summary>Something that happened in the last step. On the match entity; cleared at the start of each step.</summary>
    [InternalBufferCapacity(16)]
    public struct SimEvent : IBufferElementData
    {
        public SimEventKind Kind;
        public byte Slot;
        public byte Other;
        public int A;
        public int B;
        public float X;
        public float Y;
        // Captured at contact, before a reaction can replace either move.
        public int AttackMove;
        public bool Counter, Parry, Throw;
    }
}
