using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unwind.Presentation;
using Unwind.UI;
using Object = UnityEngine.Object;

namespace Unwind.App
{
    /// <summary>
    /// The instance of the global systems prefab, kept across scenes, and the scene components the
    /// services are built from (paths in <see cref="GlobalSystemsPaths"/>). Disposing destroys the instance.
    /// </summary>
    public sealed class GlobalSystems : IDisposable
    {
        readonly GameObject _root;

        /// <summary>Instantiates the prefab and finds its components.</summary>
        /// <exception cref="InvalidOperationException">The prefab or a required component is missing.</exception>
        public GlobalSystems()
        {
            var prefab = Resources.Load<GameObject>(GlobalSystemsPaths.Prefab);
            if (!prefab) throw new InvalidOperationException($"No '{GlobalSystemsPaths.Prefab}' prefab in a Resources folder.");
            _root = Object.Instantiate(prefab);
            _root.name = GlobalSystemsPaths.InstanceName;
            Object.DontDestroyOnLoad(_root);

            PlayerInputManager = Require<PlayerInputManager>(_root.transform, "the root");
            MainMenuCanvas = RequireCanvas(GlobalSystemsPaths.MainMenu);
            CharacterSelectCanvas = RequireCanvas(GlobalSystemsPaths.CharacterSelect);
            Hud = Require<CombatHud>(GlobalSystemsPaths.Hud);
            Camera = Require<CombatCamera>(GlobalSystemsPaths.Camera);
            TransitionOverlay = Require<TransitionOverlay>(GlobalSystemsPaths.TransitionOverlay);
            HitboxOverlay = Optional<HitboxOverlay>(GlobalSystemsPaths.HitboxOverlay);
            InputHistoryOverlay = Optional<InputHistoryOverlay>(GlobalSystemsPaths.InputHistoryOverlay);
        }

        /// <summary>Spawns a player for each device that joins.</summary>
        public PlayerInputManager PlayerInputManager { get; }

        /// <summary>Canvas of the title screen.</summary>
        public Canvas MainMenuCanvas { get; }

        /// <summary>Canvas of character and stage select.</summary>
        public Canvas CharacterSelectCanvas { get; }

        /// <summary>The fight overlay.</summary>
        public CombatHud Hud { get; }

        /// <summary>The fight camera.</summary>
        public CombatCamera Camera { get; }

        /// <summary>The fade overlay.</summary>
        public TransitionOverlay TransitionOverlay { get; }

        /// <summary>The hitbox overlay, or null.</summary>
        public HitboxOverlay HitboxOverlay { get; }

        /// <summary>The input history overlay, or null.</summary>
        public InputHistoryOverlay InputHistoryOverlay { get; }

        /// <summary>Destroys the instance.</summary>
        public void Dispose()
        {
            if (_root) Object.Destroy(_root);
        }

        T Require<T>(string path) where T : Component => Require<T>(Find(path), path);

        static T Require<T>(Transform transform, string where) where T : Component =>
            transform && transform.TryGetComponent(out T component)
                ? component
                : throw new InvalidOperationException($"{GlobalSystemsPaths.Prefab}: no {typeof(T).Name} at {where}.");

        Canvas RequireCanvas(string path)
        {
            var holder = Find(path);
            var canvas = holder ? holder.GetComponentInChildren<Canvas>(true) : null;
            return canvas ? canvas : throw new InvalidOperationException($"{GlobalSystemsPaths.Prefab}: no Canvas under {path}.");
        }

        T Optional<T>(string path) where T : Component
        {
            var holder = Find(path);
            if (holder && holder.TryGetComponent(out T component)) return component;
            Debug.LogWarning($"{GlobalSystemsPaths.Prefab}: no {typeof(T).Name} at {path}; it is left out.");
            return null;
        }

        Transform Find(string path) => _root.transform.Find(path);
    }
}
