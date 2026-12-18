using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Unwind.Data;
using Unwind.Input;
using Unwind.Sim;

namespace Unwind.App
{
    /// <summary>
    /// Builds the simulation of a loaded encounter: pose boxes baked from each fighter's pose sheet, each
    /// character's moves, the world with every system, and the controllers the joined players call for.
    /// Every blob and the world are pushed for release as they are made.
    /// </summary>
    public static class SimulationBuilder
    {
        /// <summary>The world of <paramref name="loaded"/> and the controllers of its fighters, ready to start.</summary>
        /// <param name="loaded">The loaded encounter.</param>
        /// <param name="characters">Content of every character.</param>
        /// <param name="players">The joined players.</param>
        /// <param name="cleanup">Receives the release of every blob and of the world.</param>
        /// <exception cref="InvalidOperationException">A fighter has no pose sheet.</exception>
        public static (SimWorld Sim, SlotControllers Controllers) Build(
            LoadedEncounter loaded, CharacterRegistry characters, PlayerRegistry players, CleanupStack cleanup)
        {
            var content = new[] { characters.Get(loaded.DataP1.combatantCode), characters.Get(loaded.DataP2.combatantCode) };
            BlobAssetReference<ContactSheet> contacts = default;
            // Move definitions are immutable. Mirror fighters share one allocation and one cleanup.
            var first = Own(content[0].BuildMoves(Allocator.Persistent), cleanup);
            var second = loaded.DataP1.combatantCode == loaded.DataP2.combatantCode
                ? first : Own(content[1].BuildMoves(Allocator.Persistent), cleanup);
            var moves = new[] { first, second };

            var sim = new SimWorld(MatchRules.DefaultConfig(Stage(loaded.Spawns), Seed()), content[0].Stats, content[1].Stats);
            cleanup.Push(sim.Dispose);
            SimPipeline.AddAll(sim);
            for (var slot = 0; slot < 2; slot++)
            {
                if (loaded.Data(slot).combatantCode == "Combatant_Redeemer")
                {
                    if (!contacts.IsCreated) contacts = Own(ContactLoader.Load(moves[slot].Value.Moves.Length), cleanup);
                    sim.Entities.AddComponentData(sim.Fighter(slot), new FrameContacts { Value = contacts });
                }
                else sim.Set(sim.Fighter(slot), new PoseBoxes { Value = BakePoses(loaded, slot, cleanup) });
                MoveSetup.Attach(sim, slot, moves[slot]);
            }

            var controllers = new SlotControllers(sim, players, slot => Own(content[slot].BuildCpu(Allocator.Persistent), cleanup));
            var (playerOne, playerTwo) = ControllerRules.Assign(JoinedPlayers(players));
            controllers.Set(0, playerOne);
            controllers.Set(1, playerTwo);
            return (sim, controllers);
        }

        /// <summary>The playfield from the spawn points: the ground is the lower of the two.</summary>
        static StageBounds Stage(CombatantSpawnMarker spawns)
        {
            var p1 = Flat(spawns.SpawnPoint(0).position);
            var p2 = Flat(spawns.SpawnPoint(1).position);
            return StageDefaults.Bounds(math.min(p1.y, p2.y), p1, p2);
        }

        static BlobAssetReference<PoseBoxBlob> BakePoses(LoadedEncounter loaded, int slot, CleanupStack cleanup)
        {
            var sheet = loaded.View(slot).PoseSheet;
            if (!sheet) throw new InvalidOperationException($"The fighter of '{loaded.Data(slot).combatantCode}' has no pose sheet.");
            return Own(PoseBoxBaker.Bake(sheet, Allocator.Persistent), cleanup);
        }

        static BlobAssetReference<T> Own<T>(BlobAssetReference<T> blob, CleanupStack cleanup) where T : unmanaged
        {
            cleanup.Push(blob.Dispose);
            return blob;
        }

        static List<int> JoinedPlayers(PlayerRegistry players)
        {
            var indices = new List<int>(PlayerRegistry.MaxPlayers);
            foreach (var player in players.Players) indices.Add(player.PlayerIndex);
            return indices;
        }

        static float2 Flat(Vector3 position) => new(position.x, position.y);

        static uint Seed() => unchecked((uint)Environment.TickCount);
    }
}
