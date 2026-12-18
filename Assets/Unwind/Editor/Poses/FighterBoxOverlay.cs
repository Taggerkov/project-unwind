using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Unwind.Data;
using AuthoredBox = Unity.Mathematics.Geometry.MinMaxAABB;

namespace Unwind.Editor.Poses
{
    /// <summary>Draws an authored box as the 2D rectangle the simulation uses (<see cref="PoseBoxBaker.ToFighterBox"/>).</summary>
    internal sealed class FighterBoxOverlay
    {
        private readonly Vector3[] _corners = new Vector3[4];

        /// <summary>Draws the rectangle at zero depth, relative to <paramref name="origin"/>.</summary>
        public void Draw(float3 origin, in AuthoredBox authored, BoxKind kind)
        {
            var box = PoseBoxBaker.ToFighterBox(authored);
            _corners[0] = Point(origin, box.Min.x, box.Min.y);
            _corners[1] = Point(origin, box.Min.x, box.Max.y);
            _corners[2] = Point(origin, box.Max.x, box.Max.y);
            _corners[3] = Point(origin, box.Max.x, box.Min.y);
            Handles.DrawSolidRectangleWithOutline(_corners, BoxColors.FighterFill(kind), BoxColors.FighterOutline(kind));
        }

        /// <summary>A simulation point in authored space: forward is local Z, up is local Y, depth is zero.</summary>
        private static Vector3 Point(float3 origin, float forward, float up) => origin + new float3(0f, up, forward);
    }
}
