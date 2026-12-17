using Unity.Collections;
using Unity.Entities;
using Unwind.Sim;

namespace Unwind.Content
{
    /// <summary>The Redeemer: move ids, stats and the move set.</summary>
    public static partial class Redeemer
    {
        /// <summary>5AtkP, standing Light.</summary>
        public const short LightPunch = (short)CommonMove.Count;
        /// <summary>66 forward run.</summary>
        public const short ForwardRun = LightPunch + 1;
        /// <summary>214L, first rekka hit.</summary>
        public const short Rekka1 = LightPunch + 2;
        /// <summary>Second rekka hit, follow-up of the first.</summary>
        public const short Rekka2 = LightPunch + 3;
        /// <summary>Third rekka hit, a launcher.</summary>
        public const short Rekka3 = LightPunch + 4;
        /// <summary>44 back dash.</summary>
        public const short BackDash = LightPunch + 5;
        /// <summary>44 back dash.</summary>
        public const short AirBackDash = LightPunch + 6;
        /// <summary>66 in the air.</summary>
        public const short AirForwardDash = LightPunch + 7;

        /// <summary>Pose shown where the character has no pose authored yet.</summary>
        const uint Placeholder = 999;

        /// <summary>Builds the move set. The caller owns the blob and disposes of it.</summary>
        public static BlobAssetReference<MoveSetBlob> BuildMoves(Allocator allocator = Allocator.Persistent)
        {
            var set = new MoveSetBuilder();
            DefineCommonMoves(set);
            DefineMoves(set);
            return set.Build(allocator);
        }
    }
}
