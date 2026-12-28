using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// Finds ways over land and sea. Two grids hold where the ground is walkable and the water deep enough; the walls of buildings are checked exactly, so a way never leads through a corner.
    /// Searches run from the goal outwards and are kept for a while: a whole group, or everyone who carries goods to one storehouse, shares a single search.
    /// </summary>
    public sealed partial class NavGrid
    {
        /// <summary>On land every cell is one of the squares that buildings stand on. So what looks closed is closed, and between two buildings one square apart there is always a way.</summary>
        public const float Cell = Raster.Side, SeaCell = 6; internal const float Shore = .45f, Steep = .95f; const float Shoulder = .55f; // which ground is too wet or too steep to walk on, and half the width of a walker
        readonly IslandMap map; readonly Layer land, sea; readonly List<Footprint>[] near; bool labelled;
        readonly int[] trunkHead; readonly List<(Vector2 at, float radius, int next)> trunks = new(); readonly Stack<int> freeTrunks = new();
        /// <summary>For the debug display: how many ways were searched and how long it took.</summary>
        public int Searches { get; private set; } public double Milliseconds { get; private set; } readonly System.Diagnostics.Stopwatch watch = new();
        /// <summary>How many places all searches together have looked at.</summary>
        public long Looked { get; private set; }
        /// <summary>True when the last way starts with a step through a wall, because someone stood in a closed corner.</summary>
        public bool Squeezes { get; private set; }
        /// <summary>False when the goal of the last search is closed off, and the way only leads close to it.</summary>
        public bool Arrives { get; private set; } = true;
        /// <summary>How many searches ended in front of a closed off goal.</summary>
        public int DeadEnds { get; private set; }

        // ---------- one grid ----------
        sealed class Layer
        {
            public readonly float Size, Edge; public readonly int N; public readonly bool[] Ground; public readonly byte[] Extra; public readonly int[] Region; public int Version; readonly List<Field> fields = new(); int clock;
            /// <summary>What stands here, counted for each side, and how much of it are walls that this side could break. Null at sea.</summary>
            public readonly byte[][] Shut, Soft; public int Me = Nobody, Doors; public bool Breach; int Mode => (Doors == 0 && !Breach ? Nobody : Me) | (Breach ? 8 : 0);
            public Layer(float size, bool built) { Size = size; Edge = built ? Mathf.Ceil(IslandMap.Half / size) * size : IslandMap.Half; N = Mathf.CeilToInt(2 * Edge / size - .01f); int n = N * N; Ground = new bool[n]; Extra = new byte[n]; Region = new int[n]; if (!built) return; Shut = new byte[Nobody + 1][]; Soft = new byte[Nobody + 1][]; for (int s = 0; s <= Nobody; s++) { Shut[s] = new byte[n]; Soft[s] = new byte[n]; } }
            public int Index(Vector3 p) => Mathf.Clamp((int)((p.z + Edge) / Size), 0, N - 1) * N + Mathf.Clamp((int)((p.x + Edge) / Size), 0, N - 1);
            public Vector3 Center(int i) => new((i % N + .5f) * Size - Edge, 0, (i / N + .5f) * Size - Edge);
            public bool Open(int i) => Ground[i] && !Closed(i);
            public bool Closed(int i) => Shut != null && Shut[Me][i] is > 0 and var n && !(Breach && n == Soft[Me][i]);
            public Field FieldFor(Vector3 goal, Footprint to)
            {
                clock++; Field oldest = null; foreach (var f in fields) { if (f.Version == Version && f.Mode == Mode && f.To == to && (to != null || (f.Goal - goal).sqrMagnitude < .01f)) { f.Used = clock; return f; } if (oldest == null || f.Used < oldest.Used) oldest = f; }
                if (fields.Count < 12) { oldest = new Field(N * N); fields.Add(oldest); } oldest.Reset(goal, to, Version); oldest.Mode = Mode; oldest.Used = clock; return oldest;
            }
            /// <summary>A search to nearly the same place that already knows this cell.</summary>
            public Field Known(Vector3 goal, float close, int cell) { foreach (var f in fields) if (f.Version == Version && f.Mode == Mode && f.To == null && f.Started && f.Closed(cell) && (f.Goal - goal).sqrMagnitude < close * close) { f.Used = ++clock; return f; } return null; }
        }

        /// <summary>The cost from every visited cell to one goal, and which cell comes next. The search can go on later for another start.</summary>
        sealed class Field
        {
            public Vector3 Goal, Aim; public Footprint To; public int Version, Used, Mode; public bool Started, Cut; public int Near, Front; public readonly float[] Cost; public readonly int[] Next; readonly int[] state; int turn; ulong[] cut; public readonly List<(float f, int i)> Heap = new();
            public Field(int n) { Cost = new float[n]; Next = new int[n]; state = new int[n]; }
            public void Reset(Vector3 goal, Footprint to, int version) { Goal = goal; To = to; Version = version; turn += 2; Heap.Clear(); Started = Cut = false; Front = -1; }
            /// <summary>From these cells the goal cannot be reached, as long as nothing is built or torn down.</summary>
            public void CutOff(List<int> cells) { cut ??= new ulong[(Cost.Length >> 6) + 1]; Array.Clear(cut, 0, cut.Length); foreach (int i in cells) cut[i >> 6] |= 1ul << (i & 63); Cut = true; } public bool IsCut(int i) => Cut && (cut[i >> 6] >> (i & 63) & 1) != 0;
            public bool Seen(int i) => state[i] >= turn; public bool Closed(int i) => state[i] == turn + 1; public void Close(int i) => state[i] = turn + 1; public void See(int i) => state[i] = turn;
            public void Push(float f, int i) { Heap.Add((f, i)); Up(Heap.Count - 1); }
            void Up(int c) { var x = Heap[c]; while (c > 0) { int p = (c - 1) / 2; if (Heap[p].f <= x.f) break; Heap[c] = Heap[p]; c = p; } Heap[c] = x; }
            void Down(int p) { var x = Heap[p]; int n = Heap.Count; while (true) { int l = p * 2 + 1; if (l >= n) break; if (l + 1 < n && Heap[l + 1].f < Heap[l].f) l++; if (x.f <= Heap[l].f) break; Heap[p] = Heap[l]; p = l; } Heap[p] = x; }
            public int Pop() { int top = Heap[0].i, last = Heap.Count - 1; Heap[0] = Heap[last]; Heap.RemoveAt(last); if (last > 0) Down(0); return top; }
            public void Rekey(Func<int, float> guess) { for (int k = 0; k < Heap.Count; k++) { int i = Heap[k].i; Heap[k] = (Cost[i] + guess(i), i); } for (int k = Heap.Count / 2 - 1; k >= 0; k--) Down(k); }
        }

        static readonly (int x, int z)[] Steps = { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1) };

        public NavGrid(IslandMap map) { this.map = map; land = new Layer(Cell, true); sea = new Layer(SeaCell, false); near = new List<Footprint>[land.N * land.N]; trunkHead = new int[land.N * land.N]; ice = new bool[land.N * land.N]; held = new bool[sea.N * sea.N]; Refresh(Vector3.zero, IslandMap.Size); Label(land); Label(sea); labelled = true; offshore = Distances(); }

        /// <summary>For questions that do not ask for one side: every gate is shut. The animals count as nobody as well.</summary>
        public const int Nobody = MatchSetup.Most, All = (1 << Nobody + 1) - 1;
        /// <summary>One bit for everyone whose gates open for this side, and whose walls it leaves alone.</summary>
        readonly int[] friends = { 1, 2, 4, 8, 0 };
        public void Befriend(int side, int other) => friends[side] |= 1 << other; public int FriendsOf(int side) => friends[side];
        void For(int side) => land.Me = side;
        /// <summary>Does this building stop those who are looking for a way right now?</summary>
        bool Bars(Footprint f) => f.Bars(land.Me) && !(land.Breach && Breaks(f));
        bool Breaks(Footprint f) => f.Side >= 0 && (friends[land.Me] >> f.Side & 1) == 0;
        /// <summary>Changes whenever a building or deposit appears or disappears.</summary>
        public int Version(bool ship) => On(ship).Version;
        Layer On(bool ship) => ship ? sea : land;
        public bool IsWalkable(Vector3 p, int side = Nobody) { For(side); return land.Open(land.Index(p)); }
        public bool IsSailable(Vector3 p) => sea.Open(sea.Index(p));
        public bool Connected(Vector3 a, Vector3 b, bool ship) { For(Nobody); var l = On(ship); int i = l.Index(a), j = l.Index(b); return l.Open(i) && l.Open(j) && l.Region[i] == l.Region[j]; }
        /// <summary>Same connected land or water, even when a building stands on one of the cells.</summary>
        public bool OnLand(Vector3 p) { int i = land.Index(p); return land.Ground[i] && land.Region[i] > 0; }
        public bool SameRegion(Vector3 a, Vector3 b) { int i = land.Region[land.Index(a)]; if (i != 0 && i == land.Region[land.Index(b)]) return true; i = sea.Region[sea.Index(a)]; return i != 0 && i == sea.Region[sea.Index(b)]; }

        // ---------- the ground ----------
        public void Refresh(Vector3 center, float radius)
        {
            land.Version++; sea.Version++; Each(land, center, radius, i => { var p = land.Center(i); float h = map.HeightAt(p), s = map.SlopeAt(p.x, p.z); bool dries = h > Shore && s < Steep; land.Ground[i] = dries; land.Extra[i] = (byte)(s > .55f ? 40 * Mathf.Min(1, (s - .55f) * 3) : 0); if (!Frozen) return; if (!dries) dry[i] = 0; if (ice[i] = !dries && Bears(i)) { land.Ground[i] = true; land.Extra[i] = Cracked ? Risky : Slippery; } });
            Each(sea, center, radius + 24, i =>
            {
                var p = sea.Center(i); int x = i % sea.N, z = i / sea.N; bool deep = x > 0 && z > 0 && x < sea.N - 1 && z < sea.N - 1; for (int k = 0; k < 8 && deep; k++) { float a = k * Mathf.PI / 4; deep = map.HeightAt(p.x + Steady.Cos(a) * 8, p.z + Steady.Sin(a) * 8) < -1.7f && map.HeightAt(p.x + Steady.Cos(a + .39f) * 5, p.z + Steady.Sin(a + .39f) * 5) < -1.7f; } sea.Ground[i] = deep; sea.Extra[i] = 0; if (Frozen && (held[i] = deep && Covers(p, Reach + Cell))) sea.Ground[i] = false; if (!deep) return;
                for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4 + .4f; if (map.HeightAt(p.x + Steady.Cos(a) * 19, p.z + Steady.Sin(a) * 19) > -2) { sea.Extra[i] = 130; break; } if (map.HeightAt(p.x + Steady.Cos(a) * 32, p.z + Steady.Sin(a) * 32) > -2) sea.Extra[i] = 45; } // helmsmen keep away from the shore
            });
            if (!labelled) return; Join(center, radius, land.Region, i => land.Ground[i]); if (Frozen) Join(center, radius, dry, i => land.Ground[i] && !ice[i]);
        }
        /// <summary>Ground that was raised for a building joins the island around it.</summary>
        void Join(Vector3 center, float radius, int[] region, Func<int, bool> solid)
        {
            for (int pass = 0; pass < 14; pass++) { bool any = false; Each(land, center, radius, i => { if (!solid(i)) { region[i] = 0; return; } if (region[i] > 0) return; int x = i % land.N, z = i / land.N; foreach (var (dx, dz) in Steps) { if (x + dx < 0 || z + dz < 0 || x + dx >= land.N || z + dz >= land.N) continue; int j = i + dz * land.N + dx; if (solid(j) && region[j] > 0) { region[i] = region[j]; any = true; break; } } }); if (!any) break; }
        }
        static void Each(Layer l, Vector3 center, float radius, Action<int> what)
        {
            int r = Mathf.CeilToInt(radius / l.Size), c = l.Index(center), cx = c % l.N, cz = c / l.N; for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(l.N - 1, cz + r); z++) for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(l.N - 1, cx + r); x++) what(z * l.N + x);
        }
        static void Label(Layer l)
        {
            var queue = new Queue<int>(); int count = 0; for (int s = 0; s < l.Region.Length; s++)
            {
                if (l.Region[s] != 0 || !l.Ground[s]) continue; l.Region[s] = ++count; queue.Enqueue(s);
                while (queue.Count > 0) { int i = queue.Dequeue(), x = i % l.N, z = i / l.N; for (int k = 0; k < 4; k++) { int nx = x + Steps[k].x, nz = z + Steps[k].z; if (nx < 0 || nz < 0 || nx >= l.N || nz >= l.N) continue; int j = nz * l.N + nx; if (l.Region[j] == 0 && l.Ground[j]) { l.Region[j] = count; queue.Enqueue(j); } } }
            }
        }

        // ---------- buildings, deposits and trunks ----------
        /// <summary>A building takes its place, or leaves it again.</summary>
        public void Block(Footprint f) => Change(f, 1);
        public void Unblock(Footprint f) => Change(f, -1);
        void Change(Footprint f, int by)
        {
            land.Version++; if (f.Shuts != All) land.Doors += by; Each(land, f.Center, f.X + f.Z + Cell * 2, i => { var p = land.Center(i); if (f.Solid && f.Contains(p, Shoulder + .05f)) for (int s = 0; s <= Nobody; s++) if (f.Bars(s)) { land.Shut[s][i] = (byte)(land.Shut[s][i] + by); if (f.Side >= 0 && (friends[s] >> f.Side & 1) == 0) land.Soft[s][i] = (byte)(land.Soft[s][i] + by); } if (f.Distance(p) > Cell * .75f + 1.5f) return; if (by > 0) (near[i] ??= new List<Footprint>()).Add(f); else near[i]?.Remove(f); });
        }
        /// <summary>Stone and gold are too big to walk through. However they lie, the square below their middle is closed.</summary>
        public void BlockRound(Vector3 at, float radius, bool on) { land.Version++; radius = Mathf.Max(radius, Raster.Slant / 2 + .01f); at.y = 0; Each(land, at, radius + Cell, i => { if ((land.Center(i) - at).sqrMagnitude < radius * radius) for (int s = 0; s <= Nobody; s++) land.Shut[s][i] = (byte)(land.Shut[s][i] + (on ? 1 : -1)); }); }
        /// <summary>People walk between the trees of a forest, but not through a trunk. Returns a handle to remove it again.</summary>
        public int AddTrunk(Vector3 at, float radius) { int c = land.Index(at), k; var t = (new Vector2(at.x, at.z), radius, trunkHead[c]); if (freeTrunks.Count > 0) trunks[k = freeTrunks.Pop()] = t; else { k = trunks.Count; trunks.Add(t); } trunkHead[c] = k + 1; return k; }
        public void RemoveTrunk(int handle)
        {
            var t = trunks[handle]; int c = land.Index(new Vector3(t.at.x, 0, t.at.y)), k = trunkHead[c]; if (k == handle + 1) trunkHead[c] = t.next; else while (k != 0) { var o = trunks[k - 1]; if (o.next == handle + 1) { trunks[k - 1] = (o.at, o.radius, t.next); break; } k = o.next; } freeTrunks.Push(handle);
        }

        /// <summary>Keeps walkers out of walls and trunks: they slide along the side of a building and around a tree.</summary>
        public Vector3 PushOut(Vector3 p, float margin, Vector3 heading = default, int side = Nobody)
        {
            For(side); float y = p.y; int c = land.Index(p), cx = c % land.N, cz = c / land.N;
            for (int z = Mathf.Max(0, cz - 1); z <= Mathf.Min(land.N - 1, cz + 1); z++) for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(land.N - 1, cx + 1); x++)
                for (int k = trunkHead[z * land.N + x]; k != 0; k = trunks[k - 1].next)
                {
                    var (at, r, _) = trunks[k - 1]; float dx = p.x - at.x, dz = p.z - at.y, want = r + margin * .7f, d = dx * dx + dz * dz; if (d >= want * want) continue; d = Mathf.Sqrt(d);
                    if (heading.sqrMagnitude > .1f && d > .001f) { float off = heading.x * dz - heading.z * dx; if (Mathf.Abs(off) < want * .55f) { float s = off < 0 ? -1 : 1; dx -= heading.z * s * want * .5f; dz += heading.x * s * want * .5f; } } // straight ahead: step aside
                    float l = Mathf.Max(.001f, Mathf.Sqrt(dx * dx + dz * dz)); p.x = Mathf.Lerp(p.x, at.x + dx / l * want, .5f); p.z = Mathf.Lerp(p.z, at.y + dz / l * want, .5f);
                }
            var list = near[c]; if (list != null) foreach (var f in list) if (Bars(f) && f.Contains(p, margin)) p = f.Edge(p, margin + .01f); p.y = y; return p;
        }
        public bool InWall(Vector3 p, float margin = .1f, Footprint except = null, int side = Nobody) { For(side); return Within(p, margin, except); }
        bool Within(Vector3 p, float margin = .1f, Footprint except = null) { var list = near[land.Index(p)]; if (list != null) foreach (var f in list) if (f != except && Bars(f) && f.Contains(p, margin)) return true; return false; }

        // ---------- passages ----------
        readonly List<int> ring = new(); readonly HashSet<int> flood = new(); const int Around = 2600, Pocket = 9;
        /// <summary>Would a building here close off a passage? People who can walk from one side to the other now must still be able to, without a very long way round.</summary>
        public bool Seals(Footprint f, int side = Nobody)
        {
            For(side); if (!f.Solid) return false; ring.Clear(); Each(land, f.Center, f.X + f.Z + Cell * 2, i => { var p = land.Center(i); if (land.Open(i) && !f.Contains(p, Shoulder + .05f) && f.Distance(p) < Cell * 1.6f) ring.Add(i); }); if (ring.Count < 2) return false;
            var after = Parts(f, out var size); if (after.All(k => k == after[0])) return false; var before = Parts(null, out _);
            for (int i = 0; i < ring.Count; i++) for (int k = 0; k < i; k++) if (before[i] == before[k] && after[i] != after[k] && size[after[i]] > Pocket && size[after[k]] > Pocket) return true; return false;
        }
        /// <summary>Which cells of the ring hang together when this building stands.</summary>
        int[] Parts(Footprint extra, out List<int> size)
        {
            var part = Enumerable.Repeat(-1, ring.Count).ToArray(); size = new List<int>(); var where = new Dictionary<int, int>(); for (int i = 0; i < ring.Count; i++) where[ring[i]] = i;
            for (int r = 0; r < part.Length; r++)
            {
                if (part[r] >= 0) continue; int left = part.Count(k => k < 0), me = size.Count; flood.Clear(); open.Clear(); open.Enqueue(ring[r]); flood.Add(ring[r]);
                while (open.Count > 0 && left > 0 && flood.Count < Around)
                {
                    int i = open.Dequeue(), x = i % land.N, z = i / land.N; if (where.TryGetValue(i, out int at) && part[at] < 0) { part[at] = me; left--; }
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + Steps[k].x, nz = z + Steps[k].z; if (nx < 0 || nz < 0 || nx >= land.N || nz >= land.N) continue; int j = nz * land.N + nx; if (!land.Open(j) || flood.Contains(j)) continue; Vector3 a = land.Center(i), b = land.Center(j);
                        if (extra != null && (extra.Contains(b, Shoulder + .05f) || extra.Hinders(a, b, Shoulder * .8f)) || near[i] != null && near[j] != null && Walls(a, b, land, null)) continue; flood.Add(j); open.Enqueue(j);
                    }
                }
                size.Add(flood.Count);
            }
            return part;
        }

        /// <summary>The buildings around a yard that somebody of this side cannot leave. Null when this is open land and no yard.</summary>
        public List<Footprint> Fence(Vector3 p, int side)
        {
            const int most = 4000; For(side); int s = land.Index(p); flood.Clear(); open.Clear(); open.Enqueue(s); flood.Add(s); var found = new List<Footprint>(); while (open.Count > 0)
            {
                if (flood.Count > most) return null; int i = open.Dequeue(), x = i % land.N, z = i / land.N; for (int k = 0; k < 4; k++)
                {
                    int nx = x + Steps[k].x, nz = z + Steps[k].z; if (nx < 0 || nz < 0 || nx >= land.N || nz >= land.N) continue; int j = nz * land.N + nx; if (!land.Ground[j] || flood.Contains(j)) continue; Vector3 a = land.Center(i), b = land.Center(j);
                    if (land.Open(j) && !(near[i] != null && near[j] != null && Walls(a, b, land, null))) { flood.Add(j); open.Enqueue(j); continue; } if (near[j] != null) foreach (var f in near[j]) if (Bars(f) && !found.Contains(f) && (f.Contains(b, Shoulder + .05f) || f.Hinders(a, b, Shoulder * .8f))) found.Add(f);
                }
            }
            return found;
        }

        /// <summary>The closest place outside of the yard around p from which there is a way to the goal.</summary>
        public bool Beyond(Vector3 p, Vector3 goal, int side, out Vector3 result)
        {
            result = p; if (Fence(p, side) == null) return false; var yard = new HashSet<int>(flood); int hit = NearestCell(p, land, 60, 0, i => !yard.Contains(i) && FindPath(land.Center(i), goal, false, raid, null, .8f, side) && Arrives); if (hit < 0) return false; result = land.Center(hit); return true;
        }

        // ---------- the closest open place ----------
        public bool Nearest(Vector3 p, bool ship, float radius, out Vector3 result, int side = Nobody) { For(side); return Nearest(p, On(ship), radius, 0, out result); }
        /// <summary>The closest walkable point that belongs to the same land as another point.</summary>
        public bool NearestOn(Vector3 p, Vector3 other, float radius, out Vector3 result, int side = Nobody) { For(side); return Nearest(p, land, radius, land.Region[land.Index(other)], out result); }
        static bool Nearest(Vector3 p, Layer l, float radius, int region, out Vector3 result)
        {
            int start = l.Index(p); result = p; result.y = 0; if (l.Open(start) && (region == 0 || l.Region[start] == region)) return true; int hit = NearestCell(p, l, radius, region, null); if (hit < 0) return false; result = l.Center(hit); return true;
        }
        static int NearestCell(Vector3 p, Layer l, float radius, int region, Func<int, bool> fits)
        {
            int start = l.Index(p), cx = start % l.N, cz = start / l.N, max = Mathf.Min(l.N, Mathf.CeilToInt(radius / l.Size)), hit = -1; float best = float.MaxValue; p.y = 0;
            for (int r = 0; r <= max && !(hit >= 0 && (r - 1) * l.Size > Mathf.Sqrt(best)); r++) // rings, from the inside out
                for (int k = -r; k <= r; k++) for (int side = 0; side < (r == 0 ? 1 : 4); side++)
                {
                    int x = cx + (side < 2 ? k : side == 2 ? -r : r), z = cz + (side == 0 ? -r : side == 1 ? r : k); if (x < 0 || z < 0 || x >= l.N || z >= l.N) continue; int i = z * l.N + x; if (!l.Open(i) || region != 0 && l.Region[i] != region) continue;
                    float d = (l.Center(i) - p).sqrMagnitude; if (d < best && (fits == null || fits(i))) { best = d; hit = i; }
                }
            return hit;
        }

        // ---------- ways ----------
        readonly List<Vector3> cells = new(), first = new(); readonly HashSet<int> pocket = new();
        /// <summary>Way to the goal, or to the closest side of a building. When it cannot be reached the way ends as near as possible.</summary>
        public bool FindPath(Vector3 a, Vector3 b, bool ship, List<Vector3> path, Footprint to = null, float margin = .8f, int side = Nobody)
        {
            For(side); watch.Restart(); Searches++; Arrives = true; bool ok = Find(a, b, On(ship), ship, path, to, margin); Milliseconds += watch.Elapsed.TotalMilliseconds; return ok;
        }

        readonly List<Vector3> raid = new();
        /// <summary>When every way is closed: the wall of another side that has to fall first. A detour of about 70 m counts as much as a wall.</summary>
        public Footprint FindBreach(Vector3 a, Vector3 b, Footprint to, int side)
        {
            For(side); bool arrived = Arrives, squeezed = Squeezes; land.Breach = true; watch.Restart(); Searches++; Footprint first = null; if (Find(a, b, land, false, raid, to, .8f))
            {
                var from = a; from.y = 0; foreach (var step in raid) { var p = step; p.y = 0; if ((first = FirstWall(from, p, to)) != null) break; from = p; }
            }
            land.Breach = false; Milliseconds += watch.Elapsed.TotalMilliseconds; Arrives = arrived; Squeezes = squeezed; return first;
        }
        Footprint FirstWall(Vector3 a, Vector3 b, Footprint except)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / .5f)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); if (near[land.Index(p)] is { } list) foreach (var f in list) if (f != except && f.Bars(land.Me) && Breaks(f) && f.Contains(p, .3f)) return f; } return null;
        }
        /// <summary>Is there a wall between two neighbouring places that has to be broken?</summary>
        bool Costs(Vector3 a, Vector3 b, List<Footprint> list) { foreach (var f in list) if (f.Bars(land.Me) && Breaks(f) && f.Crosses(a, b, 0)) return true; return false; }

        /// <summary>Out of a tiny closed corner of a few squares somebody can squeeze, so that nobody is stuck for ever where a building was just placed. So many of them in a row: behind a castle at the shore there may be several, one beside the other.</summary>
        const int Corners = 8;
        bool Find(Vector3 a, Vector3 b, Layer l, bool ship, List<Vector3> path, Footprint to, float margin)
        {
            path.Clear(); a.y = b.y = 0; Squeezes = false; if (to != null && Reaches(a, to, margin, l, out var side)) { path.Add(side); return true; } if (to == null && l.Open(l.Index(b)) && Clear(a, b, l, null, true)) { path.Add(b); return true; }
            int s = Entry(a, l); if (s < 0) return false; pocket.Clear();
            for (int attempt = 0; attempt <= Corners; attempt++)
            {
                Field f; Vector3 end = b;
                if (to == null)
                {
                    int g = l.Open(l.Index(b)) && l.Region[l.Index(b)] == l.Region[s] ? l.Index(b) : -1; if (g < 0) { g = NearestCell(b, l, 26, l.Region[s], i => !Walls(l.Center(i), b, l, null)); if (g < 0) g = NearestCell(b, l, IslandMap.Size, l.Region[s], null); if (g < 0) return false; end = !ship && l.Ground[l.Index(b)] && Game.Flat(l.Center(g), b) < 6 && !Walls(l.Center(g), b, l, null) && !Within(b) ? b : l.Center(g); }
                    var spot = l.Center(g); f = l.Known(spot, 13, s); if (f != null && f.Goal != spot && !Clear(f.Goal, spot, l, null, false)) f = null; f ??= l.FieldFor(spot, null); if (!f.Started) { f.Started = true; f.Cost[g] = 0; f.Next[g] = -1; f.See(g); f.Push(0, g); f.Aim = l.Center(s); }
                }
                else { f = l.FieldFor(default, to); if (!f.Started) { f.Started = true; Sources(f, l, to); f.Aim = l.Center(s); } }
                if (!f.IsCut(s) && Search(f, l, s)) { cells.Clear(); cells.Add(a); for (int i = s; i >= 0; i = f.Next[i]) cells.Add(l.Center(i)); if (to == null) cells.Add(end); Straighten(l, ship, path, to, margin); return true; }
                // closed off: go as near as possible, or squeeze out of a closed corner. The dead end is remembered until something is built or torn down.
                if (f.IsCut(s)) { int stop = f.Near; path.Clear(); if (stop == s) path.Add(l.Center(s)); else Find(a, l.Center(stop), l, ship, path, null, margin); Arrives = false; DeadEnds++; return true; }
                var aim = to != null ? to.Center : b; bool wide = l == land && f.Heap.Count == 0 && detours < 2; if (f.Front >= 0 && l.Region[f.Front] != l.Region[s]) f.Front = -1; int seen = Wide + 1, near = wide && f.Front >= 0 ? s : Closest(l, s, aim, to, wide ? Wide : int.MaxValue, out seen);
                if (wide && seen > Wide) { if (f.Front < 0) f.Front = Before(f, l, s, aim); if (f.Front >= 0) { detours++; bool ok = Find(a, l.Center(f.Front), l, ship, path, null, margin); detours--; Arrives = false; DeadEnds++; return ok; } near = Closest(l, s, aim, to, int.MaxValue, out seen); }
                if (seen <= Pocket && attempt < Corners) { foreach (int i in visited) pocket.Add(i); int o = NearestCell(a, l, 60, l.Region[s], i => !pocket.Contains(i)); if (o >= 0) { s = o; Squeezes = true; continue; } }
                f.CutOff(visited); f.Near = near; Arrives = false; DeadEnds++;
                cells.Clear(); for (int i = near; i != s; i = back[i]) cells.Add(l.Center(i)); cells.Add(l.Center(s)); cells.Add(a); cells.Reverse(); Straighten(l, ship, path, null, margin); return true;
            }
            return false;
        }

        /// <summary>The open cell where a walk begins: close by, and without a wall in between.</summary>
        int Entry(Vector3 a, Layer l)
        {
            int s = l.Index(a); if (l.Open(s) && !Walls(a, l.Center(s), l, null)) return s; int n = NearestCell(a, l, 14, 0, i => !Walls(a, l.Center(i), l, null)); return n >= 0 ? n : NearestCell(a, l, 60, 0, null);
        }
        void Sources(Field f, Layer l, Footprint to)
        {
            for (float reach = Cell * 1.45f; f.Heap.Count == 0 && reach < 30; reach += Cell * 2) Each(l, to.Center, to.X + to.Z + reach, i => { if (!l.Open(i)) return; var p = l.Center(i); float d = to.Distance(p); if (d > reach || Walls(p, to.Edge(p, .8f), l, to)) return; f.Cost[i] = d / l.Size; f.Next[i] = -1; f.See(i); f.Push(d / l.Size, i); });
        }

        /// <summary>Continues the search from the goal until the start is reached. When it takes long it looks now and then whether the start is closed in: on the wide ice it would search the whole sea before it knows.</summary>
        bool Search(Field f, Layer l, int s)
        {
            if (f.Closed(s)) return true; int sx = s % l.N, sz = s / l.N; float eager = Frozen && l == land ? 1 + Slippery * .02f : 1; float Guess(int i) { int hx = Mathf.Abs(i % l.N - sx), hz = Mathf.Abs(i / l.N - sz); return (Mathf.Max(hx, hz) + .4142f * Mathf.Min(hx, hz)) * eager; } // on the wide ice it does not look around for a way that is a step shorter
            f.Rekey(Guess); f.Aim = l.Center(s); int steps = 0, pause = Patience;
            while (f.Heap.Count > 0)
            {
                if (++steps > pause) { if (Enclosed(f, l, s, pause / 2)) return false; pause *= 2; } int i = f.Pop(); if (f.Closed(i)) continue; f.Close(i); Looked++; int x = i % l.N, z = i / l.N; float ci = f.Cost[i];
                for (int k = 0; k < 8; k++)
                {
                    int nx = x + Steps[k].x, nz = z + Steps[k].z; if (nx < 0 || nz < 0 || nx >= l.N || nz >= l.N) continue; int j = nz * l.N + nx; if (!l.Open(j) || f.Closed(j)) continue; if (k > 3 && !(l.Open(z * l.N + nx) && l.Open(nz * l.N + x))) continue;
                    if (l == land && near[i] != null && near[j] != null && Walls(l.Center(i), l.Center(j), l, null)) continue; float c = ci + (k > 3 ? 1.4142f : 1) * (1 + l.Extra[j] * .02f); if (l.Breach && near[i] != null && Costs(l.Center(i), l.Center(j), near[i])) c += 16; if (f.Seen(j) && c >= f.Cost[j]) continue; f.See(j); f.Cost[j] = c; f.Next[j] = i; f.Push(c + Guess(j), j);
                }
                if (i == s) return true;
            }
            return false;
        }

        int[] back, reached; int round; readonly List<int> visited = new(); readonly Queue<int> open = new(); void Visit(int s) { back ??= new int[land.N * land.N]; reached ??= new int[land.N * land.N]; round++; visited.Clear(); visited.Add(s); back[s] = s; reached[s] = round; }
        /// <summary>So many steps a search takes before it looks around at its other end for the first time.</summary>
        const int Patience = 2000;
        /// <summary>Looks around from the start, over so many cells at most, by the same rules as the search. True when all of them are known and none leads to the goal.</summary>
        bool Enclosed(Field f, Layer l, int s, int most)
        {
            Visit(s); for (int at = 0; at < visited.Count; at++)
            {
                int i = visited[at], x = i % l.N, z = i / l.N; if (f.Seen(i) || visited.Count > most) return false; Looked++;
                for (int k = 0; k < 8; k++)
                {
                    int nx = x + Steps[k].x, nz = z + Steps[k].z; if (nx < 0 || nz < 0 || nx >= l.N || nz >= l.N) continue; int j = nz * l.N + nx; if (reached[j] == round || !l.Open(j) || k > 3 && !(l.Open(z * l.N + nx) && l.Open(nz * l.N + x))) continue;
                    if (l == land && near[i] != null && near[j] != null && Walls(l.Center(i), l.Center(j), l, null)) continue; reached[j] = round; visited.Add(j);
                }
            }
            return true;
        }

        /// <summary>More cells than any island has. Who gets around that far is out in the open, on the ice.</summary>
        const int Wide = 20000; int detours;
        /// <summary>The goal lies in a closed yard whose cells are all known, and the start is out in the open: the closest place in front of the yard. Other closed corners do not count.</summary>
        int Before(Field f, Layer l, int s, Vector3 goal)
        {
            pocket.Clear(); for (int k = 0; k < Corners; k++) { int c = NearestCell(goal, l, 200, l.Region[s], i => !f.Closed(i) && !pocket.Contains(i)); if (c < 0) return -1; Closest(l, c, goal, null, 600, out int seen); if (seen > 600) return c; foreach (int i in visited) pocket.Add(i); } return -1;
        }
        /// <summary>The reachable cell closest to a goal that cannot be reached. After so many cells it gives up.</summary>
        int Closest(Layer l, int s, Vector3 goal, Footprint to, int most, out int seen)
        {
            Visit(s); int best = s; float bd = float.MaxValue; goal.y = 0;
            for (int at = 0; at < visited.Count && visited.Count <= most; at++) { int i = visited[at]; var p = l.Center(i); float d = to != null ? to.Distance(p) : (p - goal).magnitude; if (d < bd) { bd = d; best = i; } int x = i % l.N, z = i / l.N; for (int k = 0; k < 4; k++) { int nx = x + Steps[k].x, nz = z + Steps[k].z; if (nx < 0 || nz < 0 || nx >= l.N || nz >= l.N) continue; int j = nz * l.N + nx; if (reached[j] == round || !l.Open(j) || l == land && near[i] != null && Walls(p, l.Center(j), l, null)) continue; reached[j] = round; back[j] = i; visited.Add(j); } }
            seen = visited.Count; Looked += seen; return best;
        }

        /// <summary>Pulls the way tight, so that people walk straight from corner to corner.</summary>
        void Straighten(Layer l, bool ship, List<Vector3> path, Footprint to, float margin)
        {
            if (l == land && cells.Count > 1 && near[l.Index(cells[0])] is { } walls) foreach (var f in walls) if (f != to && Bars(f) && f.Hinders(cells[0], cells[1], Shoulder * .8f)) { first.Clear(); f.Around(cells[0], cells[1], first); path.AddRange(first); cells.RemoveAt(0); break; }
            for (int i = 0; i < cells.Count - 1;)
            {
                if (to != null && to.Distance(cells[i]) < 30 && Reaches(cells[i], to, margin, l, out var side)) { path.Add(side); return; }
                int far = i + 1, misses = 0; for (int k = i + 2; k < cells.Count && misses < 5; k += k - i > 24 ? 3 : 1) if (Clear(cells[i], cells[k], l, null, true)) { far = k; misses = 0; } else misses++; path.Add(cells[far]); i = far;
            }
            if (to != null) { var last = cells[^1]; path.Add(Reaches(last, to, margin, l, out var side) ? side : last); }
        }
        /// <summary>Can one walk straight to the closest side of this building?</summary>
        bool Reaches(Vector3 a, Footprint to, float margin, Layer l, out Vector3 side) { side = to.Edge(a, margin); int i = l.Index(side); return (l.Open(i) || l.Ground[i] && !Within(side, .3f, to) || !to.Solid) && Clear(a, side, l, to, false); }

        /// <summary>A straight line over open ground that touches no wall.</summary>
        bool Clear(Vector3 a, Vector3 b, Layer l, Footprint to, bool careful)
        {
            float d = Vector3.Distance(a, b); int n = Mathf.CeilToInt(d / (l.Size * .4f)), last = -1, start = l.Index(a), end = l.Index(b); bool roomy = l == sea && careful && l.Extra[start] < 100 && l.Extra[end] < 100;
            for (int i = 0; i <= n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)Mathf.Max(1, n)); int c = l.Index(p); if (c == last) continue; last = c; if (roomy && l.Extra[c] >= 100) return false;
                if (!l.Ground[c]) { if (c != start) return false; } else if (l.Closed(c) && near[c] == null) { if (c != start && c != end) return false; } // deposits; walls are checked exactly
                if (l == land && near[c] != null) foreach (var f in near[c]) if (f != to && Bars(f) && f.Hinders(a, b, Shoulder)) return false;
            }
            return true;
        }
        /// <summary>Is this straight course deep enough all the way?</summary>
        public bool IsDeep(Vector3 a, Vector3 b) { a.y = b.y = 0; int n = Mathf.CeilToInt(Vector3.Distance(a, b) / (SeaCell * .5f)); for (int i = 1; i <= n; i++) if (!IsSailable(Vector3.Lerp(a, b, i / (float)n))) return false; return true; }
        /// <summary>True while nothing new stands in the way of a walk that was planned earlier.</summary>
        public bool IsFree(Vector3 from, List<Vector3> way, int next, Footprint to, int side = Nobody) { For(side); from.y = 0; for (int i = next; i < way.Count; i++) { var p = way[i]; p.y = 0; if (Walls(from, p, land, to)) return false; from = p; } return true; }
        /// <summary>Is there a wall between two points? The ground does not matter.</summary>
        bool Walls(Vector3 a, Vector3 b, Layer l, Footprint except)
        {
            if (l != land) return false; float d = Vector3.Distance(a, b); int n = Mathf.CeilToInt(d / Cell), last = -1; for (int i = 0; i <= n; i++) { int c = l.Index(Vector3.Lerp(a, b, i / (float)Mathf.Max(1, n))); if (c == last) continue; last = c; if (near[c] == null) continue; foreach (var f in near[c]) if (f != except && Bars(f) && f.Hinders(a, b, Shoulder * .8f)) return true; } return false;
        }
    }
}
