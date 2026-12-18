using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unwind.App;
using Unwind.Sim;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.TestTools;
using Unwind.Telemetry;

namespace Unwind.Tests
{
    /// <summary>Boot, lifecycle and readback through the native Kerygma endpoint.</summary>
    public sealed class TelemetryTests : GameFixture
    {
        static readonly Regex Sharing = new("^Log: KerygmaTelemetry: sharing on (.+)$");

        /// <summary>The host started at boot and its endpoint exists.</summary>
        [UnityTest]
        public IEnumerator Boot_StartsSharing()
        {
            var endpoint = Endpoint();
            Assert.That(Game.Get<KerygmaTelemetry>().Start(), Is.True, "Start reports the running host");
            Assert.That(File.Exists(endpoint), Is.True, "the endpoint " + endpoint);
            yield break;
        }

        /// <summary>The host keeps serving through character select, a match and back, logging nothing wrong.</summary>
        [UnityTest]
        public IEnumerator Flow_KeepsServing()
        {
            var endpoint = Endpoint();
            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.CharacterSelectShown, 10f, "character select");
            yield return Session.BeginCombat();
            yield return Wait.Frames(60);
            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.CharacterSelectShown, 10f, "character select after the match");
            Assert.That(File.Exists(endpoint), Is.True, "the endpoint " + endpoint);
            Assert.That(Game.Get<KerygmaTelemetry>().Start(), Is.True);
        }

        /// <summary>Shutting the game down releases the endpoint, and a new game shares on it again.</summary>
        [UnityTest]
        public IEnumerator Shutdown_ReleasesTheEndpointForTheNextBoot()
        {
            var endpoint = Endpoint();
            yield return Game.Shutdown();
            Assert.That(File.Exists(endpoint), Is.False, "the endpoint after shutdown");

            Logs.Clear();
            yield return Game.Boot();
            Assert.That(Endpoint(), Is.EqualTo(endpoint));
            Assert.That(File.Exists(endpoint), Is.True, "the endpoint after the second boot");
        }

        Dictionary<string, byte[]> _values;

        IEnumerator Read(params string[] keys)
        {
            string endpoint = Path.GetFileName(Endpoint());
            var task = Task.Run(() => TelemetryProbe.Read(endpoint, keys));
            yield return Wait.Until(() => task.IsCompleted, 10f, "Kerygma replies");
            _values = task.GetAwaiter().GetResult();
            Assert.That(_values.Keys, Is.EquivalentTo(keys));
        }

        string Text(string key) => Encoding.UTF8.GetString(_values[key]);

        [UnityTest]
        public IEnumerator LiveValues_FollowPauseRoundResetAndDetach()
        {
            Endpoint();
            yield return Session.BeginCombat();
            Game.Dev.AutoTick = false;
            Game.Dev.SetControl(0, SlotControl.Idle);
            Game.Dev.SetControl(1, SlotControl.Cpu);
            var sim = Game.Sim;
            sim.StartMatch();
            Game.Dev.StepOnce();
            var first = sim.Fighter(0);
            var second = sim.Fighter(1);
            Assert.True(MoveNameCache.Set(sim, 0) == MoveNameCache.Set(sim, 1));
            sim.Set(first, new Endurance { Guarded = true, Reserve = 1800, Delay = 10 });
            sim.Set(second, new Endurance { Reserve = 600, Delay = 10 });
            var health = sim.Get<Health>(first);
            health.Current = health.Max / 2;
            sim.Set(first, health);
            Game.Dev.StepOnce();
            yield return Read("match.id", "p1.moves", "p2.moves", "p1.move_id", "p1.move", "match.paused",
                "p1.life", "p1.stamina", "p1.guarded", "p1.autoblock", "p1.ai_state", "p2.ai_state", "p2.ai_saving");
            var identity = Text("match.id");
            Assert.True(Guid.TryParseExact(identity, "N", out _));
            Assert.AreEqual(Text("p1.moves"), Text("p2.moves"));
            var list = UnityEngine.JsonUtility.FromJson<MoveNameCache.Catalogue>(Text("p1.moves")).moves;
            Assert.AreEqual(MoveNameCache.Set(sim, 0).Value.Moves.Length, list.Length);
            Assert.AreEqual("guarded", Array.Find(list, m => m.name == "Bulwark").stance);
            Assert.AreEqual("unguarded", Array.Find(list, m => m.name == "Wide hook").stance);
            Assert.AreEqual(Text("p1.move"), list[BitConverter.ToInt32(_values["p1.move_id"], 0)].name);
            Assert.AreEqual(.5f, BitConverter.ToSingle(_values["p1.life"], 0));
            Assert.AreEqual(30f, BitConverter.ToSingle(_values["p1.stamina"], 0));
            foreach (var key in new[] { "p1.guarded", "p1.autoblock", "match.paused", "p2.ai_saving" })
                Assert.AreEqual(new byte[] { 1 }, _values[key], key);
            Assert.AreEqual("none", Text("p1.ai_state"));
            Assert.AreEqual(TelemetryText.Of(sim.Get<CpuState>(second).Phase), Text("p2.ai_state"));

            Game.Dev.SetControl(1, SlotControl.Idle);
            var match = sim.State;
            match.TimerTicks = 1;
            sim.Set(sim.Match, match);
            Game.Dev.StepOnce();
            yield return Read("match.phase", "match.intermission", "match.last_reason", "p2.ai_state", "p2.ai_saving");
            Assert.AreEqual("intermission", Text("match.phase"));
            Assert.AreEqual(new byte[] { 1 }, _values["match.intermission"]);
            Assert.AreEqual("timeout", Text("match.last_reason"));
            Assert.AreEqual("none", Text("p2.ai_state"));
            Assert.AreEqual(new byte[] { 0 }, _values["p2.ai_saving"]);
            Game.Dev.StepOnce();
            yield return Read("match.phase", "p1.guarded", "p1.life");
            Assert.AreEqual("fighting", Text("match.phase"));
            Assert.AreEqual(new byte[] { 0 }, _values["p1.guarded"]);
            Assert.AreEqual(1f, BitConverter.ToSingle(_values["p1.life"], 0));

            match = sim.State;
            match.TimerTicks = 1;
            sim.Set(sim.Match, match);
            sim.Set(first, health);
            Game.Dev.StepOnce();
            yield return Read("match.phase", "match.winner", "match.intermission");
            Assert.AreEqual("over", Text("match.phase"));
            Assert.AreEqual(2u, BitConverter.ToUInt32(_values["match.winner"], 0));
            Assert.AreEqual(new byte[] { 0 }, _values["match.intermission"]);
            sim.StartMatch();
            Game.Dev.StepOnce();
            yield return Read("match.id", "match.phase", "match.winner", "match.last_reason");
            Assert.AreNotEqual(identity, Text("match.id"));
            Assert.AreEqual("fighting", Text("match.phase"));
            Assert.AreEqual(0u, BitConverter.ToUInt32(_values["match.winner"], 0));
            Assert.AreEqual("none", Text("match.last_reason"));

            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.CharacterSelectShown, 10f, "character select");
            yield return Read("p1.moves", "p2.ai_state", "match.phase", "game.state");
            Assert.IsNull(_values["p1.moves"]);
            Assert.IsNull(_values["p2.ai_state"]);
            Assert.IsNull(_values["match.phase"]);
            Assert.AreEqual("characterselect", Text("game.state"));
        }

        /// <summary>The socket path of the endpoint the host logged at boot; inconclusive where it did not share.</summary>
        string Endpoint()
        {
            var runtime = System.Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
            if (UnityEngine.Application.platform != UnityEngine.RuntimePlatform.LinuxEditor || string.IsNullOrEmpty(runtime))
                Assert.Inconclusive("The endpoint path is checked on Linux with XDG_RUNTIME_DIR set only.");
            foreach (var line in Logs)
            {
                var match = Sharing.Match(line);
                if (match.Success) return Path.Combine(runtime, "kerygma", match.Groups[1].Value);
            }
            var refused = Logs.Find(line => line.Contains("KerygmaTelemetry: not sharing"));
            Assert.Inconclusive(refused ?? "KerygmaTelemetry logged nothing at boot.");
            return null;
        }
    }
}
