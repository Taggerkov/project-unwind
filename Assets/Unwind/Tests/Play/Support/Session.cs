using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Entities;
using UnityEngine;
using Unwind.App;
using Unwind.Presentation;
using Unwind.Sim;

namespace Unwind.Tests
{
    /// <summary>Starts matches through the development controls, finds what a match shows, and checks that a finished one left nothing behind.</summary>
    public static class Session
    {
        /// <summary>Name of the simulation's world.</summary>
        public const string WorldName = "Unwind.Sim";

        /// <summary>Starts the first encounter and waits until its match runs.</summary>
        public static IEnumerator BeginCombat()
        {
            Game.Dev.BeginCombat(Encounters.First());
            yield return Wait.Until(() => Game.Dev.InMatch, 30f, "the match to start");
        }

        /// <summary>The view of the fighter in <paramref name="slot"/>: the spawned view standing where the simulation puts it.</summary>
        public static FighterView ViewOf(int slot)
        {
            var sim = Game.Sim;
            var x = sim.Get<Body>(sim.Fighter(slot)).Position.x;
            FighterView best = null;
            foreach (var view in Object.FindObjectsByType<FighterView>(FindObjectsInactive.Exclude))
                if (!best || Mathf.Abs(view.RenderedX - x) < Mathf.Abs(best.RenderedX - x)) best = view;
            return best;
        }

        /// <summary>Live simulation worlds.</summary>
        public static int LiveWorlds()
        {
            var count = 0;
            foreach (var world in World.All)
                if (world.IsCreated && world.Name == WorldName) count++;
            return count;
        }

        /// <summary>Everything a disposed session should have released and that is still there.</summary>
        public static List<string> Leftovers()
        {
            var left = new List<string>();
            if (Game.Director.Session != null) left.Add("the director still holds a session");
            var views = Object.FindObjectsByType<FighterView>(FindObjectsInactive.Include).Length;
            if (views > 0) left.Add($"{views} fighter views");
            if (Game.HasStageScene()) left.Add("the stage scene is loaded");
            if (LiveWorlds() > 0) left.Add($"{LiveWorlds()} simulation worlds");
            if (Game.Systems.Hud.gameObject.activeSelf) left.Add("the HUD is shown");
            return left;
        }

        /// <summary>Waits a few frames for deferred destruction, then fails on any leftover.</summary>
        public static IEnumerator AssertReleased()
        {
            yield return Wait.Frames(3);
            Assert.That(Leftovers(), Is.Empty, "left behind by the session");
        }
    }
}
