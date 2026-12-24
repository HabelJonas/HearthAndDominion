using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The frozen sea. While the ice holds, its cells count as open land and as closed water. What is land without ice is kept beside it, so that nobody takes the ice for home, and so that everything is as before when it breaks.</summary>
    public sealed partial class NavGrid
    {
        /// <summary>How many cells the ice stays away from the edge of the map.</summary>
        const int Margin = 4;
        float[] offshore; readonly bool[] ice, held; int[] dry, afloat;
        /// <summary>For every land cell: how far it lies from the next shore, in metres. 0 on land.</summary>
        public float[] Offshore => offshore; public int Cells => land.N;
        /// <summary>How far the ice that carries people reaches from the shores, in metres. 0 when there is none.</summary>
        public float Reach { get; private set; }
        public bool Frozen => Reach > 0;
        /// <summary>The ice is about to break.</summary>
        public bool Cracked { get; private set; }
        /// <summary>Can somebody stand on the ice here?</summary>
        public bool IsIce(Vector3 p) => Frozen && ice[land.Index(p)];
        /// <summary>Ice that is thick enough lies here, so a ship can neither come nor leave.</summary>
        public bool Holds(Vector3 p) => Frozen && Covers(p, Reach + Cell);
        /// <summary>How far this place lies from the closest shore, in metres.</summary>
        public float FarFromShore(Vector3 p) => offshore[land.Index(p)];
        /// <summary>Would ice that reaches this far from the shores cover this place?</summary>
        public bool Covers(Vector3 p, float reach) => reach > 0 && offshore[land.Index(p)] is > 0 and var far && far <= reach;

        /// <summary>The ice is thick enough: people can walk over it, and it holds the ships.</summary>
        public void Freeze(float reach)
        {
            if (Frozen) Thaw(); if (reach <= 0) return; Reach = reach; Cracked = false; dry = (int[])land.Region.Clone(); afloat = (int[])sea.Region.Clone();
            Parallel.For(0, land.N, z => { for (int i = z * land.N, end = i + land.N; i < end; i++) if (ice[i] = !land.Ground[i] && Bears(i)) { land.Ground[i] = true; land.Extra[i] = Slippery; } }); for (int i = 0; i < held.Length; i++) if (held[i] = sea.Ground[i] && Covers(sea.Center(i), reach + Cell)) sea.Ground[i] = false;
            Array.Clear(land.Region, 0, land.Region.Length); Array.Clear(sea.Region, 0, sea.Region.Length); Label(land); Label(sea); land.Version++; sea.Version++;
        }
        /// <summary>The ice breaks. Land and water are what they were before.</summary>
        public void Thaw()
        {
            if (!Frozen) return; Reach = 0; Cracked = false; for (int i = 0; i < ice.Length; i++) if (ice[i]) { ice[i] = false; land.Ground[i] = false; } for (int i = 0; i < held.Length; i++) if (held[i]) { held[i] = false; sea.Ground[i] = true; }
            Array.Copy(dry, land.Region, dry.Length); Array.Copy(afloat, sea.Region, afloat.Length); dry = afloat = null; land.Version++; sea.Version++;
        }
        /// <summary>The ice gets thin. Whoever can take a way around it does so from now on.</summary>
        public void Crack() { if (!Frozen || Cracked) return; Cracked = true; for (int i = 0; i < ice.Length; i++) if (ice[i]) land.Extra[i] = Risky; land.Version++; }
        /// <summary>What it costs to walk here, so that people do not leave the land for nothing.</summary>
        const byte Slippery = 6, Risky = 250;
        bool Bears(int i)
        {
            int x = i % land.N, z = i / land.N; if (offshore[i] > Reach || x < Margin || z < Margin || x >= land.N - Margin || z >= land.N - Margin) return false; var p = land.Center(i); float h = map.HeightAt(p); return h <= Shore && (h < .1f || map.SlopeAt(p.x, p.z) < Steep);
        }

        /// <summary>The same island, or islands with a land bridge between them: no step on the ice.</summary>
        public bool SameShore(Vector3 a, Vector3 b) { if (!Frozen) return SameRegion(a, b); int i = dry[land.Index(a)]; return i != 0 && i == dry[land.Index(b)]; }
        /// <summary>Solid ground that would be there without ice as well.</summary>
        public bool OnShore(Vector3 p) => Frozen ? dry[land.Index(p)] > 0 : OnLand(p);
        /// <summary>The closest place on solid ground.</summary>
        public bool NearestShore(Vector3 p, float radius, out Vector3 result)
        {
            For(Nobody); if (!Frozen) return Nearest(p, land, radius, 0, out result); result = p; result.y = 0; int c = land.Index(p); if (land.Open(c) && dry[c] > 0) return true; int hit = NearestCell(p, land, radius, 0, i => dry[i] > 0); if (hit < 0) return false; result = land.Center(hit); return true;
        }

        float narrows;
        /// <summary>How far the ice of a hard winter reaches, in metres: the narrower half of the straits between the islands freezes over, and the wide ones stay open. It only depends on the untouched map, so two computers always agree about it.</summary>
        public float Narrows => narrows > 0 ? narrows : narrows = Straits();
        /// <summary>All land grows into the sea at the same speed. Whenever two big islands meet, half of the width of a strait is known.</summary>
        float Straits()
        {
            const int far = 200, big = 3000; int n = land.N; var root = new int[n * n]; var size = new int[n * n]; var from = new int[far + 2]; var order = new int[n * n]; var meet = new List<float>(); int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            int Step(int i) => offshore[i] <= 0 ? 0 : 1 + (int)offshore[i]; foreach (float d in offshore) if (d < far) from[(d <= 0 ? 0 : 1 + (int)d) + 1]++; for (int k = 1; k < from.Length; k++) from[k] += from[k - 1]; int known = from[^1]; for (int i = 0; i < order.Length; i++) { root[i] = -1; if (offshore[i] < far) order[from[Step(i)]++] = i; }
            for (int k = 0; k < known; k++)
            {
                int i = order[k], x = i % n, z = i / n; root[i] = i; size[i] = offshore[i] <= 0 ? 1 : 0; for (int s = 0; s < 4; s++) { int nx = x + Steps[s].x, nz = z + Steps[s].z; if (nx < 0 || nz < 0 || nx >= n || nz >= n || root[nz * n + nx] < 0) continue; int a = Root(i), b = Root(nz * n + nx); if (a == b) continue; if (offshore[i] > 0 && size[a] >= big && size[b] >= big) meet.Add(offshore[i]); if (size[a] < size[b]) (a, b) = (b, a); root[b] = a; size[a] += size[b]; }
            }
            return meet.Count == 0 ? Balance.NarrowIce : Mathf.Clamp(meet[(meet.Count - 1) / 2] + Cell * 2, 45, 110);
        }

        /// <summary>How far every cell lies from the closest piece of land, exactly, in two sweeps: first along the rows, then along the columns.</summary>
        float[] Distances()
        {
            int n = land.N; const float far = 1e9f; var d = new float[n * n]; Parallel.For(0, n, z => { for (int x = 0; x < n; x++) { int i = z * n + x; d[i] = map.HeightAt(land.Center(i)) > Shore ? 0 : far; } });
            Parallel.For(0, n, () => (new float[n], new int[n], new float[n + 1]), (z, _, t) => { Sweep(d, z * n, 1, n, t.Item1, t.Item2, t.Item3); return t; }, _ => { }); Parallel.For(0, n, () => (new float[n], new int[n], new float[n + 1]), (x, _, t) => { Sweep(d, x, n, n, t.Item1, t.Item2, t.Item3); return t; }, _ => { });
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Sqrt(d[i]) * Cell; return d;
        }
        /// <summary>One line: the lowest of all parabolas that stand on its cells.</summary>
        static void Sweep(float[] d, int from, int step, int n, float[] f, int[] v, float[] z)
        {
            for (int q = 0; q < n; q++) f[q] = d[from + q * step]; int k = 0; v[0] = 0; z[0] = float.NegativeInfinity; z[1] = float.PositiveInfinity;
            for (int q = 1; q < n; q++) { float s = Cut(q, v[k]); while (s <= z[k]) s = Cut(q, v[--k]); v[++k] = q; z[k] = s; z[k + 1] = float.PositiveInfinity; }
            k = 0; for (int q = 0; q < n; q++) { while (z[k + 1] < q) k++; float w = q - v[k]; d[from + q * step] = w * w + f[v[k]]; }
            float Cut(int a, int b) => (f[a] + (float)a * a - f[b] - (float)b * b) / (2f * (a - b));
        }
    }
}
