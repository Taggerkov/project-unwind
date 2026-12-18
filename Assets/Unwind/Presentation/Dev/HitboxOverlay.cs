using Unity.Collections;
using Unwind.Sim;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>Development overlay that draws the hurtboxes and live hitboxes of the fighters as coloured boxes.</summary>
    public sealed class HitboxOverlay : MonoBehaviour
    {
        [SerializeField] private Material hurtboxMaterial;
        [SerializeField] private Material hitboxMaterial;

        [Tooltip("Box primitive with a MeshRenderer, one unit in size.")]
        [SerializeField] private GameObject hitboxPrefab;

        [Tooltip("Thickness of the drawn boxes along Z; simulation boxes are flat.")]
        [SerializeField] private float boxDepth = 1f;

        const int PoolSize = 100;

        BoxPool _hurtboxes;
        BoxPool _hitboxes;

        void Awake()
        {
            _hurtboxes = new BoxPool("HurtboxPool", hitboxPrefab, hurtboxMaterial, transform, PoolSize);
            _hitboxes = new BoxPool("HitboxPool", hitboxPrefab, hitboxMaterial, transform, PoolSize);
        }

        /// <summary>Starts a new set of boxes.</summary>
        public void Begin()
        {
            _hurtboxes.Begin();
            _hitboxes.Begin();
        }

        /// <summary>Adds the boxes of one fighter, drawn at its depth <paramref name="z"/>.</summary>
        public void Add(NativeArray<Box> hurtboxes, NativeArray<Box> hitboxes, float z)
        {
            _hurtboxes.Add(hurtboxes, z, boxDepth);
            _hitboxes.Add(hitboxes, z, boxDepth);
        }

        /// <summary>Hides the boxes the set did not use.</summary>
        public void End()
        {
            _hurtboxes.End();
            _hitboxes.End();
        }

        /// <summary>Hides every box.</summary>
        public void Hide()
        {
            _hurtboxes.Clear();
            _hitboxes.Clear();
        }
    }
}
