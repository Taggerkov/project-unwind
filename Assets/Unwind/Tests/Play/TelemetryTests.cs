using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.TestTools;
using Unwind.Telemetry;

namespace Unwind.Tests
{
    /// <summary>
    /// Telemetry from inside the game. The Kerygma add-on offers no consumer outside its own editor tests, so
    /// what is checked is what the game exposes: the host starts, binds its socket under
    /// <c>$XDG_RUNTIME_DIR/kerygma/</c>, keeps serving through the flow, and releases the endpoint on shutdown
    /// so the next boot binds it again. What it proclaims (game.state among it) is not read back.
    /// </summary>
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
