using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Unwind.App;
using Unwind.Audio;
using Unwind.Input;
using Unwind.Sim;
using Unwind.UI;

namespace Unwind.Tests
{
    /// <summary>The real screens driven by simulated devices: main menu, character and stage select, loading, combat, and quit.</summary>
    public sealed class MenuFlowTests : GameFixture
    {
        const float ScreenSeconds = 10f;

        /// <summary>One keyboard player goes through character and stage select into a match against the CPU.</summary>
        [UnityTest]
        public IEnumerator OnePlayer_ReachesCombatAgainstTheCpu()
        {
            var phases = RecordPhases();
            Keyboard keyboard = null;
            yield return JoinKeyboard(k => keyboard = k);
            var player = Game.Players.Get(0);

            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => Game.CharacterSelectShown, ScreenSeconds, "character select");

            var first = Button("CombatantSelectionButton");
            var second = Button("CombatantSelectionButton (1)");
            yield return Wait.Until(() => Selected(player) == first, ScreenSeconds, "the cursor on the first character");
            yield return Tap(keyboard.dKey);
            yield return Wait.Until(() => Selected(player) == second, ScreenSeconds, "the cursor to move right");
            yield return Tap(keyboard.aKey);
            yield return Wait.Until(() => Selected(player) == first, ScreenSeconds, "the cursor to move back");

            yield return Tap(keyboard.lKey);
            yield return Tap(keyboard.lKey);
            var stage = Button("StageSelectionButton");
            yield return Wait.Until(() => stage.activeInHierarchy && Selected(player) == stage, ScreenSeconds, "stage select");

            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => Game.Dev.InMatch, 30f, "the match");

            Assert.That(phases, Is.EqualTo(new[] { GamePhase.CharacterSelect, GamePhase.Loading, GamePhase.Combat }));
            Assert.That(Game.Dev.ControlOf(0), Is.EqualTo(SlotControl.Of(0)));
            Assert.That(Game.Dev.ControlOf(1), Is.EqualTo(SlotControl.Cpu));
            yield return AssertMatchRuns();
        }

        /// <summary>A keyboard and a gamepad join, each picks their own character, and the match is player against player.</summary>
        [UnityTest]
        public IEnumerator TwoPlayers_ReachVersus()
        {
            Keyboard keyboard = null;
            Gamepad gamepad = null;
            yield return JoinKeyboard(k => keyboard = k);
            yield return JoinGamepad(g => gamepad = g);

            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => Game.CharacterSelectShown, ScreenSeconds, "character select");
            var first = Button("CombatantSelectionButton");
            yield return Wait.Until(() => Selected(Game.Players.Get(0)) == first && Selected(Game.Players.Get(1)) == first,
                ScreenSeconds, "both cursors on the first character");

            yield return Tap(keyboard.lKey);
            yield return Tap(gamepad.buttonSouth);
            var stage = Button("StageSelectionButton");
            yield return Wait.Until(() => stage.activeInHierarchy && Selected(Game.Players.Get(0)) == stage, ScreenSeconds, "stage select by player one");

            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => Game.Dev.InMatch, 30f, "the match");

            Assert.That(Game.Dev.ControlOf(0), Is.EqualTo(SlotControl.Of(0)));
            Assert.That(Game.Dev.ControlOf(1), Is.EqualTo(SlotControl.Of(1)));
            yield return AssertMatchRuns();
        }

        /// <summary>Confirming Quit on the main menu asks the game to close; the request is caught here so the run goes on.</summary>
        [UnityTest]
        public IEnumerator Quit_FromTheMainMenuIsRequested()
        {
            var quits = 0;
            AppQuit.Override = () => quits++;
            Keyboard keyboard = null;
            yield return JoinKeyboard(k => keyboard = k);
            var player = Game.Players.Get(0);
            var quit = Button("QuitButton");

            for (var i = 0; i < 4 && Selected(player) != quit; i++) yield return Tap(keyboard.sKey);
            Assert.That(Selected(player), Is.SameAs(quit), "the cursor on Quit");

            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => quits > 0, ScreenSeconds, "the quit request");
            Assert.That(quits, Is.EqualTo(1));
            Assert.That(Game.Director.Phase, Is.EqualTo(GamePhase.Quitting));
        }

        static IEnumerator AssertMatchRuns()
        {
            var music = (MusicPlayer)Game.Get<IMusicPlayer>();
            var tick = Game.Sim.State.Tick;
            yield return Wait.Until(() => Game.Sim.State.Tick > tick + 10, 5f, "the match to tick");
            Assert.That(Game.Sim.State.Phase, Is.EqualTo(MatchPhase.Fighting));
            Assert.That(Game.Systems.Hud.gameObject.activeInHierarchy, Is.True, "HUD");
            Assert.That(Game.Systems.CharacterSelectCanvas.gameObject.activeInHierarchy, Is.False, "character select");
            yield return Wait.Until(() => music.ActivePlaylist == PlaylistType.Combat, 10f, "the combat playlist");
        }

        static List<GamePhase> RecordPhases()
        {
            var phases = new List<GamePhase>();
            Game.Director.PhaseChanged += () => phases.Add(Game.Director.Phase);
            return phases;
        }

        static GameObject Selected(PlayerLinker player) => player.MultiplayerEventSystem.currentSelectedGameObject;

        static GameObject Button(string name)
        {
            foreach (var canvas in new[] { Game.Systems.MainMenuCanvas, Game.Systems.CharacterSelectCanvas })
            foreach (var transform in canvas.GetComponentsInChildren<Transform>(true))
                if (transform.name == name) return transform.gameObject;
            Assert.Fail($"No '{name}' on the menus.");
            return null;
        }
    }
}
