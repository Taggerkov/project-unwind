using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>A character's CPU data: its personality, the moves it attacks with and its answers to opponent moves.</summary>
    public struct CpuBlob
    {
        /// <summary>Tunables.</summary>
        public CpuPersonality Personality;
        /// <summary>Moves the CPU may start. A fighter's cooldowns are indexed like this array.</summary>
        public BlobArray<CpuMoveHint> Moves;
        /// <summary>Answers to opponent moves.</summary>
        public BlobArray<CpuDefenceHint> Defences;

        /// <summary>Index of the first move hint for <paramref name="moveId"/>, or -1.</summary>
        public int IndexOfMove(short moveId)
        {
            for (var i = 0; i < Moves.Length; i++)
                if (Moves[i].MoveId == moveId) return i;
            return -1;
        }

        /// <summary>
        /// Index of the highest-priority defence hint naming <paramref name="opponentMoveId"/>; without one, the
        /// highest-priority hint for <see cref="CpuDefenceHint.AnyMove"/>; -1 when neither exists.
        /// </summary>
        public int IndexOfDefence(int opponentMoveId)
        {
            int best = -1, anyMove = -1;
            for (var i = 0; i < Defences.Length; i++)
            {
                ref var hint = ref Defences[i];
                if (hint.OpponentMoveId == CpuDefenceHint.AnyMove)
                {
                    if (anyMove < 0 || hint.Priority > Defences[anyMove].Priority) anyMove = i;
                }
                else if (hint.OpponentMoveId == opponentMoveId && (best < 0 || hint.Priority > Defences[best].Priority))
                    best = i;
            }
            return best >= 0 ? best : anyMove;
        }
    }

    /// <summary>A fighter's CPU data.</summary>
    public struct CpuProfile : IComponentData
    {
        /// <summary>The blob; owned by whoever built it.</summary>
        public BlobAssetReference<CpuBlob> Value;
    }
}
