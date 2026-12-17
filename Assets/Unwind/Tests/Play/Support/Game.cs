using System.Collections;
using System.Reflection;
using Reflex.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unwind.App;
using Unwind.Input;
using Unwind.Sim;

namespace Unwind.Tests
{
    /// <summary>
    /// The game under test: boots it from its scene as a player would, reaches its services through the root
    /// container, and shuts it down so the next test boots a fresh one.
    /// </summary>
    public static class Game
    {
        /// <summary>The scene the game starts from.</summary>
        public const string SceneName = "Game";

        const float BootSeconds = 30f;
        const float ShutdownSeconds = 15f;

        /// <summary>A service of the running game.</summary>
        public static T Get<T>() => Container.RootContainer.Resolve<T>();

        /// <summary>The flow of the running game.</summary>
        public static GameDirector Director => Get<GameDirector>();

        /// <summary>The development controls of the running game.</summary>
        public static DevControls Dev => DevControls.Current;

        /// <summary>The global systems of the running game: canvases, HUD, camera and overlays.</summary>
        public static GlobalSystems Systems => Get<GlobalSystems>();

        /// <summary>The joined players.</summary>
        public static PlayerRegistry Players => Get<PlayerRegistry>();

        /// <summary>The running match's simulation; null outside loading and combat.</summary>
        public static SimWorld Sim => Director.Session?.Sim;

        /// <summary>True once no fade runs: the fade canvas is hidden when the screen is clear.</summary>
        public static bool Settled => !Systems.TransitionOverlay.transform.parent.gameObject.activeSelf;

        /// <summary>True when the main menu is the screen shown and has faded in, so players arriving now land on it.</summary>
        public static bool MainMenuShown =>
            Container.RootContainer != null && Director.Phase == GamePhase.MainMenu && Systems.MainMenuCanvas.gameObject.activeInHierarchy && Settled;

        /// <summary>True when character select is the screen shown and has faded in.</summary>
        public static bool CharacterSelectShown =>
            Director.Phase == GamePhase.CharacterSelect && Systems.CharacterSelectCanvas.gameObject.activeInHierarchy && Settled;

        /// <summary>Loads the game's scene, which builds the composition root, and waits for the main menu.</summary>
        public static IEnumerator Boot()
        {
            SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
            yield return Wait.Until(() => MainMenuShown, BootSeconds, "the main menu after boot");
        }

        /// <summary>
        /// Disposes the composition root as quitting does, waits for the session to be released, and leaves an
        /// empty scene. Players spawned by joins are destroyed with the game's scene.
        /// </summary>
        public static IEnumerator Shutdown()
        {
            var root = Container.RootContainer;
            if (root != null)
            {
                root.Dispose();
                RootSetter.Invoke(null, new object[] { null });
            }
            yield return Wait.Until(() => SceneManager.sceneCount == 1 || !HasStageScene(), ShutdownSeconds, "the stage scene to unload");

            var empty = SceneManager.CreateScene("Empty " + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            for (var i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;
        }

        /// <summary>True while a scene other than the game's and the empty one is loaded.</summary>
        public static bool HasStageScene()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.name != SceneName && !scene.name.StartsWith("Empty")) return true;
            }
            return false;
        }

        /// <summary>Reflex keeps the root container behind an internal setter; clearing it lets the next scene load build a new game.</summary>
        static readonly MethodInfo RootSetter =
            typeof(Container).GetProperty(nameof(Container.RootContainer), BindingFlags.Public | BindingFlags.Static).GetSetMethod(true);
    }
}
