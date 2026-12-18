using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Unwind.Input;

namespace Unwind.UI
{
    /// <summary>
    /// A player on a menu screen: reports their navigation and submits until disposed. A navigation is
    /// reported once the event system has moved the selection, with the element left and the element reached.
    /// </summary>
    internal sealed class MenuPlayer : IDisposable
    {
        private const string NavigateAction = "Navigate";
        private const string SubmitAction = "Submit";

        private readonly Action<MenuPlayer, Selectable, Selectable> _navigated;
        private readonly Action<MenuPlayer, Selectable> _submitted;
        private readonly InputAction _navigate;
        private readonly InputAction _submit;
        private readonly CancellationTokenSource _lifetime = new();

        /// <summary>Listens to the player's menu actions until <see cref="Dispose"/>.</summary>
        /// <param name="linker">The player.</param>
        /// <param name="navigated">Called with the player, the element left (or null) and the element reached.</param>
        /// <param name="submitted">Called with the player and the element confirmed.</param>
        public MenuPlayer(PlayerLinker linker, Action<MenuPlayer, Selectable, Selectable> navigated,
            Action<MenuPlayer, Selectable> submitted)
        {
            Linker = linker;
            _navigated = navigated;
            _submitted = submitted;

            _navigate = linker.PlayerInput.actions.FindAction(NavigateAction);
            _submit = linker.PlayerInput.actions.FindAction(SubmitAction);
            if (_navigate != null) _navigate.performed += OnNavigate;
            else Debug.LogError($"{nameof(MenuPlayer)}: player {Id} has no '{NavigateAction}' action.", linker);
            if (_submit != null) _submit.performed += OnSubmit;
            else Debug.LogError($"{nameof(MenuPlayer)}: player {Id} has no '{SubmitAction}' action.", linker);
        }

        /// <summary>The player's components.</summary>
        public PlayerLinker Linker { get; }

        /// <summary>The player's index.</summary>
        public int Id => Linker.PlayerIndex;

        /// <summary>Focuses <paramref name="selectable"/> on the player's event system unless it is focused already.</summary>
        public void Select(Selectable selectable)
        {
            if (!Linker || !selectable) return;
            var eventSystem = Linker.MultiplayerEventSystem;
            if (eventSystem.currentSelectedGameObject != selectable.gameObject)
                eventSystem.SetSelectedGameObject(selectable.gameObject);
        }

        /// <summary>Clears the player's focus.</summary>
        public void Deselect()
        {
            if (Linker) Linker.MultiplayerEventSystem.SetSelectedGameObject(null);
        }

        /// <summary>Stops listening and drops a navigation not yet reported.</summary>
        public void Dispose()
        {
            if (_lifetime.IsCancellationRequested) return;
            _lifetime.Cancel();
            _lifetime.Dispose();
            if (_navigate != null) _navigate.performed -= OnNavigate;
            if (_submit != null) _submit.performed -= OnSubmit;
        }

        private void OnNavigate(InputAction.CallbackContext context) =>
            ReportNavigationAsync(Linker.MultiplayerEventSystem.currentSelectedGameObject, _lifetime.Token).Forget();

        private async UniTaskVoid ReportNavigationAsync(GameObject previous, CancellationToken cancellationToken)
        {
            // The event system moves the selection during Update; read it once the frame's updates are done.
            if (await UniTask.Yield(PlayerLoopTiming.PostLateUpdate, cancellationToken).SuppressCancellationThrow()) return;

            var current = Linker.MultiplayerEventSystem.currentSelectedGameObject;
            if (!current || current == previous || !current.TryGetComponent(out Selectable reached)) return;

            var left = previous && previous.TryGetComponent(out Selectable from) ? from : null;
            _navigated(this, left, reached);
        }

        private void OnSubmit(InputAction.CallbackContext context)
        {
            var current = Linker.MultiplayerEventSystem.currentSelectedGameObject;
            if (current && current.TryGetComponent(out Selectable selectable)) _submitted(this, selectable);
        }
    }
}
