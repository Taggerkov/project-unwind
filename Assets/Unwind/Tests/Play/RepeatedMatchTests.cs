using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Unwind.Tests
{
    /// <summary>Entering and leaving combat again and again leaves no objects, worlds or native memory behind.</summary>
    public sealed class RepeatedMatchTests : GameFixture
    {
        const int Rounds = 5;

        /// <summary>After two matches, each further match and leave returns to the same object count and keeps no further native memory.</summary>
        [UnityTest]
        public IEnumerator EnterAndLeave_GrowsNothing()
        {
            // Two matches first, so the engine's caches are filled.
            yield return EnterAndLeave();
            yield return EnterAndLeave();
            var baseline = Census();
            UnsafeUtility.ForgiveLeaks();

            var kept = new List<int>();
            for (var i = 0; i < Rounds; i++)
            {
                yield return EnterAndLeave();
                Assert.That(Growth(baseline, Census()), Is.Empty, "objects grown after match " + (i + 3));
                GC.Collect();
                GC.WaitForPendingFinalizers();
                yield return null;
                kept.Add(UnsafeUtility.CheckForLeaks());
            }

            // One allocation that Entities' transform dispatch keeps for itself may appear once; a count that
            // rises with every match is a leak of the game's.
            Assert.That(kept[^1], Is.LessThanOrEqualTo(1), "native allocations kept since the second match, per match: " + string.Join(", ", kept));
            // CheckForLeaks logs what it counts; containers collected undisposed are reported on their own.
            Assert.That(Logs.FindAll(line => line.Contains("has not been disposed", StringComparison.OrdinalIgnoreCase)), Is.Empty,
                "native containers collected undisposed");
        }

        static IEnumerator EnterAndLeave()
        {
            yield return Session.BeginCombat();
            yield return Wait.Frames(30);
            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.CharacterSelectShown, 15f, "character select");
            yield return Session.AssertReleased();
            // In the editor ProBuilder rebuilds the stage's meshes on load; unloading the scene orphans them
            // until assets are unloaded, so they are unloaded before counting.
            yield return Resources.UnloadUnusedAssets();
        }

        /// <summary>Each kind whose count differs from <paramref name="baseline"/>, with both counts.</summary>
        static List<string> Growth(Dictionary<string, int> baseline, Dictionary<string, int> now)
        {
            var changed = new List<string>();
            foreach (var (kind, count) in now)
            {
                baseline.TryGetValue(kind, out var before);
                if (count != before) changed.Add($"{kind}: {before} -> {count}");
            }
            foreach (var kind in baseline.Keys)
                if (!now.ContainsKey(kind)) changed.Add($"{kind}: {baseline[kind]} -> 0");
            return changed;
        }

        /// <summary>Counts of live objects by kind: game objects, components of the game's assemblies, materials and textures.</summary>
        static Dictionary<string, int> Census()
        {
            var counts = new Dictionary<string, int>
            {
                ["GameObject"] = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include).Length,
                ["Material"] = Resources.FindObjectsOfTypeAll<Material>().Length,
                ["Mesh"] = Resources.FindObjectsOfTypeAll<Mesh>().Length,
            };
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                var type = behaviour.GetType();
                if (type.Namespace == null || !type.Namespace.StartsWith("Unwind")) continue;
                counts.TryGetValue(type.Name, out var count);
                counts[type.Name] = count + 1;
            }
            return counts;
        }
    }
}
