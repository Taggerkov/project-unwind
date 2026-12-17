using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Unwind.Input
{
    /// <summary>
    /// Keeps the players that join and leave through <see cref="PlayerInputManager"/> in two slots,
    /// one per player index, and reports the changes.
    /// </summary>
    public sealed class PlayerRegistry : IDisposable
    {
        /// <summary>Number of player slots.</summary>
        public const int MaxPlayers = 2;

        private readonly PlayerInputManager _manager;
        private readonly PlayerLinker[] _slots = new PlayerLinker[MaxPlayers];
        private readonly List<PlayerLinker> _players = new(MaxPlayers);

        /// <summary>Listens to joins and leaves until <see cref="Dispose"/>.</summary>
        /// <param name="manager">The player input manager of the global systems.</param>
        public PlayerRegistry(PlayerInputManager manager)
        {
            _manager = manager ? manager : throw new ArgumentNullException(nameof(manager));
            _manager.onPlayerJoined += OnJoined;
            _manager.onPlayerLeft += OnLeft;
        }

        /// <summary>Raised after a player takes its slot.</summary>
        public event Action<PlayerLinker> PlayerJoined;

        /// <summary>Raised after a player leaves its slot.</summary>
        public event Action<PlayerLinker> PlayerLeft;

        /// <summary>The joined players in slot order (slot 0 first). The list is kept up to date, never copied.</summary>
        public IReadOnlyList<PlayerLinker> Players => _players;

        /// <summary>The player in <paramref name="slot"/>, or null when the slot is free or out of range.</summary>
        /// <param name="slot">Player index, 0 or 1.</param>
        public PlayerLinker Get(int slot) => slot is >= 0 and < MaxPlayers ? _slots[slot] : null;

        /// <summary>Stops listening to joins and leaves.</summary>
        public void Dispose()
        {
            _manager.onPlayerJoined -= OnJoined;
            _manager.onPlayerLeft -= OnLeft;
        }

        private void OnJoined(PlayerInput playerInput)
        {
            var slot = playerInput.playerIndex;
            if (!playerInput.TryGetComponent(out PlayerLinker linker))
            {
                Debug.LogError($"{nameof(PlayerRegistry)}: player {slot} has no {nameof(PlayerLinker)}.", playerInput);
                return;
            }

            if (slot is < 0 or >= MaxPlayers)
            {
                Debug.LogError($"{nameof(PlayerRegistry)}: player {slot} ignored, at most {MaxPlayers} players are supported.", playerInput);
                return;
            }

            _slots[slot] = linker;
            RebuildPlayers();
            PlayerJoined?.Invoke(linker);
        }

        private void OnLeft(PlayerInput playerInput)
        {
            var slot = playerInput.playerIndex;
            if (slot is < 0 or >= MaxPlayers || !_slots[slot]) return;

            var linker = _slots[slot];
            _slots[slot] = null;
            RebuildPlayers();
            PlayerLeft?.Invoke(linker);
        }

        private void RebuildPlayers()
        {
            _players.Clear();
            foreach (var linker in _slots)
                if (linker) _players.Add(linker);
        }
    }
}
