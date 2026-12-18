using AYellowpaper.SerializedCollections;
using UnityEngine;

namespace Unwind.Data
{
    /// <summary>Up to 100 poses keyed by their id within the collection; a <see cref="CombatantPoseSheet"/> gives the collection its id.</summary>
    [CreateAssetMenu(fileName = "PoseCollection", menuName = "Unwind/Data/Pose Collection")]
    public class CombatantPoseCollection : ScriptableObject
    {
        /// <summary>Poses keyed by local id (0 to 99).</summary>
        public SerializedDictionary<uint, Pose> poses = new();
    }
}
