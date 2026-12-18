using System.Collections.Generic;
using AYellowpaper.SerializedCollections;
using UnityEngine;
using Unwind.Sim;

namespace Unwind.Data
{
    /// <summary>
    /// Every pose of a character, addressed by global id (see <see cref="PoseIds"/>). Standard collections
    /// use ids below 50; the damage and block collections have one slot per hit level and take precedence
    /// over a standard collection registered under a reserved id.
    /// </summary>
    [CreateAssetMenu(fileName = "PoseSheet", menuName = "Unwind/Data/Pose Sheet")]
    public class CombatantPoseSheet : ScriptableObject
    {
        [SerializeField] private SerializedDictionary<uint, CombatantPoseCollection> _poses = new();
        [SerializeField] private Pose _defaultPose;
        [SerializeField, HideInInspector] private bool _hasDefaultPose;

        [Header("Damage Poses (Hit Levels 1 to 5)")]
        [SerializeField] private CombatantPoseCollection _level1DamagePoses;
        [SerializeField] private CombatantPoseCollection _level2DamagePoses;
        [SerializeField] private CombatantPoseCollection _level3DamagePoses;
        [SerializeField] private CombatantPoseCollection _level4DamagePoses;
        [SerializeField] private CombatantPoseCollection _level5DamagePoses;

        [Header("Block Poses (Hit Levels 1 to 5)")]
        [SerializeField] private CombatantPoseCollection _level1BlockPoses;
        [SerializeField] private CombatantPoseCollection _level2BlockPoses;
        [SerializeField] private CombatantPoseCollection _level3BlockPoses;
        [SerializeField] private CombatantPoseCollection _level4BlockPoses;
        [SerializeField] private CombatantPoseCollection _level5BlockPoses;

        /// <summary>Pose shown when an id names a collection the sheet does not have.</summary>
        public Pose DefaultPose => _defaultPose;

        /// <summary>Whether a default pose was authored.</summary>
        public bool HasDefaultPose => _hasDefaultPose;

        /// <summary>
        /// Looks a pose up by global id. On a miss it returns false with <see cref="DefaultPose"/> when the
        /// collection is absent (or is a reserved slot), and with an empty pose when only the pose is absent.
        /// </summary>
        public bool TryGetPose(uint id, out Pose pose)
        {
            var collection = GetCollection(PoseIds.Collection(id));
            if (!collection)
            {
                pose = _defaultPose;
                return false;
            }
            if (collection.poses.TryGetValue(PoseIds.Local(id), out pose)) return true;
            if (PoseIds.IsReserved(PoseIds.Collection(id))) pose = _defaultPose;
            return false;
        }

        /// <summary>The collection a collection id resolves to, or null.</summary>
        public CombatantPoseCollection GetCollection(uint collectionId)
        {
            if (collectionId is >= PoseIds.DamageCollectionBase and < PoseIds.DamageCollectionBase + PoseIds.HitLevelCount)
                return DamageCollection((HitLevel)(collectionId - PoseIds.DamageCollectionBase));
            if (collectionId is >= PoseIds.BlockCollectionBase and < PoseIds.BlockCollectionBase + PoseIds.HitLevelCount)
                return BlockCollection((HitLevel)(collectionId - PoseIds.BlockCollectionBase));
            return _poses.TryGetValue(collectionId, out var standard) ? standard : null;
        }

        /// <summary>Every reachable pose with its global id, in no particular order.</summary>
        public IEnumerable<(uint Id, Pose Pose)> AllPoses()
        {
            foreach (var (collectionId, collection) in Collections())
            foreach (var (local, pose) in collection.poses)
                if (local < PoseIds.PerCollection)
                    yield return (PoseIds.Global(collectionId, local), pose);
        }

        /// <summary>Every assigned collection with the id it resolves under; shadowed standard entries are left out.</summary>
        public IEnumerable<(uint Id, CombatantPoseCollection Collection)> Collections()
        {
            foreach (var (id, collection) in _poses)
                if (!PoseIds.IsReserved(id) && collection)
                    yield return (id, collection);
            for (uint level = 0; level < PoseIds.HitLevelCount; level++)
            {
                var damage = DamageCollection((HitLevel)level);
                if (damage) yield return (PoseIds.DamageCollectionBase + level, damage);
                var block = BlockCollection((HitLevel)level);
                if (block) yield return (PoseIds.BlockCollectionBase + level, block);
            }
        }

        private CombatantPoseCollection DamageCollection(HitLevel level) => level switch
        {
            HitLevel.One => _level1DamagePoses,
            HitLevel.Two => _level2DamagePoses,
            HitLevel.Three => _level3DamagePoses,
            HitLevel.Four => _level4DamagePoses,
            HitLevel.Five => _level5DamagePoses,
            _ => null,
        };

        private CombatantPoseCollection BlockCollection(HitLevel level) => level switch
        {
            HitLevel.One => _level1BlockPoses,
            HitLevel.Two => _level2BlockPoses,
            HitLevel.Three => _level3BlockPoses,
            HitLevel.Four => _level4BlockPoses,
            HitLevel.Five => _level5BlockPoses,
            _ => null,
        };
    }
}
