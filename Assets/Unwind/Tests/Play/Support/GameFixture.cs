using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Unwind.App;

namespace Unwind.Tests
{
    /// <summary>
    /// Base of every fixture: each test gets an input system of its own with no devices (simulated ones are
    /// added through <see cref="Input"/>), a freshly booted game on its main menu, and a shutdown afterwards.
    /// An error or exception logged at any point fails the test (the test framework's default).
    /// </summary>
    public abstract class GameFixture
    {
        /// <summary>The isolated input system of the test; adds simulated devices and presses their controls.</summary>
        protected readonly InputTestFixture Input = new();

        /// <summary>Every message logged since the game began to boot, oldest first.</summary>
        protected readonly List<string> Logs = new();

        /// <summary>Isolates input, then boots the game.</summary>
        [UnitySetUp]
        public IEnumerator BootGame()
        {
            Logs.Clear();
            Application.logMessageReceived += Record;
            Input.Setup();
            yield return Game.Boot();
        }

        /// <summary>Shuts the game down, restores input and undoes what a test may have changed globally.</summary>
        [UnityTearDown]
        public IEnumerator ShutDownGame()
        {
            yield return Game.Shutdown();
            Time.captureDeltaTime = 0f;
            AppQuit.Override = null;
            Input.TearDown();
            Application.logMessageReceived -= Record;
        }

        /// <summary>Presses <paramref name="button"/> for <paramref name="frames"/> frames, releases it and lets a frame pass.</summary>
        protected IEnumerator Tap(ButtonControl button, int frames = 2)
        {
            Input.Press(button);
            yield return Wait.Frames(frames);
            Input.Release(button);
            yield return Wait.Frames(2);
        }

        /// <summary>Adds a keyboard and joins with it as the next player.</summary>
        protected IEnumerator JoinKeyboard(System.Action<Keyboard> joined)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var count = Game.Players.Players.Count;
            yield return Tap(keyboard.lKey);
            yield return Wait.Until(() => Game.Players.Players.Count == count + 1, 5f, "the keyboard player to join");
            joined(keyboard);
        }

        /// <summary>Adds a gamepad and joins with it as the next player.</summary>
        protected IEnumerator JoinGamepad(System.Action<Gamepad> joined)
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();
            var count = Game.Players.Players.Count;
            yield return Tap(gamepad.buttonSouth);
            yield return Wait.Until(() => Game.Players.Players.Count == count + 1, 5f, "the gamepad player to join");
            joined(gamepad);
        }

        void Record(string message, string stackTrace, LogType type) => Logs.Add($"{type}: {message}");
    }
}
