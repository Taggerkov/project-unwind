using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unwind.Input;

namespace Unwind.UI
{
    /// <summary>
    /// Selection and cursor objects of the shown screen. In <see cref="CursorMode.Shared"/> one selection
    /// is mirrored onto every player; one player shows their own cursor on it, two show the two-colour
    /// cursor. In <see cref="CursorMode.PerPlayer"/> each enabled player's cursor sits on their own
    /// selection, replaced by the two-colour cursor while both rest on the same element. A player's
    /// selection and enabled state outlive a disconnect, so a returning controller resumes where it was.
    /// </summary>
    internal sealed class CursorController
    {
        private const float Overhang = 4f;
        private const string PrefabResource = "CursorGroup";
        private const string Player0CursorName = "P0Cursor";
        private const string Player1CursorName = "P1Cursor";
        private const string SharedCursorName = "SharedCursor";

        private static readonly int Player0ColorId = Shader.PropertyToID("_Player0Color");
        private static readonly int Player1ColorId = Shader.PropertyToID("_Player1Color");

        private readonly Color _player0Colour;
        private readonly Color _player1Colour;
        private readonly IReadOnlyList<MenuPlayer> _players;
        private readonly Vector3[] _corners = new Vector3[4];

        private readonly bool[] _known = new bool[PlayerRegistry.MaxPlayers];
        private readonly bool[] _enabled = new bool[PlayerRegistry.MaxPlayers];
        private readonly Selectable[] _selections = new Selectable[PlayerRegistry.MaxPlayers];
        private readonly GameObject[] _playerCursors = new GameObject[PlayerRegistry.MaxPlayers];

        private CursorMode _mode;
        private Selectable _sharedSelection;
        private GameObject _prefab;
        private GameObject _instance;
        private GameObject _sharedCursor;
        private Material _sharedMaterial;

        /// <summary>Creates the controller.</summary>
        /// <param name="player0Colour">Border colour of player one.</param>
        /// <param name="player1Colour">Border colour of player two.</param>
        /// <param name="players">The players on the screen, owned and kept up to date by the caller.</param>
        public CursorController(Color player0Colour, Color player1Colour, IReadOnlyList<MenuPlayer> players)
        {
            _player0Colour = player0Colour;
            _player1Colour = player1Colour;
            _players = players;
        }

        /// <summary>
        /// Resets all state for a newly shown screen and creates the cursor objects under its canvas.
        /// Without the prefab, selection still works with no cursor drawn.
        /// </summary>
        public void Configure(CursorMode mode, Transform parent)
        {
            Clear();
            _mode = mode;

            if (!_prefab) _prefab = Resources.Load<GameObject>(PrefabResource);
            if (!parent || !_prefab) return;

            _instance = Object.Instantiate(_prefab, parent, false);
            // Hollow borders drawn over the content; last sibling keeps them above every element.
            _instance.transform.SetAsLastSibling();
            _playerCursors[0] = FindChild(_instance.transform, Player0CursorName);
            _playerCursors[1] = FindChild(_instance.transform, Player1CursorName);
            _sharedCursor = FindChild(_instance.transform, SharedCursorName);
            ApplyColours();
        }

        /// <summary>Destroys the cursor objects and forgets every selection.</summary>
        public void Clear()
        {
            if (_instance) Object.Destroy(_instance);
            if (_sharedMaterial) Object.Destroy(_sharedMaterial);
            _instance = null;
            _sharedMaterial = null;
            _sharedCursor = null;
            _sharedSelection = null;
            for (var i = 0; i < PlayerRegistry.MaxPlayers; i++)
            {
                _playerCursors[i] = null;
                _known[i] = false;
                _enabled[i] = false;
                _selections[i] = null;
            }
        }

        /// <summary>Focuses a player who has just been added to the players list: their held selection, or <paramref name="focus"/>.</summary>
        public void Attach(MenuPlayer player, Selectable focus)
        {
            if (_mode == CursorMode.Shared)
            {
                if (!_sharedSelection) _sharedSelection = focus;
                player.Select(_sharedSelection);
                Refresh();
                return;
            }

            var id = player.Id;
            if (!IsValid(id)) return;
            if (!_known[id]) Remember(id, focus, enabled: true);
            if (_enabled[id]) player.Select(_selections[id]);
            Refresh();
        }

        /// <summary>Clears the focus of a player who has just been removed from the players list; their state is kept.</summary>
        public void Detach(MenuPlayer player)
        {
            player.Deselect();
            if (_mode == CursorMode.PerPlayer) Hide(CursorOf(player.Id));
            Refresh();
        }

        /// <summary>Follows a player's navigation.</summary>
        public void Navigated(MenuPlayer player, Selectable current)
        {
            if (!current) return;
            if (_mode == CursorMode.Shared)
            {
                SetSharedSelection(current);
                return;
            }

            var id = player.Id;
            if (!IsValid(id) || !_known[id] || !_enabled[id]) return;
            _selections[id] = current;
            Refresh();
        }

        /// <summary>Moves the shared selection and mirrors it onto every player.</summary>
        public void SetSharedSelection(Selectable selectable)
        {
            _sharedSelection = selectable;
            if (!selectable) return;
            for (var i = 0; i < _players.Count; i++) _players[i].Select(selectable);
            Refresh();
        }

