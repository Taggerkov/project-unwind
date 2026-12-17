using System;
using Unwind.Sim;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>
    /// The fight camera: frames both fighters from in front of the fight plane, zooms between a near and
    /// a far distance, never shows past the stage edges, and shakes on hits by hit level. Smoothing runs
    /// on scaled time, shake on unscaled time.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CombatCamera : MonoBehaviour
    {
        /// <summary>The camera moved.</summary>
        [field: SerializeField] public Camera Camera { get; private set; }

        [Header("Fight Plane")]
        [Tooltip("World Z where the fighters move; the camera stands at this Z minus its distance, looking toward +Z.")]
        [SerializeField] private float _fightPlaneZ = -5f;

        [Tooltip("Fixed world Y of the camera.")]
        [SerializeField] private float _cameraY = 3f;

        [Header("Zoom (distance from the fight plane)")]
        [SerializeField] private float _minDistance = 6f;
        [SerializeField] private float _maxDistance = 16f;

        [Tooltip("Margin beyond the outermost fighter on each side.")]
        [SerializeField] private float _horizontalPadding = 1.5f;

        [SerializeField] private float _positionSmoothTime = 0.08f;
        [SerializeField] private float _zoomSmoothTime = 0.12f;

        [Serializable]
        private struct HitShakeProfile
        {
            [Tooltip("Largest offset in world units, at the start of the shake.")]
            public float Strength;

            [Tooltip("Length in unscaled seconds.")]
            public float Duration;
        }

        [Header("Screen Shake")]
        [Tooltip("One entry per hit level, level one first.")]
        [SerializeField] private HitShakeProfile[] _shakeProfiles =
        {
            new() { Strength = 0.04f, Duration = 0.10f },
            new() { Strength = 0.08f, Duration = 0.14f },
            new() { Strength = 0.13f, Duration = 0.18f },
            new() { Strength = 0.20f, Duration = 0.22f },
            new() { Strength = 0.30f, Duration = 0.28f },
        };

        [Tooltip("Noise sampling speed; higher is more chaotic.")]
        [SerializeField] private float _shakeFrequency = 25f;

        float _stageLeft;
        float _stageRight;
        bool _active;
        Vector3 _positionVelocity;
        float _distanceVelocity;
        float _distance;
        ScreenShake _shake;

        void Awake()
        {
            if (!Camera) Camera = GetComponent<Camera>();
        }

        /// <summary>Starts following, cut straight to the framing of the fighters at <paramref name="x0"/> and <paramref name="x1"/>.</summary>
        /// <param name="stageLeft">Left stage edge; the camera never shows past it.</param>
        /// <param name="stageRight">Right stage edge.</param>
        /// <param name="x0">World X of player one.</param>
        /// <param name="x1">World X of player two.</param>
        public void Bind(float stageLeft, float stageRight, float x0, float x1)
        {
            _stageLeft = stageLeft;
            _stageRight = stageRight;
            _active = true;
            _shake.Clear();

            var frame = Frame(x0, x1);
            _distance = frame.y;
            var cameraTransform = Camera.transform;
            cameraTransform.position = new Vector3(frame.x, _cameraY, _fightPlaneZ - _distance);
            cameraTransform.LookAt(new Vector3(frame.x, _cameraY, _fightPlaneZ));
            _positionVelocity = Vector3.zero;
            _distanceVelocity = 0f;
        }

        /// <summary>Stops following; the camera stays where it is.</summary>
        public void Unbind() => _active = false;

        /// <summary>Shakes with the profile of a hit level.</summary>
        public void ShakeFor(HitLevel level)
        {
            var index = (int)level;
            if (index < 0 || index >= _shakeProfiles.Length) return;
            var profile = _shakeProfiles[index];
            _shake.Kick(profile.Strength, profile.Duration);
        }

        /// <summary>Eases toward the framing of the fighters as rendered this frame, then adds the shake.</summary>
        /// <param name="x0">World X of player one.</param>
        /// <param name="x1">World X of player two.</param>
        public void Render(float x0, float x1)
        {
            if (!_active) return;

            var frame = Frame(x0, x1);
            _distance = Mathf.SmoothDamp(_distance, frame.y, ref _distanceVelocity, _zoomSmoothTime);
            var target = new Vector3(frame.x, _cameraY, _fightPlaneZ - _distance);

            var cameraTransform = Camera.transform;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, target, ref _positionVelocity, _positionSmoothTime);
            cameraTransform.LookAt(new Vector3(cameraTransform.position.x, _cameraY, _fightPlaneZ));

            if (_shake.Advance(Time.unscaledDeltaTime, _shakeFrequency, out var offset))
                cameraTransform.position += new Vector3(offset.x, offset.y, 0f);
        }

        Unity.Mathematics.float2 Frame(float x0, float x1)
        {
            var halfWidthPerDistance = Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * Camera.aspect;
            return CameraFraming.Frame(x0, x1, _horizontalPadding, _minDistance, _maxDistance,
                _stageLeft, _stageRight, halfWidthPerDistance);
        }
    }
}
