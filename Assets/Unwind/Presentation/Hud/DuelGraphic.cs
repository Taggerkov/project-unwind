using UnityEngine;
using UnityEngine.UI;

namespace Unwind.Presentation
{
    /// <summary>Mirrored gilt frames in canvas coordinates. Single mesh, no per-frame sprites.</summary>
    internal sealed class DuelGraphic : Graphic
    {
        static readonly Color32 Ink = new(16, 13, 26, 245);
        static readonly Color32 Bronze = new(137, 92, 54, 255);
        internal static readonly Color32 Gold = new(250, 212, 145, 255);
        internal static readonly Color32 Ice = new(144, 227, 255, 255);
        readonly float[] _stamina = { 1, 1 };
        readonly bool[] _guarded = new bool[2];
        bool _mirror;

        internal void Meter(int slot, float fraction, bool guarded)
        {
            if (_stamina[slot] == fraction && _guarded[slot] == guarded) return;
            _stamina[slot] = fraction;
            _guarded[slot] = guarded;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            _mirror = false;
            Quad(v, 0, -18, 1920, 200, new Color32(9, 7, 18, 220), new Color32(9, 7, 18, 0));
            for (int i = 0; i < 2; i++)
            {
                _mirror = i == 1;
                Quad(v, 84, 55, 859, 105, Gold, Bronze);
                Quad(v, 85, 58, 856, 102, Ink, Ink);
                Quad(v, 101, 101, 840, 135, Ink, Ink);
                Quad(v, 128, 132, 833, 134, Bronze, Gold);
                Diamond(v, 856, 80, 21, 25, Bronze);
                Diamond(v, 856, 80, 15, 20, Gold);
                Diamond(v, 856, 80, 10, 15, Ink);
                Diamond(v, 87, 80, 62, 70, Ink);
                Diamond(v, 87, 80, 56, 64, Gold);
                Diamond(v, 87, 80, 53, 60, Bronze);
                Diamond(v, 87, 80, 49, 56, Ink);
                Diamond(v, 87, 80, 43, 48, i == 0 ? new Color32(122, 26, 43, 255) : new Color32(25, 68, 122, 255));
                Diamond(v, 87, 48, 5, 8, Gold);
                Diamond(v, 87, 112, 5, 8, Gold);
                Quad(v, 142, 110, 650, 124, new Color32(57,48,57,255), Ink);
                var tint = _stamina[i] < .1f ? new Color32(255,97,68,255) : _guarded[i] ? Ice : Gold;
                Quad(v, 142, 110, 142 + 508 * _stamina[i], 124, tint, Color.Lerp(tint, Ink, .36f));
                for (int n = 1; n < 10; n++)
                {
                    float x = 142 + n * 50.8f;
                    Quad(v, x - 1, 110, x + 1, 124, Ink, Ink);
                }
                for (int win = 0; win < 2; win++)
                {
                    int x = 758 + 46 * win;
                    Diamond(v, x, 118, 17, 17, Gold);
                    Diamond(v, x, 118, 14, 14, Ink);
                }
            }
            _mirror = false;
            Diamond(v, 960, 82, 100, 91, Ink);
            Diamond(v, 960, 82, 94, 86, Bronze);
            Diamond(v, 960, 82, 90, 83, Gold);
            Diamond(v, 960, 82, 87, 80, Ink);
            Diamond(v, 960, 82, 78, 71, new Color32(42,32,46,255));
            Diamond(v, 960, 31, 6, 10, Gold);
            Diamond(v, 960, 135, 6, 10, Gold);
        }

        void Point(VertexHelper v, float x, float y, Color32 c) =>
            v.AddVert(new Vector3(_mirror ? 1920-x : x, -y), c, Vector2.zero);

        void Quad(VertexHelper v, float x, float y, float right, float bottom, Color32 top, Color32 lower)
        {
            Point(v,x,y,top);
            Point(v,right,y,top);
            Point(v,right,bottom,lower);
            Point(v,x,bottom,lower);
            Join(v);
        }

        void Diamond(VertexHelper v, float x, float y, float w, float h, Color32 c)
        {
            Point(v,x,y-h,c);
            Point(v,x+w,y,c);
            Point(v,x,y+h,c);
            Point(v,x-w,y,c);
            Join(v);
        }

        static void Join(VertexHelper v)
        {
            int n = v.currentVertCount - 4;
            v.AddTriangle(n,n+1,n+2);
            v.AddTriangle(n,n+2,n+3);
        }
    }
}
