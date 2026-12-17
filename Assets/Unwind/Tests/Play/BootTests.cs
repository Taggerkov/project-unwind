using System.Collections;
using NUnit.Framework;
using Reflex.Core;
using UnityEngine;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Audio;
using Unwind.Input;
using Unwind.Telemetry;
using Unwind.UI;

namespace Unwind.Tests
{
    /// <summary>The game boots from its scene to the main menu, with every service built and the menu music on.</summary>
    public sealed class BootTests : GameFixture
    {
        /// <summary>The composition root has built every service and the global systems instance.</summary>
        [UnityTest]
        public IEnumerator Boot_BuildsTheCompositionRoot()
        {
            Assert.That(Container.RootContainer, Is.Not.Null);
            Assert.That(Game.Get<GameDirector>(), Is.Not.Null);
            Assert.That(Game.Get<TickDriver>(), Is.Not.Null);
            Assert.That(Game.Get<PlayerRegistry>(), Is.Not.Null);
            Assert.That(Game.Get<UIManager>(), Is.Not.Null);
            Assert.That(Game.Get<KerygmaTelemetry>(), Is.Not.Null);
            Assert.That(Game.Get<CombatSessionLoader>(), Is.Not.Null);
            Assert.That(DevControls.Current, Is.SameAs(Game.Get<DevControls>()));
            Assert.That(GameObject.Find(GlobalSystemsPaths.InstanceName), Is.Not.Null, "the global systems instance");
            yield break;
        }

        /// <summary>The main menu is the only screen shown, with no match and nobody joined.</summary>
        [UnityTest]
        public IEnumerator Boot_ShowsTheMainMenuOnly()
        {
            Assert.That(Game.Director.Phase, Is.EqualTo(GamePhase.MainMenu));
            Assert.That(Game.Systems.MainMenuCanvas.gameObject.activeInHierarchy, Is.True, "main menu");
            Assert.That(Game.Systems.CharacterSelectCanvas.gameObject.activeInHierarchy, Is.False, "character select");
            Assert.That(Game.Systems.Hud.gameObject.activeInHierarchy, Is.False, "HUD");
            Assert.That(Game.Director.Session, Is.Null);
            Assert.That(Game.Players.Players, Is.Empty);
            Assert.That(Session.LiveWorlds(), Is.Zero, "simulation worlds");
            yield break;
        }

        /// <summary>The menu playlist is active and a track of it plays.</summary>
        [UnityTest]
        public IEnumerator Boot_StartsTheMenuMusic()
        {
            var music = (MusicPlayer)Game.Get<IMusicPlayer>();
            yield return Wait.Until(() => music.ActivePlaylist == PlaylistType.Menu && music.CurrentTrack, 10f, "the menu playlist");
            yield return Wait.Until(() => music.IsPlaying, 10f, "a menu track to play");
        }

        /// <summary>Booting logs no error or exception and no warning.</summary>
        [UnityTest]
        public IEnumerator Boot_LogsNoErrorOrWarning()
        {
            yield return Wait.Frames(10);
            Assert.That(Logs.FindAll(line => line.StartsWith("Error") || line.StartsWith("Exception") || line.StartsWith("Assert")), Is.Empty);
            Assert.That(Logs.FindAll(line => line.StartsWith("Warning")), Is.Empty);
        }
    }
}
