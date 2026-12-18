using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Unwind.App;

namespace Unwind.Tests
{
    /// <summary>Leaving a match or a load before its end releases everything the session took.</summary>
    public sealed class LeaveMatchTests : GameFixture
    {
        /// <summary>Begin Character Select during combat ends the match, releases the session and shows character select.</summary>
        [UnityTest]
        public IEnumerator BeginCharacterSelect_DuringCombat_ReleasesTheSession()
        {
            yield return Session.BeginCombat();
            yield return Wait.Frames(30);

            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.CharacterSelectShown, 15f, "character select");
            yield return Session.AssertReleased();

            yield return Session.BeginCombat();
        }

        /// <summary>A request for character select while loading is ignored (the flow has no cancel there): the match starts, and leaves cleanly.</summary>
        [UnityTest]
        public IEnumerator BeginCharacterSelect_DuringLoading_IsIgnored()
        {
            Game.Dev.BeginCombat(Encounters.First());
            yield return Wait.Until(() => Game.Director.Phase == GamePhase.Loading, 5f, "loading");
            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.Dev.InMatch, 30f, "the match");
            yield return Wait.Frames(10);
            Assert.That(Game.Director.Phase, Is.EqualTo(GamePhase.Combat));

            Game.Dev.BeginCharacterSelect();
            yield return Wait.Until(() => Game.CharacterSelectShown, 15f, "character select");
            yield return Session.AssertReleased();
        }

        /// <summary>A load that fails returns to the main menu and releases what it had loaded.</summary>
        [UnityTest]
        public IEnumerator FailedLoad_ReturnsToTheMainMenu()
        {
            LogAssert.ignoreFailingMessages = true;
            try
            {
                Game.Dev.BeginCombat(Encounters.WithMissingStage());
                yield return Wait.Until(() => Game.Director.Phase == GamePhase.Loading, 5f, "loading");
                yield return Wait.Until(() => Game.MainMenuShown, 30f, "the main menu after the failed load");
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
            }
            Assert.That(Logs.Exists(line => line.StartsWith("Exception") && line.Contains("0123456789abcdef0123456789abcdef")), Is.True, "the failure is logged");
            yield return Session.AssertReleased();
            yield return Session.BeginCombat();
        }

        /// <summary>Shutting the game down while a session loads cancels the load and releases what it had taken.</summary>
        [UnityTest]
        public IEnumerator Shutdown_DuringLoading_ReleasesTheLoad()
        {
            Game.Dev.BeginCombat(Encounters.First());
            yield return Wait.Until(() => Game.Director.Phase == GamePhase.Loading, 5f, "loading");
            yield return Wait.Frames(2);

            yield return Game.Shutdown();
            yield return Wait.Seconds(2f);
            Assert.That(Game.HasStageScene(), Is.False, "the stage scene");
            Assert.That(Object.FindObjectsByType<Unwind.Presentation.FighterView>(FindObjectsInactive.Include), Is.Empty, "fighter views");
            Assert.That(Session.LiveWorlds(), Is.Zero, "simulation worlds");
        }
    }
}
