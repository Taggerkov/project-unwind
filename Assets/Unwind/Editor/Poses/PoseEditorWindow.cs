using UnityEditor;
using UnityEngine;
using Unwind.Data;

namespace Unwind.Editor.Poses
{
    /// <summary>
    /// Authoring window for <see cref="CombatantPoseSheet"/> assets. The Pose Data Editor tab previews a pose
    /// on a scene rig, captures its bones and edits its hurtboxes and hitboxes in the scene view; the Pose
    /// Baker tab saves every frame of an imported clip as a pose.
    /// </summary>
    internal sealed class PoseEditorWindow : EditorWindow
    {
        private enum Tab { Edit, Bake }

        private static readonly string[] TabNames = { "Pose Data Editor", "Pose Baker" };
        private static readonly GUIContent FighterBoxesLabel = new("Show Simulation Boxes", "Also draw each box as the 2D rectangle the simulation uses.");

        [SerializeField] private CombatantPoseSheet _sheet;
        [SerializeField] private PoseRig _rig = new();
        [SerializeField] private PoseAddress _address;
        [SerializeField] private BoxDraft _draft;
        [SerializeField] private Tab _tab;
        [SerializeField] private bool _showFighterBoxes;
        [SerializeField] private BakeTab _bake = new();

        private BoxSceneHandles _handles;
        private PoseEditorStyles _styles;

        private bool IsReady => _sheet && _rig.IsBound;

        [MenuItem("Unwind/Poses/Pose Editor")]
        private static void Open() => GetWindow<PoseEditorWindow>("Pose Editor");

        private void OnEnable()
        {
            if (!_draft) _draft = BoxDraft.CreateHidden();
            _handles = new BoxSceneHandles();
            SceneView.duringSceneGui += OnSceneGui;
            Undo.undoRedoPerformed += RepaintAll;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGui;
            Undo.undoRedoPerformed -= RepaintAll;
        }

        private void OnDestroy()
        {
            if (!_draft) return;
            Undo.ClearUndo(_draft);
            DestroyImmediate(_draft);
        }

        private void OnGUI()
        {
            _styles ??= new PoseEditorStyles();
            SourcePanel.Draw(ref _sheet, _rig);
            if (!IsReady)
            {
                EditorGUILayout.HelpBox("Assign a pose sheet, a scene character and its skeleton root to continue.", MessageType.Info);
                return;
            }
            _tab = (Tab)GUILayout.Toolbar((int)_tab, TabNames, EditorStyles.toolbarButton);
            EditorGUILayout.Space(6);
            if (_tab == Tab.Edit) DrawEditTab();
            else DrawBakeTab();
        }

        private void DrawEditTab()
        {
            if (PoseIdPanel.Draw(ref _address, true, PoseSheetWriter.Contains(_sheet, _address.Id), _styles)) PreviewPose();
            if (DefaultPosePanel.Draw(_sheet.HasDefaultPose)) SaveDefaultPose();
            EditorGUILayout.Space(6);
            _showFighterBoxes = EditorGUILayout.ToggleLeft(FighterBoxesLabel, _showFighterBoxes);
            if (BoxListPanel.Draw(_draft, _styles)) SceneView.RepaintAll();
            EditorGUILayout.Space(6);
            Run(BoxActionsPanel.Draw(_address.Id));
        }

        private void DrawBakeTab()
        {
            if (PoseIdPanel.Draw(ref _address, false, false, _styles)) PreviewPose();
            EditorGUILayout.Space(6);
            _bake.Draw(_sheet, _rig, (uint)_address.Block);
        }

        private void Run(BoxAction action)
        {
            switch (action)
            {
                case BoxAction.CopyFrom: PosePickerWindow.Open(_address.Id, CopyBoxesFrom); break;
                case BoxAction.CopyPrevious: CopyBoxesFrom(_address.Neighbour(-1)); break;
                case BoxAction.CopyNext: CopyBoxesFrom(_address.Neighbour(1)); break;
                case BoxAction.Save: SavePose(); break;
                case BoxAction.Clear: ClearBoxes(); break;
            }
        }

        private void OnSceneGui(SceneView _)
        {
            if (IsReady && _handles.Draw(_draft, _rig.Origin, _showFighterBoxes)) Repaint();
        }

        /// <summary>Shows the current pose on the rig (the default pose when its collection is missing) and loads its boxes.</summary>
        private void PreviewPose()
        {
            _sheet.TryGetPose(_address.Id, out var pose);
            _rig.Apply(pose);
            _draft.Load(pose);
            Undo.ClearUndo(_draft);
            RepaintAll();
        }

        /// <summary>Replaces the boxes with those of another pose, or clears them when it does not exist; bones stay.</summary>
        private void CopyBoxesFrom(uint id)
        {
            if (!IsReady) return;
            Undo.RecordObject(_draft, "Copy Boxes");
            if (_sheet.TryGetPose(id, out var pose)) _draft.Load(pose);
            else _draft.Clear();
            RepaintAll();
        }

        private void ClearBoxes()
        {
            Undo.RecordObject(_draft, "Clear Boxes");
            _draft.Clear();
            RepaintAll();
        }

        private void SavePose()
        {
            PoseSheetWriter.WritePoses(_sheet, new[] { (_address.Id, _draft.ToPose(_rig.CaptureBones())) });
            Debug.Log($"[PoseEditor] Saved pose ID {_address.Id} on '{_sheet.name}'.");
        }

        /// <summary>Saves the current bones and boxes as the default pose, then clears the boxes.</summary>
        private void SaveDefaultPose()
        {
            PoseSheetWriter.WriteDefault(_sheet, _draft.ToPose(_rig.CaptureBones()));
            Debug.Log($"[PoseEditor] Saved the default pose of '{_sheet.name}'.");
            ClearBoxes();
        }

        private void RepaintAll()
        {
            Repaint();
            SceneView.RepaintAll();
        }
    }
}
