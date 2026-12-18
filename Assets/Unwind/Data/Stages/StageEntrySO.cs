using Eflatun.SceneReference;
using UnityEngine;

namespace Unwind.Data
{
    /// <summary>A playable stage: the scene loaded for it.</summary>
    [CreateAssetMenu(fileName = "StageEntry", menuName = "Unwind/Data/Stage Entry")]
    public class StageEntrySO : ScriptableObject
    {
        /// <summary>Scene holding the stage environment and its spawn marker.</summary>
        public SceneReference sceneReference;
    }
}
