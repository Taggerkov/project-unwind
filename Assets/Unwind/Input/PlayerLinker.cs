using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Unwind.Input
{
    /// <summary>
    /// One joined player: its <see cref="PlayerInput"/>, its own UI event system, and the
    /// <see cref="PlayerDevice"/> that samples its gameplay input while the component is enabled.
    /// Lives on the player prefab that <see cref="PlayerInputManager"/> spawns on join.
    /// </summary>
    public sealed class PlayerLinker : MonoBehaviour
    {
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private MultiplayerEventSystem multiplayerEventSystem;
        [SerializeField] private InputSystemUIInputModule inputSystemUIInputModule;

        /// <summary>The player's input component.</summary>
        public PlayerInput PlayerInput => playerInput;

        /// <summary>The player's own UI event system, which holds its UI selection.</summary>
        public MultiplayerEventSystem MultiplayerEventSystem => multiplayerEventSystem;

        /// <summary>The UI input module that feeds <see cref="MultiplayerEventSystem"/>.</summary>
        public InputSystemUIInputModule InputSystemUIInputModule => inputSystemUIInputModule;

        /// <summary>Zero-based player index assigned on join; the slot the player occupies.</summary>
        public int PlayerIndex => playerInput.playerIndex;

        /// <summary>Samples the player's gameplay input; null while the component is disabled.</summary>
        public PlayerDevice Device { get; private set; }

        /// <summary>Display name of the player's first paired device, or "Unknown" when none is paired.</summary>
        public string DeviceName => playerInput.devices.Count > 0 ? playerInput.devices[0].displayName : "Unknown";

        /// <summary>Name of the active control scheme (for example "Keyboard" or "ArcadeStick"); null when none.</summary>
        public string ControlScheme => playerInput.currentControlScheme;

        private void Awake()
        {
            // Navigation moves one step per press; holding a direction does not repeat.
            inputSystemUIInputModule.moveRepeatDelay = float.MaxValue;
        }

        private void OnEnable() => Device = new PlayerDevice(playerInput.actions);

        private void OnDisable()
        {
            Device?.Dispose();
            Device = null;
        }

        private void OnValidate()
        {
            if (!playerInput) Debug.LogWarning($"{nameof(PlayerLinker)} on {name}: {nameof(playerInput)} is not set.", this);
            if (!multiplayerEventSystem) Debug.LogWarning($"{nameof(PlayerLinker)} on {name}: {nameof(multiplayerEventSystem)} is not set.", this);
            if (!inputSystemUIInputModule) Debug.LogWarning($"{nameof(PlayerLinker)} on {name}: {nameof(inputSystemUIInputModule)} is not set.", this);
        }
    }
}
