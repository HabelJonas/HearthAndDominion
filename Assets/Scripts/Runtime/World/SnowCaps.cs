using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The snow on roofs, walls and fences: a second mesh for every model of a building, worked out from the model itself. Whatever the sky can see gets a cushion with round edges, thick on wide roofs and thin on a beam, and icicles hang from the eaves. It carries the same marks as the model, so it is built and falls apart together with it.
    /// Its corners lie on the model. The normal says where the snow moves them, and the colour how well it holds there against the wind (red), how bright it is (green) and whether it is an icicle (blue).</summary>
    public static class SnowCaps
    {
        sealed class Shape { public Vector3[] At, Move; public Color32[] Paint; public Vector2[] Piece, SpotXZ, SpotY; }
        sealed class Cap { public Task<Shape> Work; public Mesh Mesh; public bool Done; }
        static readonly Dictionary<Mesh, Cap> caps = new();

        /// <summary>The snow for this model. Nothing while it is still being worked out in the background, or when no snow stays on it.</summary>
        public static Mesh For(Mesh model, Material[] paint)
        {
            if (!caps.TryGetValue(model, out var c) || c.Done && c.Work == null)
            {
                var stone = new List<int>(); var fire = new List<int>(); for (int s = 0; s < model.subMeshCount; s++) (s < paint.Length && paint[s] && paint[s].name.StartsWith("HD_Glow") ? fire : stone).AddRange(model.GetTriangles(s));
                var w = new Worker { V = model.vertices, N = model.normals, T = stone.ToArray(), Fire = fire.ToArray(), Piece = Full(model.uv, model.vertexCount), SpotXZ = Full(model.uv2, model.vertexCount), SpotY = Full(model.uv3, model.vertexCount) }; caps[model] = c = new Cap { Work = Task.Run(w.Run) }; return null;
            }
            if (c.Done) return c.Mesh; if (!c.Work.IsCompleted) return null; c.Done = true; if (c.Work.IsFaulted) { Debug.LogException(c.Work.Exception); return null; } var r = c.Work.Result; if (r.At.Length == 0) return null;
            var m = c.Mesh = new Mesh { name = model.name + " snow", hideFlags = HideFlags.DontSave, indexFormat = r.At.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.vertices = r.At; m.SetNormals(r.Move); m.colors32 = r.Paint; m.uv = r.Piece; m.uv2 = r.SpotXZ; m.uv3 = r.SpotY; var t = new int[r.At.Length]; for (int i = 0; i < t.Length; i++) t[i] = i; m.triangles = t; var b = model.bounds; b.Expand(1.2f); m.bounds = b; m.UploadMeshData(true); return m;
        }
        static Vector2[] Full(Vector2[] uv, int n) => uv.Length == n ? uv : new Vector2[n];

        sealed class Worker
        {
            struct Face { public int A, B, C, Src; public Vector3 N; public float Size; }
            public Vector3[] V, N; public int[] T, Fire; public Vector2[] Piece, SpotXZ, SpotY;
            const float Cell = .75f, Least = .40f; // steeper than 66 degrees nothing stays
            readonly List<Vector3> at = new(), move = new(), place = new(); readonly List<Color32> paint = new(); readonly List<int> from = new(), group = new(); readonly Dictionary<(int, int, int), int> ids = new(); List<int>[] grid; Vector3 low; int wide, deep; byte[] hold;

            public Shape Run()
            {
                low = Vector3.one * 1e9f; var high = -low; foreach (int i in T) { low = Vector3.Min(low, V[i]); high = Vector3.Max(high, V[i]); } wide = Mathf.CeilToInt((high.x - low.x) / Cell) + 1; deep = Mathf.CeilToInt((high.z - low.z) / Cell) + 1; if (T.Length > 0) Cover(); return new Shape { At = at.ToArray(), Move = move.ToArray(), Paint = paint.ToArray(), Piece = Pick(Piece), SpotXZ = Pick(SpotXZ), SpotY = Pick(SpotY) };
            }
            Vector2[] Pick(Vector2[] uv) { var r = new Vector2[from.Count]; for (int i = 0; i < r.Length; i++) r[i] = uv[from[i]]; return r; }
            bool Flies(int i) => SpotY[i].y > 0; // cloth on a pole
            int Id(Vector3 p) { var k = (Mathf.RoundToInt(p.x * 50), Mathf.RoundToInt(p.y * 50), Mathf.RoundToInt(p.z * 50)); if (!ids.TryGetValue(k, out int i)) { ids[k] = i = place.Count; place.Add(p); group.Add(i); } return i; }
            int Root(int i) { while (group[i] != i) i = group[i] = group[group[i]]; return i; }
            static long Key(int a, int b) => a < b ? (long)a << 32 | (uint)b : (long)b << 32 | (uint)a;

            /// <summary>All faces sorted by where they are, seen from above.</summary>
            void Sort()
            {
                grid = new List<int>[wide * deep]; for (int t = 0; t < T.Length; t += 3)
                {
                    Vector3 a = V[T[t]], b = V[T[t + 1]], c = V[T[t + 2]]; var n = Vector3.Cross(b - a, c - a); if (Mathf.Abs(n.y) < n.magnitude * .03f || Flies(T[t])) continue; int x0 = (int)((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - low.x) / Cell), x1 = (int)((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - low.x) / Cell), z0 = (int)((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - low.z) / Cell), z1 = (int)((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - low.z) / Cell);
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) (grid[z * wide + x] ??= new List<int>()).Add(t);
                }
            }
            /// <summary>How many faces lie above this place. None: the sky sees it. An odd number: it is inside of something that stands here. An even one: there is air between it and what is above, like under a porch.</summary>
            int Above(Vector3 p)
            {
                int count = 0; var l = grid[Mathf.Clamp((int)((p.z - low.z) / Cell), 0, deep - 1) * wide + Mathf.Clamp((int)((p.x - low.x) / Cell), 0, wide - 1)]; if (l == null) return 0; foreach (int t in l)
                {
                    Vector3 a = V[T[t]], b = V[T[t + 1]], c = V[T[t + 2]]; if (a.y < p.y && b.y < p.y && c.y < p.y) continue; float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z), u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d, v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d; if (u >= 0 && v >= 0 && u + v <= 1 && u * a.y + v * b.y + (1 - u - v) * c.y > p.y + .05f) count++;
                }
                return count;
            }

            /// <summary>Wide areas get more corners, so that the snow on them can swell and thin out. Two faces always agree about the edge between them.</summary>
            List<Face> Split(List<Face> faces, float[] area)
            {
                bool Long(int a, int b) { float s = area[Root(a)]; if (s < 5) return false; float l = Mathf.Clamp(Mathf.Sqrt(s) / 7, 1.25f, 2.6f); return (place[a] - place[b]).sqrMagnitude > l * l; } int Mid(int a, int b) { int m = Id((place[a] + place[b]) / 2), r = Root(a); if (Root(m) != r) group[Root(m)] = r; return m; }
                for (int round = 0; round < 6; round++)
                {
                    var next = new List<Face>(faces.Count * 2); bool any = false; foreach (var f in faces)
                    {
                        int a = f.A, b = f.B, c = f.C; bool ab = Long(a, b), bc = Long(b, c), ca = Long(c, a); int n = (ab ? 1 : 0) + (bc ? 1 : 0) + (ca ? 1 : 0); if (n == 0) { next.Add(f); continue; } any = true;
                        void Add(int x, int y, int z) { if (x != y && y != z && x != z) { var g = f; g.A = x; g.B = y; g.C = z; g.Size = Vector3.Cross(place[y] - place[x], place[z] - place[x]).magnitude / 2; next.Add(g); } }
                        if (n == 3) { int x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); Add(a, x, z); Add(x, b, y); Add(z, y, c); Add(x, y, z); continue; }
                        while (n == 1 ? !ab : ca) { (a, b, c) = (b, c, a); (ab, bc, ca) = (bc, ca, ab); } // one long edge: from a to b. Two of them: they meet at b
                        if (n == 1) { int x = Mid(a, b); Add(a, x, c); Add(x, b, c); } else { int x = Mid(a, b), y = Mid(b, c); Add(x, b, y); Add(a, x, y); Add(a, y, c); }
                    }
                    faces = next; if (!any) break;
                }
                return faces;
            }

            void Cover()
            {
                Sort(); var hot = new List<(Vector3 at, float around)>(); for (int t = 0; t < Fire.Length; t += 3) { Vector3 a = V[Fire[t]], b = V[Fire[t + 1]], c = V[Fire[t + 2]], n = Vector3.Cross(b - a, c - a); float size = n.magnitude / 2, rise = Mathf.Abs(n.y) / Mathf.Max(n.magnitude, 1e-6f); if (size > .12f && rise > .1f && rise < .97f) hot.Add(((a + b + c) / 3, 1 + 1.6f * Mathf.Sqrt(size))); } // flames are slanted, windows and lamps are not
                var faces = new List<Face>(); for (int t = 0; t < T.Length; t += 3)
                {
                    int ia = T[t]; Vector3 a = V[ia], b = V[T[t + 1]], c = V[T[t + 2]], n = Vector3.Cross(b - a, c - a); float size = n.magnitude / 2; if (size < .004f || Flies(ia)) continue; n /= size * 2; if (n.y < 0) n = -n; if (n.y < Least) continue; int x = Id(a), y = Id(b), z = Id(c); if (x == y || y == z || x == z) continue; faces.Add(new Face { A = x, B = y, C = z, N = n, Size = size, Src = ia }); group[Root(x)] = Root(y); group[Root(y)] = Root(z);
                }
                // which faces hang together, how large they are, and from where to where they rise
                var area = new float[place.Count]; foreach (var f in faces) area[Root(f.A)] += f.Size; faces = Split(faces, area); int count = place.Count; area = new float[count]; foreach (var f in faces) area[Root(f.A)] += f.Size; var foot = new float[count]; var head = new float[count]; for (int i = 0; i < count; i++) { foot[i] = 1e9f; head[i] = -1e9f; } for (int i = 0; i < count; i++) { int r = Root(i); foot[r] = Mathf.Min(foot[r], place[i].y); head[r] = Mathf.Max(head[r], place[i].y); }
                var roofed = new float[count]; var asked = new float[count]; var kept = new List<Face>(faces.Count); foreach (var f in faces)
                {
                    Vector3 a = place[f.A], b = place[f.B], c = place[f.C], m = (a + b + c) / 3; bool open = Above(m) == 0; foreach (int k in new[] { f.A, f.B, f.C }) { int over = Above(Vector3.Lerp(place[k], m, .2f)); asked[k]++; if (over == 0) open = true; else if (over % 2 == 0) roofed[k]++; }
                    if (!open) continue; bool warm = false; foreach (var (h, r) in hot) if ((h - m).sqrMagnitude < r * r) { warm = true; break; } if (!warm) kept.Add(f);
                }
                // where the snow ends
                var edges = new Dictionary<long, int>(); foreach (var f in kept) foreach (var k in new[] { Key(f.A, f.B), Key(f.B, f.C), Key(f.C, f.A) }) edges[k] = edges.TryGetValue(k, out int e) ? e + 1 : 1; var up = new Vector3[count]; var rim = new Vector3[count]; var room = new float[count]; for (int i = 0; i < count; i++) room[i] = 9; foreach (var f in kept)
                {
                    up[f.A] += f.N * f.Size; up[f.B] += f.N * f.Size; up[f.C] += f.N * f.Size; Side(f.A, f.B, f.C); Side(f.B, f.C, f.A); Side(f.C, f.A, f.B);
                    void Side(int a, int b, int c) { var along = place[b] - place[a]; float l = along.magnitude; room[a] = Mathf.Min(room[a], l); room[b] = Mathf.Min(room[b], l); if (edges[Key(a, b)] != 1) return; var o = Vector3.Cross(along, f.N).normalized; if (Vector3.Dot(o, place[c] - place[a]) > 0) o = -o; rim[a] += o; rim[b] += o; }
                }
                var top = new Vector3[count]; var outer = new Vector3[count]; var lift = new float[count]; hold = new byte[count]; for (int i = 0; i < count; i++)
                {
                    if (up[i] == Vector3.zero) continue; int r = Root(i); var p = place[i]; float flat = up[i].normalized.y, swell = Noise.Gradient(p.x * .42f + p.y * .23f, p.z * .42f - p.y * .31f, 5), high = Mathf.InverseLerp(foot[r], head[r], p.y), steep = Mathf.InverseLerp(.93f, .55f, flat);
                    float thick = Mathf.Clamp(.055f + .034f * Mathf.Sqrt(area[r]), .06f, .30f) * Mathf.Lerp(1, .55f, steep) * (1 + .5f * swell) * Mathf.Lerp(1.15f, .8f, high * steep); if (p.y - low.y < 1.6f) thick = Mathf.Min(thick, .15f); if (asked[i] > 0) thick *= 1 - Mathf.Clamp01(roofed[i] / asked[i] * 1.6f); lift[i] = thick; hold[i] = (byte)(255 * Mathf.Clamp01(Mathf.Lerp(1, Mathf.Lerp(.84f, .47f, high * high), steep)));
                    if (rim[i].sqrMagnitude < .01f) continue; var o = rim[i].normalized; top[i] = -o * Mathf.Min(.13f, room[i] * .28f); outer[i] = o * Mathf.Min(.06f, room[i] * .12f); lift[i] = thick * .84f;
                }
                foreach (var f in kept)
                {
                    float tone = .955f + .045f * Dice(f.A, f.C); foreach (int k in new[] { f.A, f.B, f.C }) Put(k, top[k] + Vector3.up * lift[k], tone, f.Src); Rim(f.A, f.B, f.Src, f.N); Rim(f.B, f.C, f.Src, f.N); Rim(f.C, f.A, f.Src, f.N);
                }
                void Rim(int a, int b, int src, Vector3 n)
                {
                    if (edges[Key(a, b)] != 1 || lift[a] < .012f && lift[b] < .012f) return; Vector3 la = outer[a] - Vector3.up * .02f, lb = outer[b] - Vector3.up * .02f, ma = outer[a] + Vector3.up * lift[a] * .5f, mb = outer[b] + Vector3.up * lift[b] * .5f, ta = top[a] + Vector3.up * lift[a], tb = top[b] + Vector3.up * lift[b];
                    Put(a, la, .82f, src); Put(b, lb, .82f, src); Put(b, mb, .82f, src); Put(a, la, .82f, src); Put(b, mb, .82f, src); Put(a, ma, .82f, src); Put(a, ma, .93f, src); Put(b, mb, .93f, src); Put(b, tb, .93f, src); Put(a, ma, .93f, src); Put(b, tb, .93f, src); Put(a, ta, .93f, src);
                    var along = place[b] - place[a]; float l = along.magnitude; if (l < .45f || Mathf.Abs(along.y) > l * .25f || place[a].y - low.y < 1.9f) return; var o = (rim[a] + rim[b]).normalized; if (o.y > -.05f && n.y < .9f || n.y > .985f && Dice(a, b) > .4f) return; // icicles hang where the water runs to
                    for (float x = .1f + .3f * Dice(b, a); x < l - .08f; x += .20f + .42f * Dice(a + (int)(x * 90), b))
                    {
                        float d = Dice(b + (int)(x * 70), a), len = Mathf.Lerp(.10f, .52f, d * d); if (d < .22f) continue; var p = Vector3.Lerp(place[a], place[b], x / l); var past = Vector3.Lerp(outer[a], outer[b], x / l); float r = .022f + len * .055f; var e = along / l * r; var q = new Vector3(o.x, 0, o.z).normalized * r; byte h = hold[a] < hold[b] ? hold[a] : hold[b]; Spike(-e, q); Spike(q, e); Spike(e, -e);
                        void Spike(Vector3 i, Vector3 j) { Vert(p, past + i, new Color32(h, 220, 0, 255), src); Vert(p, past + j, new Color32(h, 220, 0, 255), src); Vert(p, past - Vector3.up * len, new Color32(h, 255, 0, 255), src); }
                    }
                }
            }
            static float Dice(int a, int b) => Noise.Hash(a, b, 21);
            void Put(int i, Vector3 by, float tone, int src) => Vert(place[i], by, new Color32(hold[i], (byte)(255 * tone), 255, 255), src);
            void Vert(Vector3 p, Vector3 by, Color32 c, int src) { at.Add(p); move.Add(by); paint.Add(c); from.Add(src); }
        }
    }
}
