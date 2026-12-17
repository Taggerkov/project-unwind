using Unity.Collections;
using Unwind.Sim;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>
    /// A fixed number of box objects drawing world boxes. Each frame of drawing is <see cref="Begin"/>,
    /// any number of <see cref="Add"/>, <see cref="End"/>; boxes beyond the pool size are not drawn.
    /// </summary>
    public sealed class BoxPool
    {
        readonly Transform[] _boxes;
        int _shown;
        int _next;

        /// <summary>Creates <paramref name="size"/> inactive copies of <paramref name="prefab"/> under a new child of <paramref name="parent"/>.</summary>
        public BoxPool(string name, GameObject prefab, Material material, Transform parent, int size)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            _boxes = new Transform[size];
            for (var i = 0; i < size; i++)
            {
                var box = Object.Instantiate(prefab, root);
                box.GetComponent<MeshRenderer>().sharedMaterial = material;
                box.SetActive(false);
                _boxes[i] = box.transform;
            }
        }

        /// <summary>Starts a new set of boxes.</summary>
        public void Begin() => _next = 0;

        /// <summary>Draws <paramref name="boxes"/> centred at depth <paramref name="z"/>, <paramref name="depth"/> deep.</summary>
        public void Add(NativeArray<Box> boxes, float z, float depth)
        {
            for (var i = 0; i < boxes.Length && _next < _boxes.Length; i++, _next++)
            {
                var box = boxes[i];
                var target = _boxes[_next];
                var centre = (box.Min + box.Max) * 0.5f;
                var size = box.Max - box.Min;
                target.position = new Vector3(centre.x, centre.y, z);
                target.localScale = new Vector3(size.x, size.y, depth);
                if (_next >= _shown) target.gameObject.SetActive(true);
            }
        }

        /// <summary>Hides the objects the set did not use.</summary>
        public void End()
        {
            for (var i = _next; i < _shown; i++) _boxes[i].gameObject.SetActive(false);
            _shown = _next;
        }

        /// <summary>Hides every box.</summary>
        public void Clear()
        {
            Begin();
            End();
        }
    }
}
