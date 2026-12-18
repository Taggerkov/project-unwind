using UnityEngine;

namespace Unwind.UI
{
    /// <summary>The data asset a selectable stands for, assigned in the inspector.</summary>
    public sealed class UIMetadata : MonoBehaviour
    {
        [SerializeField] private ScriptableObject value;

        /// <summary>The data asset; null for a placeholder.</summary>
        public ScriptableObject Value => value;
    }
}
