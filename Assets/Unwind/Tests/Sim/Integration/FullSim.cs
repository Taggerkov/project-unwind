using System;
using System.Collections.Generic;
using Unity.Entities;
using Unwind.Content;
using Unwind.Sim.Tests.Match;

namespace Unwind.Sim.Tests.Integration
{
    /// <summary>The Redeemer's move set and pose boxes, shared by every world built from them.</summary>
    sealed class RedeemerAssets : IDisposable
    {
        /// <summary>The move set.</summary>
        public readonly BlobAssetReference<MoveSetBlob> Moves = Redeemer.BuildMoves();

        /// <summary>The pose boxes.</summary>
        public readonly BlobAssetReference<PoseBoxBlob> Poses = RedeemerPoses.Bake();

        /// <summary>Disposes the blobs.</summary>
        public void Dispose()
        {
            Moves.Dispose();
            Poses.Dispose();
        }
    }

    /// <summary>
    /// The whole simulation as the game runs it: every system of <see cref="SimPipeline"/>, the default
    /// rules on the default stage, and the Redeemer with its moves and pose boxes in both slots.
    /// </summary>
    sealed class FullSim : IDisposable
    {
        /// <summary>The world.</summary>
        public readonly SimWorld Sim;

        /// <summary>A world ready for <see cref="SimWorld.StartMatch"/>.</summary>
        public FullSim(RedeemerAssets assets) : this(assets.Moves, assets.Poses) { }

        /// <summary>
        /// A world ready for <see cref="SimWorld.StartMatch"/> with the Redeemer's stats, the given move set
        /// and pose boxes in both slots, and the given seed. The caller keeps the blobs.
        /// </summary>
        public FullSim(BlobAssetReference<MoveSetBlob> moves, BlobAssetReference<PoseBoxBlob> poses, uint seed = 1)
        {
            Sim = SimPipeline.AddAll(new SimWorld(MatchRules.DefaultConfig(SimFixtures.Stage(), seed), Redeemer.Stats, Redeemer.Stats));
            for (var slot = 0; slot < 2; slot++)
            {
                MoveSetup.Attach(Sim, slot, moves);
                Sim.Set(Sim.Fighter(slot), new PoseBoxes { Value = poses });
            }
        }

        /// <summary>Sets both controllers and steps once.</summary>
        public void Step(InputCommand p1, InputCommand p2)
        {
            Sim.SetInput(0, p1.Direction, p1.Buttons);
            Sim.SetInput(1, p2.Direction, p2.Buttons);
            Sim.Step();
        }

        /// <summary>
        /// Steps through <paramref name="ticks"/> ticks of a log, from tick <paramref name="from"/> of it,
        /// asking for a new match after each step that ends one.
        /// </summary>
        public void Run(InputLog log, int from, int ticks)
        {
            for (var t = from; t < from + ticks; t++)
            {
                Step(log.At(0, t), log.At(1, t));
                if (Sim.State.Phase == MatchPhase.Over) Sim.StartMatch();
            }
        }

        /// <summary>A component of the fighter in a slot.</summary>
        public T Get<T>(int slot) where T : unmanaged, IComponentData => Sim.Get<T>(Sim.Fighter(slot));

        /// <summary>The events of the last step, copied.</summary>
        public List<SimEvent> Events()
        {
            var events = Sim.Events;
            var copy = new List<SimEvent>(events.Length);
            foreach (var e in events) copy.Add(e);
            return copy;
        }

        /// <summary>Disposes the world.</summary>
        public void Dispose() => Sim.Dispose();
    }
}
