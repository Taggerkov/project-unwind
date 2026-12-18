using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Unwind.Sim;

namespace Unwind.Input
{
    /// <summary>
    /// Samples one player's gameplay actions into an <see cref="InputCommand"/> once per simulation tick,
    /// latching what happens between ticks (see <see cref="InputLatch"/>).
    /// </summary>
    public sealed class PlayerDevice : IDisposable
    {
        /// <summary>Name of the stick or pad action in the gameplay map.</summary>
        public const string DirectionAction = "DirectionalInput";

        private static readonly (string Action, Buttons Button)[] ButtonActions =
        {
            ("LightAttack", Buttons.Light),
            ("MediumAttack", Buttons.Medium),
            ("HeavyAttack", Buttons.Heavy),
            ("UniqueAttack", Buttons.Unique),
            ("GuardButton", Buttons.Guard),
            ("AbilityButton", Buttons.Ability),
        };

        private readonly InputAction _direction;
        private readonly InputAction[] _buttons = new InputAction[ButtonActions.Length];
        private InputLatch _latch;
        private bool _disposed;

        /// <summary>Finds the gameplay actions in <paramref name="actions"/> and listens to them until <see cref="Dispose"/>.</summary>
        /// <param name="actions">The player's own action asset instance (<c>PlayerInput.actions</c>).</param>
        /// <exception cref="ArgumentException">An action is missing from the asset.</exception>
        public PlayerDevice(InputActionAsset actions)
        {
            if (!actions) throw new ArgumentNullException(nameof(actions));

            _direction = actions.FindAction(DirectionAction, throwIfNotFound: true);
            _direction.performed += OnDirection;

            for (var i = 0; i < _buttons.Length; i++)
            {
                var action = actions.FindAction(ButtonActions[i].Action, throwIfNotFound: true);
                action.started += OnButtonStarted;
                action.canceled += OnButtonCanceled;
                _buttons[i] = action;
            }
        }

        /// <summary>The command for this tick. Call once per simulation tick; it clears the latch.</summary>
        public InputCommand Sample() => _latch.Sample(_direction.ReadValue<Vector2>());

        /// <summary>Drops latched and held state so that nothing carries over into a new match.</summary>
        public void Flush() => _latch.Clear();

        /// <summary>Stops listening to the actions.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _direction.performed -= OnDirection;
            foreach (var action in _buttons)
            {
                action.started -= OnButtonStarted;
                action.canceled -= OnButtonCanceled;
            }
        }

        private void OnDirection(InputAction.CallbackContext context) => _latch.OfferDirection(context.ReadValue<Vector2>());

        private void OnButtonStarted(InputAction.CallbackContext context) => _latch.Press(ButtonOf(context.action));

        private void OnButtonCanceled(InputAction.CallbackContext context) => _latch.Release(ButtonOf(context.action));

        private Buttons ButtonOf(InputAction action)
        {
            for (var i = 0; i < _buttons.Length; i++)
                if (_buttons[i] == action) return ButtonActions[i].Button;
            return Buttons.None;
        }
    }
}
