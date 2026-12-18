using UnityEngine;
using UnityEngine.UI;

namespace Unwind.Presentation
{
    /// <summary>
    /// A two-layer health bar: a bar at the current health and a gold bar that, once the fighter
    /// leaves hitstun, waits a moment and then drains to meet it. A new hit stops the drain. Each bar
    /// owns a copy of the material so bars animate independently.
    /// </summary>
    public sealed class HealthBar : MonoBehaviour
    {
        [Tooltip("Health bar material; copied at start so each bar has its own.")]
        [SerializeField] private Material healthBarMaterial;

        [SerializeField] private Image image;

        [Header("Catch-up")]
        [Tooltip("Unscaled seconds after hitstun ends before the gold bar moves.")]
        [SerializeField] private float _catchupDelay = 0.8f;

        [Tooltip("Speed of the gold bar, in bar fractions per unscaled second.")]
        [SerializeField] private float _catchupSpeed = 0.25f;

        static readonly int HealthId = Shader.PropertyToID("_Health");
        static readonly int CatchupId = Shader.PropertyToID("_HealthCatchup");

        Material _material;
        float _health = 1f;
        float _catchup = 1f;
        float _delayLeft;
        bool _draining;
        bool _inHitstun;

        void OnValidate() => image = GetComponent<Image>();

        void Awake()
        {
            _material = Instantiate(healthBarMaterial);
            image.material = _material;
            WriteHealth();
            WriteCatchup();
        }

        internal void Layout(RectTransform root, bool right)
        {
            CombatHud.Position(image.rectTransform, root, right ? 1430 : 490, 80, 700, 32);
            image.enabled = true;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            if (right) image.rectTransform.localScale = new Vector3(-1,1,1);
            _material.SetColor("_FilledColor", right ? new Color32(64,159,230,255) : new Color32(234,62,82,255));
            _material.SetColor("_DepletingColor", DuelGraphic.Gold);
            _material.SetColor("_DepletedColor", new Color32(43,30,44,255));
        }

        void OnDestroy()
        {
            if (_material) Destroy(_material);
        }

        /// <summary>Sets both bars to <paramref name="fraction"/> at once and stops any drain.</summary>
        public void SetInstant(float fraction, bool inHitstun)
        {
            _health = _catchup = Mathf.Clamp01(fraction);
            _inHitstun = inHitstun;
            _draining = false;
            WriteHealth();
            WriteCatchup();
        }

        /// <summary>Moves the green bar to <paramref name="fraction"/> after a hit and stops the drain until hitstun ends.</summary>
        public void ShowHit(float fraction)
        {
            _health = Mathf.Clamp01(fraction);
            _draining = false;
            WriteHealth();
        }

        /// <summary>Follows the fighter's hitstun; leaving it starts the delayed drain.</summary>
        public void TrackStun(bool inHitstun)
        {
            if (_inHitstun && !inHitstun)
            {
                _draining = true;
                _delayLeft = _catchupDelay;
            }
            _inHitstun = inHitstun;
        }

        /// <summary>Advances the drain by <paramref name="deltaSeconds"/> of unscaled time.</summary>
        public void Tick(float deltaSeconds)
        {
            if (!_draining) return;
            _delayLeft -= deltaSeconds;
            if (_delayLeft > 0f) return;

            _catchup = Mathf.MoveTowards(_catchup, _health, _catchupSpeed * deltaSeconds);
            if (_catchup <= _health + Mathf.Epsilon)
            {
                _catchup = _health;
                _draining = false;
            }
            WriteCatchup();
        }

        void WriteHealth() => _material.SetFloat(HealthId, _health);

        void WriteCatchup() => _material.SetFloat(CatchupId, _catchup);
    }
}
