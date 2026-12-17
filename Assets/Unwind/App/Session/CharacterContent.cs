using System;
using Unity.Collections;
using Unity.Entities;
using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>What the simulation needs of one character: its stats, its move set and its CPU data.</summary>
    /// <param name="Stats">The character's tunables.</param>
    /// <param name="BuildMoves">Builds the move set; the caller owns the blob.</param>
    /// <param name="BuildCpu">Builds the CPU data; the caller owns the blob.</param>
    public sealed record CharacterContent(
        CharacterStats Stats,
        Func<Allocator, BlobAssetReference<MoveSetBlob>> BuildMoves,
        Func<Allocator, BlobAssetReference<CpuBlob>> BuildCpu);
}
