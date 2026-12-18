using System;
using Unity.Entities;
using Unwind.Content;

namespace Unwind.Sim.Tests.Moves
{
    /// <summary>Move sets for tests: placeholder common moves (pose = slot, looping) and the character moves given.</summary>
    static class TestMoveSets
    {
        public const short First = (short)CommonMove.Count;

        public static BlobAssetReference<MoveSetBlob> Build(Action<MoveSetBuilder> character)
        {
            var set = new MoveSetBuilder();
            for (var slot = (CommonMove)0; slot < CommonMove.Count; slot++)
            {
                var pose = (uint)slot;
                set.Common(slot).Loop(m => m.Pose(pose, 1));
            }
            character(set);
            return set.Build();
        }

        /// <summary>A set whose only character move runs <paramref name="script"/>.</summary>
        public static BlobAssetReference<MoveSetBlob> Script(Action<MoveBuilder> script) =>
            Build(set => script(set.Move(First, "Test", MoveCategory.Normal)));
    }
}
