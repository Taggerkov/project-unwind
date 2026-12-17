using System;
using UnityEngine;
using UnityEngine.UI;

namespace Unwind.UI
{
    /// <summary>
    /// The title screen: Play, Help and Quit, and a scrollable Help panel. Every player drives one shared
    /// selection. The Help text scrolls with the Light (up) and Medium (down) buttons.
    /// </summary>
    public sealed class MainMenuScreen : MenuScreen
    {
        private const string HelpTextResource = "MainMenuHelp";
        private const string ScrollUpAction = "LightAttack";
        private const string ScrollDownAction = "MediumAttack";

        private readonly Canvas _canvas;
        private readonly GameObject _mainPanel;
        private readonly GameObject _helpPanel;
        private readonly Button _play;
        private readonly Button _help;
        private readonly Button _quit;
        private readonly Button _helpBack;
        private readonly HelpScroller _helpScroller;
        private IMenuContext _context;
        private bool _showingHelp;

        /// <summary>Finds the screen's elements in <paramref name="canvas"/> and loads the Help text.</summary>
        /// <param name="canvas">
        /// The main menu canvas, holding <c>MainPanel</c> (buttons <c>PlayButton</c>, <c>HelpButton</c>,
        /// <c>QuitButton</c>) and <c>HelpPanel</c> (button <c>BackButton</c>, scroll view <c>HelpScroll</c>
        /// whose content has a <see cref="Text"/>).
        /// </param>
        /// <exception cref="InvalidOperationException">An element is missing.</exception>
        public MainMenuScreen(Canvas canvas)
        {
            _canvas = canvas ? canvas : throw new ArgumentNullException(nameof(canvas));
            var root = canvas.transform;
            _mainPanel = Hierarchy.Require(root, "MainPanel");
            _helpPanel = Hierarchy.Require(root, "HelpPanel");
            _play = Hierarchy.Require<Button>(_mainPanel.transform, "PlayButton");
            _help = Hierarchy.Require<Button>(_mainPanel.transform, "HelpButton");
            _quit = Hierarchy.Require<Button>(_mainPanel.transform, "QuitButton");
            _helpBack = Hierarchy.Require<Button>(_helpPanel.transform, "BackButton");

            var scroll = Hierarchy.Require<ScrollRect>(_helpPanel.transform, "HelpScroll");
            if (!scroll.content || !scroll.content.TryGetComponent(out Text helpText))
                throw new InvalidOperationException($"'{root.name}/HelpPanel/HelpScroll' content has no Text.");

            var helpAsset = Resources.Load<TextAsset>(HelpTextResource);
            if (helpAsset) helpText.text = helpAsset.text;
            else Debug.LogWarning($"{nameof(MainMenuScreen)}: no Help text at Resources/{HelpTextResource}.txt.");

            _helpScroller = new HelpScroller(scroll, ScrollUpAction, ScrollDownAction);
        }

        /// <summary>Raised when a player confirms Play.</summary>
        public event Action PlayRequested;

        /// <summary>Raised when a player confirms Quit.</summary>
        public event Action QuitRequested;

        internal override CursorMode CursorMode => CursorMode.Shared;

        internal override Transform CursorParent => _canvas.transform;

        internal override void Enter(IMenuContext context)
        {
            _context = context;
            _canvas.gameObject.SetActive(true);
            ShowPanel(help: false);
        }

        internal override void Exit()
        {
            _helpScroller.Stop();
            _canvas.gameObject.SetActive(false);
            _context = null;
        }

        internal override Selectable DefaultSelectable(int playerId) => _showingHelp ? _helpBack : _play;

        internal override void PlayersChanged()
        {
            if (_showingHelp) _helpScroller.Begin(_context.Players);
        }

        internal override void Submitted(int playerId, Selectable selectable)
        {
            if (selectable == _play) PlayRequested?.Invoke();
            else if (selectable == _help) ShowPanel(help: true);
            else if (selectable == _quit) QuitRequested?.Invoke();
            else if (selectable == _helpBack) ShowPanel(help: false);
        }

        private void ShowPanel(bool help)
        {
            _showingHelp = help;
            _helpScroller.Stop();
            _mainPanel.SetActive(!help);
            _helpPanel.SetActive(help);
            Canvas.ForceUpdateCanvases();

            if (help) _helpScroller.ResetToTop();
            _context.SetSharedSelection(help ? _helpBack : _play);
            if (help) _helpScroller.Begin(_context.Players);
        }
    }
}
