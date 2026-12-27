using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The rectangle a building stands on. People walk to its closest side instead of to one door.</summary>
    public sealed class Footprint
    {
        public Vector3 Center { get; private set; } public Vector3 Right { get; private set; } public Vector3 Forward { get; private set; } public float X { get; private set; } public float Z { get; private set; } public readonly bool Solid;
        /// <summary>Who has to walk around it: one bit for each side, the last one for the wild. The door of a gate leaves out its own people and their allies.</summary>
        public int Shuts = NavGrid.All;
        /// <summary>Whose wall this is. Others can break through it. -1 for everything that is not a wall.</summary>
        public int Side = -1;
        public bool Bars(int side) => Solid && (Shuts >> side & 1) != 0;

        /// <param name="length">For gates, which are longer when they stand at 45 degrees.</param>
        public Footprint(Vector3 position, Quaternion turn, BuildingInfo info, bool solid, float length = 0) { Solid = solid; Lie(position, turn, length > 0 ? length / 2 : info.Foot.x, info.Foot.y); }
        /// <summary>Gives it another place and size. Only while nobody has to walk around it.</summary>
        public void Lie(Vector3 position, Quaternion turn, float x, float z) { var f = turn * Vector3.forward; f.y = 0; f.Normalize(); Forward = f; Right = new Vector3(f.z, 0, -f.x); position.y = 0; Center = position; X = x; Z = z; }
        /// <summary>A part of a larger one, such as the tower beside a gate, the house behind a yard, or the arm of a wall that goes on to a corner. Turn: in degrees, against the whole.</summary>
        public Footprint(Footprint whole, float x, float halfX, float halfZ, int side, float turn = 0, float z = 0) { Solid = whole.Solid; Side = side; var way = Quaternion.LookRotation(whole.Forward) * Quaternion.Euler(0, turn, 0); Lie(whole.Center + way * new Vector3(x, 0, z), way, halfX, halfZ); }

        /// <summary>Do two buildings stand in each other's way? Gap: how far apart they have to be. Ends: how much of the length of both does not count, for walls that meet.</summary>
        public bool Overlaps(Footprint o, float gap = 0, float ends = 0, float otherEnds = 0)
        {
            float x = Mathf.Max(.1f, X - ends), ox = Mathf.Max(.1f, o.X - otherEnds); var d = o.Center - Center; for (int i = 0; i < 4; i++)
            {
                var n = i == 0 ? Right : i == 1 ? Forward : i == 2 ? o.Right : o.Forward; float mine = x * Mathf.Abs(Vector3.Dot(Right, n)) + Z * Mathf.Abs(Vector3.Dot(Forward, n)), other = ox * Mathf.Abs(Vector3.Dot(o.Right, n)) + o.Z * Mathf.Abs(Vector3.Dot(o.Forward, n)); if (Mathf.Abs(Vector3.Dot(d, n)) >= mine + other + gap) return false;
            }
            return true;
        }
        /// <summary>How far two buildings stand apart, from wall to wall.</summary>
        public float Gap(Footprint o)
        {
            if (Overlaps(o)) return 0; float best = float.MaxValue; for (int i = 0; i < 4; i++) { float x = (i & 1) == 0 ? -1 : 1, z = i < 2 ? -1 : 1; best = Mathf.Min(best, Mathf.Min(o.Distance(World(x * X, z * Z)), Distance(o.World(x * o.X, z * o.Z)))); } return best;
        }
        /// <summary>Position along the wall and across it, measured from the middle.</summary>
        public Vector2 Inside(Vector3 p) => Local(p);

        Vector2 Local(Vector3 p) { p.y = 0; p -= Center; return new Vector2(Vector3.Dot(p, Right), Vector3.Dot(p, Forward)); }
        public Vector3 World(float x, float z) => Center + Right * x + Forward * z;
        public float Distance(Vector3 p) { var l = Local(p); return new Vector2(Mathf.Max(0, Mathf.Abs(l.x) - X), Mathf.Max(0, Mathf.Abs(l.y) - Z)).magnitude; }
        public bool Contains(Vector3 p, float margin = 0) { var l = Local(p); return Mathf.Abs(l.x) < X + margin && Mathf.Abs(l.y) < Z + margin; }

        /// <summary>The closest point on the outline, a little away from the wall.</summary>
        public Vector3 Edge(Vector3 p, float margin)
        {
            var l = Local(p); float x = X + margin, z = Z + margin;
            if (Mathf.Abs(l.x) < x && Mathf.Abs(l.y) < z) { if (x - Mathf.Abs(l.x) < z - Mathf.Abs(l.y)) l.x = l.x < 0 ? -x : x; else l.y = l.y < 0 ? -z : z; } else l = new Vector2(Mathf.Clamp(l.x, -x, x), Mathf.Clamp(l.y, -z, z));
            return World(l.x, l.y);
        }

        /// <summary>Places to stand around the building, about two steps apart.</summary>
        public int Slots => Mathf.Max(4, Mathf.RoundToInt(4 * (X + Z) / 1.9f));
        public Vector3 Slot(int i, float margin)
        {
            float w = 2 * (X + margin), d = 2 * (Z + margin), t = (i + .5f) / Slots * 2 * (w + d);
            return t < w ? World(-w / 2 + t, d / 2) : (t -= w) < d ? World(w / 2, d / 2 - t) : (t -= d) < w ? World(w / 2 - t, -d / 2) : World(-w / 2, -d / 2 + t - w);
        }

        /// <summary>How far outside of the walls a point lies; negative inside.</summary>
        public float Outside(Vector3 p) { var l = Local(p); return Mathf.Max(Mathf.Abs(l.x) - X, Mathf.Abs(l.y) - Z); }
        /// <summary>Does this walk touch the building? Someone who leans at the wall may walk away from it.</summary>
        public bool Hinders(Vector3 a, Vector3 b, float margin) => Crosses(a, b, Mathf.Max(0, Mathf.Min(margin, Mathf.Min(Outside(a), Outside(b)) - .03f)));

        public bool Crosses(Vector3 a, Vector3 b, float margin)
        {
            Vector2 p = Local(a), q = Local(b), v = q - p; float t0 = 0, t1 = 1;
            for (int i = 0; i < 2; i++)
            {
                float half = (i == 0 ? X : Z) + margin; if (Mathf.Abs(v[i]) < 1e-5f) { if (Mathf.Abs(p[i]) >= half) return false; continue; }
                float u = (-half - p[i]) / v[i], w = (half - p[i]) / v[i]; if (u > w) (u, w) = (w, u); t0 = Mathf.Max(t0, u); t1 = Mathf.Min(t1, w); if (t0 >= t1) return false;
            }
            return true;
        }

        /// <summary>Adds the corners needed to walk around the building from a to b, and b itself.</summary>
        public void Around(Vector3 a, Vector3 b, List<Vector3> path)
        {
            const float m = 1; if (Solid && Crosses(a, b, m * .8f))
            {
                float best = float.MaxValue; Vector3 c1 = default, c2 = default;
                Vector3 Corner(int i) => World((i == 0 || i == 3 ? -1 : 1) * (X + m), (i < 2 ? 1 : -1) * (Z + m));
                for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s++)
                {
                    Vector3 c = Corner(i), d = s == 0 ? c : Corner((i + s + 4) % 4); if (Crosses(a, c, m * .8f) || Crosses(d, b, m * .8f)) continue;
                    float l = (c - a).magnitude + (d - c).magnitude + (b - d).magnitude; if (l < best) { best = l; c1 = c; c2 = d; }
                }
                if (best < float.MaxValue) { path.Add(c1); if (c2 != c1) path.Add(c2); }
            }
            path.Add(b);
        }
    }
}
