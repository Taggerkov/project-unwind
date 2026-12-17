using Unwind.Audio;
using Unwind.Data;
using Unwind.Sim;
using UnityEngine;
using UnityEngine.Serialization;

namespace Unwind.Presentation
{
    /// <summary>
    /// The visible fighter: shows the pose of its <see cref="MoveState"/>, mirrors by facing and stands
    /// at its <see cref="Body"/> position, blended between the last two steps. Writes only the position
    /// of its own transform; the rotation is the one it was spawned with.
    /// </summary>
    public sealed class FighterView : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("<Animator>k__BackingField")] private PoseRig poseRig;

        [Tooltip("Every pose of the character.")]
        [SerializeField] private CombatantPoseSheet combatantPoseSheet;

        [Tooltip("The character's sounds, by the index its moves use.")]
        [SerializeField] private AudioSheet audioSheet;

        [Tooltip("Root of the visible mesh; its Z scale is negated when facing left.")]
        [SerializeField] private GameObject visualRoot;

        [Tooltip("Root turned 180 degrees about Y when facing left.")]
        [SerializeField] private GameObject directionIndicatorRoot;

        static readonly Quaternion FacingLeft = Quaternion.Euler(0, 180, 0);

        PoseLibrary _poses;
        StepPositions _positions;
        float _depth;
        uint _shownPose;
        sbyte _shownFacing;

        /// <summary>Every pose of the character, the source of its pose boxes too.</summary>
        public CombatantPoseSheet PoseSheet => combatantPoseSheet;

        /// <summary>The character's sounds.</summary>
        public AudioSheet AudioSheet => audioSheet;

        /// <summary>World X of the fighter as last rendered.</summary>
        public float RenderedX { get; private set; }

        /// <summary>World Z of the fighter, kept from where it was spawned.</summary>
        public float Depth => _depth;

        void Awake()
        {
            if (combatantPoseSheet && poseRig) _poses = new PoseLibrary(combatantPoseSheet, poseRig);
        }

        /// <summary>Shows the fighter in the given state at once, with no blend from an earlier position.</summary>
        public void Bind(in Body body, in MoveState move)
        {
            _depth = transform.position.z;
            _positions = new StepPositions { Previous = body.Position, Current = body.Position };
            ShowFacing(body.Facing);
            ShowPose(move.PoseId);
            Render(1f);
        }

        /// <summary>Takes the state of a new step: its position for blending, its facing and its pose.</summary>
        public void Capture(in Body body, in MoveState move)
        {
            _positions.Push(body.Position);
            if (body.Facing != _shownFacing) ShowFacing(body.Facing);
            if (move.PoseId != _shownPose) ShowPose(move.PoseId);
        }

        /// <summary>Drops the motion of the last step, for a fighter that was put back at its spawn point.</summary>
        public void Snap() => _positions.Snap();

        /// <summary>Places the fighter at <paramref name="alpha"/> between the last two steps.</summary>
        public void Render(float alpha)
        {
            var position = _positions.At(alpha);
            RenderedX = position.x;
            transform.position = new Vector3(position.x, position.y, _depth);
        }

        void ShowFacing(sbyte facing)
        {
            _shownFacing = facing;
            var left = facing < 0;
            directionIndicatorRoot.transform.localRotation = left ? FacingLeft : Quaternion.identity;
            var scale = visualRoot.transform.localScale;
            scale.z = left ? -Mathf.Abs(scale.z) : Mathf.Abs(scale.z);
            visualRoot.transform.localScale = scale;
        }

        void ShowPose(uint poseId)
        {
            _shownPose = poseId;
            _poses?.Get(poseId).Apply();
        }
    }
}
