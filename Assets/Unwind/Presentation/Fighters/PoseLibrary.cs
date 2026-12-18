using System.Collections.Generic;
using Unwind.Data;
using UnityEngine;

namespace Unwind.Presentation
{
    /// <summary>The poses of one sheet bound to one rig, resolved once per pose id.</summary>
    public sealed class PoseLibrary
    {
        readonly CombatantPoseSheet _sheet;
        readonly PoseRig _rig;
        readonly Dictionary<uint, BoundPose> _poses = new();

        /// <summary>Binds every reachable pose of <paramref name="sheet"/> to <paramref name="rig"/>.</summary>
        public PoseLibrary(CombatantPoseSheet sheet, PoseRig rig)
        {
            _sheet = sheet;
            _rig = rig;
            foreach (var (id, _) in sheet.AllPoses()) Get(id);
        }

        /// <summary>
        /// The pose with a global id, with the fallback of <see cref="CombatantPoseSheet.TryGetPose"/>: the
        /// default pose when the collection is absent or reserved, an empty pose when only the pose is absent.
        /// A miss is reported once per id.
        /// </summary>
        public BoundPose Get(uint id)
        {
            if (_poses.TryGetValue(id, out var bound)) return bound;
            if (!_sheet.TryGetPose(id, out var pose))
                Debug.LogWarning($"Pose with ID {id} not found in pose sheet {_sheet.name}.", _rig);
            bound = _rig.Bind(pose.Bones);
            _poses.Add(id, bound);
            return bound;
        }
    }
}