        /// <summary>Moves one player's selection, and their focus when they are on the screen and enabled.</summary>
        public void SetSelection(int playerId, Selectable selectable)
        {
            if (!IsValid(playerId)) return;
            Know(playerId);
            _selections[playerId] = selectable;
            if (_enabled[playerId]) PlayerOf(playerId)?.Select(selectable);
            Refresh();
        }

        /// <summary>Shows and tracks a player's cursor, or hides it.</summary>
        public void SetPlayerEnabled(int playerId, bool enabled)
        {
            if (!IsValid(playerId)) return;
            Know(playerId);
            _enabled[playerId] = enabled;
            if (!enabled) Hide(CursorOf(playerId));
            Refresh();
        }

        /// <summary>Whether a player's menu input should be on: always in shared mode and for a player not seen yet.</summary>
        public bool IsPlayerEnabled(int playerId) =>
            _mode != CursorMode.PerPlayer || !IsValid(playerId) || !_known[playerId] || _enabled[playerId];

        /// <summary>The selection held for a player (the shared one in shared mode), or null.</summary>
        public Selectable SelectionOf(int playerId) =>
            _mode == CursorMode.Shared ? _sharedSelection : IsValid(playerId) && _known[playerId] ? _selections[playerId] : null;

        private void Refresh()
        {
            if (_mode == CursorMode.PerPlayer) RefreshPerPlayer();
            else RefreshShared();
        }

        private void RefreshShared()
        {
            HideAll();
            if (!_sharedSelection) return;
            if (_players.Count >= 2) Place(_sharedCursor, _sharedSelection);
            else if (_players.Count == 1) Place(CursorOf(_players[0].Id), _sharedSelection);
        }

        private void RefreshPerPlayer()
        {
            if (TryGetOverlap(out var overlap))
            {
                HideAll();
                Place(_sharedCursor, overlap);
                return;
            }

            Hide(_sharedCursor);
            for (var id = 0; id < PlayerRegistry.MaxPlayers; id++)
            {
                if (!_known[id]) continue;
                if (_enabled[id] && _selections[id]) Place(_playerCursors[id], _selections[id]);
                else Hide(_playerCursors[id]);
            }
        }

        private bool TryGetOverlap(out Selectable overlap)
        {
            overlap = null;
            for (var id = 0; id < PlayerRegistry.MaxPlayers; id++)
                if (!_known[id] || !_enabled[id] || !_selections[id]) return false;
            if (_selections[0] != _selections[1]) return false;
            overlap = _selections[0];
            return true;
        }

        private void ApplyColours()
        {
            Tint(_playerCursors[0], _player0Colour);
            Tint(_playerCursors[1], _player1Colour);

            if (!_sharedCursor || !_sharedCursor.TryGetComponent(out Image image)) return;
            _sharedMaterial = new Material(image.material);
            _sharedMaterial.SetColor(Player0ColorId, _player0Colour);
            _sharedMaterial.SetColor(Player1ColorId, _player1Colour);
            image.material = _sharedMaterial;
            image.color = Color.white;
        }

        private void Place(GameObject cursor, Selectable selectable)
        {
            if (!cursor || !selectable) return;
            cursor.SetActive(true);

            if (!selectable.TryGetComponent(out RectTransform target) || !cursor.TryGetComponent(out RectTransform rect)) return;

            // World corners, so pivots and parent or canvas scales do not matter.
            target.GetWorldCorners(_corners);
            var size = _corners[2] - _corners[0];
            rect.position = (_corners[0] + _corners[2]) * 0.5f;

            var scale = rect.lossyScale;
            var width = Mathf.Abs(scale.x) > 1e-5f ? size.x / scale.x : size.x;
            var height = Mathf.Abs(scale.y) > 1e-5f ? size.y / scale.y : size.y;
            rect.sizeDelta = new Vector2(width, height) + Vector2.one * (2f * Overhang);
        }

        private void HideAll()
        {
            Hide(_sharedCursor);
            foreach (var cursor in _playerCursors) Hide(cursor);
        }

        private void Remember(int id, Selectable selection, bool enabled)
        {
            _known[id] = true;
            _selections[id] = selection;
            _enabled[id] = enabled;
        }

        private void Know(int id)
        {
            if (!_known[id]) Remember(id, null, enabled: true);
        }

        private MenuPlayer PlayerOf(int id)
        {
            for (var i = 0; i < _players.Count; i++)
                if (_players[i].Id == id) return _players[i];
            return null;
        }

        private GameObject CursorOf(int id) => IsValid(id) ? _playerCursors[id] : null;

        private static bool IsValid(int id) => id is >= 0 and < PlayerRegistry.MaxPlayers;

        private static void Hide(GameObject cursor)
        {
            if (cursor) cursor.SetActive(false);
        }

        private static void Tint(GameObject cursor, Color colour)
        {
            if (cursor && cursor.TryGetComponent(out Image image)) image.color = colour;
        }

        private static GameObject FindChild(Transform root, string name)
        {
            var child = root.Find(name);
            return child ? child.gameObject : null;
        }
    }
}
