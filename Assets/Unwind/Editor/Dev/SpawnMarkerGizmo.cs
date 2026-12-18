using UnityEditor;
using UnityEngine;
using Unwind.App;

namespace Unwind.Editor.Dev
{
    /// <summary>Draws the axes of both spawn points of a <see cref="CombatantSpawnMarker"/>, and their names.</summary>
    internal static class SpawnMarkerGizmo
    {
        static readonly GUIStyle Style = new() { normal = { textColor = Color.yellow } };

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected)]
        static void Draw(CombatantSpawnMarker marker, GizmoType gizmoType)
        {
            if (!marker.enabled) return;
            var axes = (gizmoType & GizmoType.NonSelected) != 0;
            for (var slot = 0; slot < 2; slot++)
            {
                var point = marker.SpawnPoint(slot);
                if (!point) continue;
                if (axes) DrawAxes(point);
                Handles.Label(point.position, point.name, Style);
            }
        }

        static void DrawAxes(Transform point)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(point.position, point.right);
            Gizmos.color = Color.green;
            Gizmos.DrawRay(point.position, point.up);
            Gizmos.color = Color.blue;
            Gizmos.DrawRay(point.position, point.forward);
        }
    }
}
