using System;
using Unity.Collections;
using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Builds a <see cref="CpuBlob"/>. Load time only.</summary>
    public static class CpuBlobBuilder
    {
        /// <summary>A blob holding the given data. The caller owns it and disposes of it.</summary>
        public static BlobAssetReference<CpuBlob> Build(
            in CpuPersonality personality, ReadOnlySpan<CpuMoveHint> moves, ReadOnlySpan<CpuDefenceHint> defences,
            Allocator allocator = Allocator.Persistent)
        {
            using var builder = new BlobBuilder(Allocator.Temp);
            ref var root = ref builder.ConstructRoot<CpuBlob>();
            root.Personality = personality;
            var moveArray = builder.Allocate(ref root.Moves, moves.Length);
            for (var i = 0; i < moves.Length; i++) moveArray[i] = moves[i];
            var defenceArray = builder.Allocate(ref root.Defences, defences.Length);
            for (var i = 0; i < defences.Length; i++) defenceArray[i] = defences[i];
            return builder.CreateBlobAssetReference<CpuBlob>(allocator);
        }
    }
}
