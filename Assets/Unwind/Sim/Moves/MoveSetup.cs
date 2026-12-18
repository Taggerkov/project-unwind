using Unity.Entities;

namespace Unwind.Sim
{
    /// <summary>Gives a fighter its moves. Setup time only: it adds components.</summary>
    public static class MoveSetup
    {
        /// <summary>Adds the move set and the interpreter's bookkeeping to the fighter in <paramref name="slot"/>. The caller keeps ownership of the blob.</summary>
        public static void Attach(SimWorld sim, int slot, BlobAssetReference<MoveSetBlob> moves)
        {
            var fighter = sim.Fighter(slot);
            sim.Entities.AddComponentData(fighter, new MoveSet { Value = moves });
            sim.Entities.AddComponentData(fighter, MoveRuntime.Begin(Direction.Neutral, Direction.Neutral, Buttons.None));
        }
    }
}
