using UnityEditor;
using UnityEngine;
using Unwind.App;

namespace Unwind.Editor.Dev
{
    /// <summary>
    /// Development console for Play mode: a Game Flow tab (start character select or a chosen combat), a
    /// Combat tab (who drives each fighter, the overlays), and the tick panel (time scale, auto tick, single
    /// step) below them. Works on <see cref="DevControls.Current"/> and holds no subscription; it repaints
    /// while the game runs.
    /// </summary>
    public sealed class DevConsoleWindow : EditorWindow
    {
        static readonly string[] TabNames = { "Game Flow", "Combat" };

        readonly GameFlowTab _gameFlow = new();
        readonly CombatTab _combat = new();
        readonly TickPanel _tick = new();
        int _tab;

        /// <summary>Opens or focuses the console.</summary>
        [MenuItem("Unwind/Dev Console")]
        public static void Open() => GetWindow<DevConsoleWindow>("Dev Console").Show();

        private void OnInspectorUpdate()
        {
            if (Application.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            var controls = DevControls.Current;
            if (!Application.isPlaying || controls == null)
            {
                EditorGUILayout.HelpBox("Enter Play mode to use the console.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("Phase", controls.Phase.ToString());
            if (!controls.InMatch) _tab = 0;
            using (new EditorGUI.DisabledScope(!controls.InMatch))
                _tab = GUILayout.Toolbar(_tab, TabNames, EditorStyles.toolbarButton);

            EditorGUILayout.Space();
            if (_tab == 0) _gameFlow.Draw(controls);
            else _combat.Draw(controls);

            GUILayout.FlexibleSpace();
            _tick.Draw(controls);
        }
    }
}
