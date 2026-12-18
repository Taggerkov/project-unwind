using UnityEngine;

namespace Unwind.App
{
    /// <summary>Placed in a stage scene: the spawn points of both fighters. Their positions place the fighters and their rotations turn them.</summary>
    public sealed class CombatantSpawnMarker : MonoBehaviour
    {
        [Tooltip("Spawn point of player one.")]
        [SerializeField] private GameObject combatant0SpawnMarker;

        [Tooltip("Spawn point of player two.")]
        [SerializeField] private GameObject combatant1SpawnMarker;

        /// <summary>The spawn point of a slot (0 is player one), or null when unassigned.</summary>
        public Transform SpawnPoint(int slot)
        {
            var marker = slot == 0 ? combatant0SpawnMarker : combatant1SpawnMarker;
            return marker ? marker.transform : null;
        }

        private void OnValidate()
        {
            if (!combatant0SpawnMarker) Debug.LogWarning($"{nameof(CombatantSpawnMarker)} on {name}: player one's spawn point is not set.", this);
            if (!combatant1SpawnMarker) Debug.LogWarning($"{nameof(CombatantSpawnMarker)} on {name}: player two's spawn point is not set.", this);
        }
    }
}
