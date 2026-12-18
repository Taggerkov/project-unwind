using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;
using Unwind.Audio;
using Unwind.Input;

namespace Unwind.UI
{
    /// <summary>
    /// Shows one menu screen at a time behind a fade. Brings every joined player onto the shown screen,
    /// switches their action maps, drives the cursors, plays the menu sounds, and forwards submits to the screen.
    /// </summary>
    public sealed class UIManager : IMenuContext, IDisposable
    {
        private const string MenuActionMap = "UI";
        private const string GameActionMap = "Game";

        private readonly PlayerRegistry _registry;
        private readonly IAudioPlayer _audio;
        private readonly UISettings _settings;
        private readonly FadeTransition _fade;
        private readonly CursorController _cursor;
        private readonly List<MenuPlayer> _players = new(PlayerRegistry.MaxPlayers);
        private readonly AudioEvent[] _sounds;
        private readonly CancellationTokenSource _lifetime = new();
        private readonly UniTask _soundsLoaded;
        private int _soundsPreloaded;
        private MenuScreen _screen;

        /// <summary>Listens to joins and leaves and starts loading the menu sounds, until <see cref="Dispose"/>.</summary>
        /// <param name="registry">The joined players.</param>
        /// <param name="audio">Plays the menu sounds.</param>
        /// <param name="settings">Menu sounds and cursor colours.</param>
        /// <param name="overlay">The fade overlay.</param>
        public UIManager(PlayerRegistry registry, IAudioPlayer audio, UISettings settings, TransitionOverlay overlay)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _audio = audio ?? throw new ArgumentNullException(nameof(audio));
            _settings = settings ? settings : throw new ArgumentNullException(nameof(settings));
            _fade = new FadeTransition(overlay);
            _cursor = new CursorController(settings.Player0Colour, settings.Player1Colour, _players);
            _sounds = Assigned(settings.NavigateSound, settings.ConfirmSound);

            _registry.PlayerJoined += Attach;
            _registry.PlayerLeft += Detach;
            _soundsLoaded = PreloadSoundsAsync(_lifetime.Token).Preserve();
        }

        IReadOnlyList<MenuPlayer> IMenuContext.Players => _players;

        /// <summary>
        /// Fades to black, hides the current screen, shows <paramref name="screen"/> with every joined player
        /// on it, and starts fading back in. Completes once the screen is shown.
        /// </summary>
        /// <param name="screen">The screen to show.</param>
        /// <param name="cancellationToken">Stops the wait before the screen changes.</param>
        public async UniTask ShowAsync(MenuScreen screen, CancellationToken cancellationToken = default)
        {
            if (screen == null) throw new ArgumentNullException(nameof(screen));

            await _fade.ToBlackAsync(cancellationToken);
            await _soundsLoaded.AttachExternalCancellation(cancellationToken);

            Hide();
            _screen = screen;
            _cursor.Configure(screen.CursorMode, screen.CursorParent);
            screen.Enter(this);
            for (var i = 0; i < _registry.Players.Count; i++) Attach(_registry.Players[i]);

            _fade.FromBlack();
        }

        /// <summary>Hides the current screen at once, with no fade, and returns every player to the gameplay action map.</summary>
        public void Hide()
        {
            if (_screen == null) return;

            for (var i = _players.Count - 1; i >= 0; i--) Detach(_players[i].Linker);
            _screen.Exit();
            _cursor.Clear();
            _screen = null;
        }

        /// <summary>Fades to black and completes once black; for loads the player should not see.</summary>
        /// <param name="cancellationToken">Stops the wait; the fade itself goes on.</param>
        public UniTask FadeToBlackAsync(CancellationToken cancellationToken = default) => _fade.ToBlackAsync(cancellationToken);

        /// <summary>Starts fading back in from black without waiting.</summary>
        public void FadeFromBlack() => _fade.FromBlack();

        /// <summary>Hides the current screen, stops listening, stops the fade, and releases the menu sounds.</summary>
        public void Dispose()
        {
            if (_lifetime.IsCancellationRequested) return;

            _registry.PlayerJoined -= Attach;
            _registry.PlayerLeft -= Detach;
            Hide();
            _fade.Dispose();
            _lifetime.Cancel();
            _lifetime.Dispose();
            for (var i = 0; i < _soundsPreloaded; i++) _audio.Unload(_sounds[i]);
            _soundsPreloaded = 0;
        }

        void IMenuContext.SetSharedSelection(Selectable selectable) => _cursor.SetSharedSelection(selectable);

        void IMenuContext.SetSelection(int playerId, Selectable selectable) => _cursor.SetSelection(playerId, selectable);

        void IMenuContext.SetPlayerEnabled(int playerId, bool enabled)
        {
            var player = PlayerOf(playerId);
            if (player != null) SwitchActionMap(player, enabled);
            _cursor.SetPlayerEnabled(playerId, enabled);
        }

        private void Attach(PlayerLinker linker)
        {
            if (_screen == null || !linker || IndexOf(linker) >= 0) return;

            var player = new MenuPlayer(linker, OnNavigated, OnSubmitted);
            _players.Add(player);
            SwitchActionMap(player, _cursor.IsPlayerEnabled(player.Id));

            var held = _cursor.SelectionOf(player.Id);
            _cursor.Attach(player, held ? held : _screen.DefaultSelectable(player.Id));
            _screen.PlayersChanged();
        }

        private void Detach(PlayerLinker linker)
        {
            var index = IndexOf(linker);
            if (index < 0) return;

            var player = _players[index];
            _players.RemoveAt(index);
            player.Dispose();
            if (linker) SwitchActionMap(player, menu: false);
            _cursor.Detach(player);
            _screen?.PlayersChanged();
        }

        private void OnNavigated(MenuPlayer player, Selectable previous, Selectable current)
        {
            _cursor.Navigated(player, current);
            _audio.Play(_settings.NavigateSound);
        }

        private void OnSubmitted(MenuPlayer player, Selectable selectable)
        {
            _audio.Play(_settings.ConfirmSound);
            _screen?.Submitted(player.Id, selectable);
        }

        private static void SwitchActionMap(MenuPlayer player, bool menu) =>
            player.Linker.PlayerInput.SwitchCurrentActionMap(menu ? MenuActionMap : GameActionMap);

        private int IndexOf(PlayerLinker linker)
        {
            for (var i = 0; i < _players.Count; i++)
                if (_players[i].Linker == linker) return i;
            return -1;
        }

        private MenuPlayer PlayerOf(int playerId)
        {
            for (var i = 0; i < _players.Count; i++)
                if (_players[i].Id == playerId) return _players[i];
            return null;
        }

        private static AudioEvent[] Assigned(params AudioEvent[] sounds) => Array.FindAll(sounds, sound => sound);

        private async UniTask PreloadSoundsAsync(CancellationToken cancellationToken)
        {
            // Preloaded in order and counted, so that Dispose releases exactly what was loaded.
            foreach (var sound in _sounds)
            {
                await _audio.PreloadAsync(sound, cancellationToken);
                _soundsPreloaded++;
            }
        }
    }
}
