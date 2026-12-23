using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The ground around a box with half sides X and Z: closer to it than Far, but not closer than Near.</summary>
    public readonly struct Reach : System.IEquatable<Reach>
    {
        public readonly Vector3 At, Right; public readonly float X, Z, Far, Near;
        public Reach(Vector3 at, Vector3 right, float x, float z, float far, float near = 0) { At = at; Right = right; X = x; Z = z; Far = far; Near = near; }
        public bool Equals(Reach o) => At.Equals(o.At) && Right.Equals(o.Right) && X == o.X && Z == o.Z && Far == o.Far && Near == o.Near;
        /// <summary>Clearly inside. The edge itself does not count.</summary>
        public bool Holds(Vector3 p) { float dx = p.x - At.x, dz = p.z - At.z, x = Mathf.Max(0, Mathf.Abs(dx * Right.x + dz * Right.z) - X), z = Mathf.Max(0, Mathf.Abs(dz * Right.x - dx * Right.z) - Z), d = Mathf.Sqrt(x * x + z * z); return d < Far - .05f && d > Near + (Near > 0 ? .05f : -1); }
    }

    /// <summary>A line on the ground around an area, with a glow on the side that belongs to it. It follows the hills and floats on the sea.</summary>
    public sealed class RangeRing
    {
        const int Count = 176; static readonly float[] Back = { 0, 0, 0, .3f, 1 }, Strong = { 1, 1, .3f, .16f, 0 };
        public readonly GameObject Body; readonly Mesh mesh; readonly Renderer look; readonly Vector3[] points = new Vector3[Count * 5], sides = new Vector3[Count * 5]; readonly Color32[] colors = new Color32[Count * 5]; (Reach of, bool hole, int crowd) known;
        /// <summary>How many lines had to be worked out so far, for the tests.</summary>
        public static int Drawn;

        public RangeRing(Transform parent)
        {
            mesh = new Mesh { name = "Range" }; mesh.MarkDynamic(); var t = new int[Count * 18]; int n = 0; for (int i = 0; i < Count; i++) for (int k = 0; k < 5; k++) { if (k is 1 or 4) continue; int a = i * 5 + k, b = (i + 1) % Count * 5 + k; t[n++] = a; t[n++] = b; t[n++] = a + 1; t[n++] = b; t[n++] = b + 1; t[n++] = a + 1; }
            mesh.vertices = points; mesh.normals = sides; mesh.colors32 = colors; mesh.triangles = t; Body = MeshKit.Object("Range", parent, mesh, Vector3.one, null); look = Body.GetComponent<Renderer>(); look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        /// <summary>Hole: the inner edge, where things are too close; its glow lies outside. Others: areas of the same kind. What lies inside of them stays invisible, so all together have one outline. Crowd: any number that changes when they do.</summary>
        public void Show(IslandMap map, in Reach of, bool hole, Material paint, List<Reach> others = null, int crowd = 0)
        {
            if (!Body.activeSelf) Body.SetActive(true); if (look.sharedMaterial != paint) look.sharedMaterial = paint; if (hole == known.hole && crowd == known.crowd && of.Equals(known.of)) return; known = (of, hole, crowd); Drawn++; var (at, right, x, z, far) = (of.At, of.Right, of.X, of.Z, hole ? of.Near : of.Far); var forward = new Vector3(-right.z, 0, right.x); float glow = Mathf.Clamp(far * .2f, 1.5f, 7) * (hole ? -1 : 1), arc = far * Mathf.PI / 2, all = 4 * (arc + x + z);
            for (int i = 0; i < Count; i++)
            {
                float s = all * i / Count; int q = 0; float edge; while (true) { edge = q % 2 == 0 ? 2 * x : 2 * z; if (s <= arc + edge || q == 3) break; s -= arc + edge; q++; }
                float turn = q * Mathf.PI / 2 + Mathf.Min(s, arc) / far, cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), along = Mathf.Max(0, s - arc), px = (q is 0 or 3 ? x : -x) + cos * far - sin * along, pz = (q < 2 ? z : -z) + sin * far + cos * along; var side = right * cos + forward * sin; var edgeAt = at + right * px + forward * pz; bool inner = false; if (others != null) foreach (var o in others) if (o.Holds(edgeAt)) { inner = true; break; }
                for (int k = 0; k < 5; k++) { var p = edgeAt - side * (glow * Back[k]); float h = map.HeightAt(p); p.y = h > .25f ? h + .32f : .6f; points[i * 5 + k] = p; sides[i * 5 + k] = k == 0 ? side : Vector3.zero; colors[i * 5 + k] = new Color32(255, 255, 255, (byte)(inner ? 0 : 255 * Strong[k])); }
            }
            mesh.vertices = points; mesh.normals = sides; mesh.colors32 = colors; mesh.RecalculateBounds();
        }
        public void Hide() { if (Body.activeSelf) Body.SetActive(false); }
    }
}
