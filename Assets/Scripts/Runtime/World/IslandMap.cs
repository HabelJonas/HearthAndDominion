using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    public enum Biome { Temperate, Mediterranean, Highland, Tropical }

    /// <summary>How wide the world is. Medium comes first, because every match from before there was a choice has it.</summary>
    public enum MapSize { Medium, Small, Large }
    /// <summary>How many islands it has.</summary>
    public enum Isles { Some, Few, Many }

    public sealed class Island
    {
        public Vector2 Center;
        public float Radius;
        public Biome Biome;
        public int Seed;
        public readonly List<Lake> Lakes = new();
    }
    public readonly struct Lake { public readonly Vector2 Center; public readonly float Radius; public Lake(Vector2 center, float radius) { Center = center; Radius = radius; } }
    /// <summary>Bushes, ferns, rocks and logs: only to look at.</summary>
    public readonly struct DecorSpawn { public readonly string Model; public readonly Vector3 Position; public readonly float Size, Turn; /// <summary>How far it reaches, for buildings that take its place.</summary>
        public float Room => Model switch { "OldTemple" or "OldWreck" => 4.6f, "OldWall" => 4, "OldStones" or "OldGraves" => 3, "OldBattle" or "OldBones" => 2.2f, "Rubble" => 3, _ => 0 };
        public DecorSpawn(string model, Vector3 position, float size, float turn) { Model = model; Position = position; Size = size; Turn = turn; } }

    /// <summary>A low causeway of sand between two islands. Line runs from shore to shore.</summary>
    public sealed class Bridge { public Island A, B; public readonly List<Vector2> Line = new(); public Vector2 Middle => Line[Line.Count / 2]; }

    public readonly struct HearthSite
    {
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        /// <summary>Open water in front of the pier.</summary>
        public readonly Vector3 Anchorage;
        public HearthSite(Vector3 position, Quaternion rotation, Vector3 anchorage) { Position = position; Rotation = rotation; Anchorage = anchorage; }
    }

    /// <summary>Ground that was levelled for something with four corners. Half: half of its size. Turn: in degrees. Edge: how far it stays level beyond that. Rim: how long the slope is that follows.</summary>
    public struct Terrace { public Vector3 At; public Vector2 Half; public float Turn, Height, Edge, Rim; public readonly float Reach => Half.magnitude + Edge + Rim; }

    public readonly struct NodeSpawn
    {
        public readonly string Model; public readonly ResourceKind Kind; public readonly Vector3 Position; public readonly float Amount;
        public NodeSpawn(string model, ResourceKind kind, Vector3 position, float amount) { Model = model; Kind = kind; Position = position; Amount = amount; }
    }

    public readonly struct HerdSpawn { public readonly AnimalKind Kind; public readonly Vector3 Position; public readonly int Count; public HerdSpawn(AnimalKind kind, Vector3 position, int count) { Kind = kind; Position = position; Count = count; } }

    /// <summary>Heights, islands, start positions and resource placement. Pure data; the sea is at height 0.</summary>
    public sealed class IslandMap
    {
        public const float Step = 2.5f;
        /// <summary>How wide the world is, in metres. There is only one at a time: the one that was made last.</summary>
        public static float Size = 1500, Half = 750; public static int Resolution = 601; readonly float half; readonly int wide; // every world knows its own size, even when another one has been made since
        public static float WidthOf(MapSize size, bool broad = false) => broad ? size switch { MapSize.Small => 1600, MapSize.Large => 2600, _ => 2200 } : size switch { MapSize.Small => 1100, MapSize.Large => 1900, _ => 1500 };
        /// <summary>Always at least four, so that everybody finds a home.</summary>
        public static int CountOf(MapSize size, Isles isles) => size switch { MapSize.Small => isles switch { Isles.Few => 4, Isles.Many => 6, _ => 5 }, MapSize.Large => isles switch { Isles.Few => 7, Isles.Many => 13, _ => 10 }, _ => isles switch { Isles.Few => 5, Isles.Many => 9, _ => 7 } };
        public const float HearthLevel = 2f, MinHearthDistance = 110;

        public readonly int Seed;
        /// <summary>Wide islands with room for big towns. Matches from before there were any keep the narrow ones, so that they can still be loaded.</summary>
        public readonly bool Broad;
        /// <summary>How much wider an island is than a usual one of the narrow kind, and as many times more of something as fits on it. Both change nothing on narrow islands.</summary>
        float Wider(Island i) => Broad ? i.Radius / 167 : 1; int More(Island i, int usual) => Broad ? Mathf.Max(usual, Mathf.RoundToInt(usual * Wider(i))) : usual;
        public readonly List<Island> Islands = new(); public readonly List<Bridge> Bridges = new();
        public readonly List<NodeSpawn> Nodes = new();
        public readonly List<HerdSpawn> Herds = new();
        public readonly List<Vector3> Relics = new(); public readonly List<DecorSpawn> Decor = new();
        public readonly Vector3[] Starts;
        public readonly float[] Heights;
        /// <summary>Every place that was levelled for a building, in this order. With the seed this gives the same land again.</summary>
        public readonly List<Terrace> Terraces = new();
        /// <summary>Some heights of the untouched land, to notice when another version of the game would make other islands from the same seed.</summary>
        public readonly float[] Sample = new float[512];
        /// <summary>What covers the ground at every height sample. Red: forest floor, green: dry meadow and heath, blue: wet marsh, alpha: gravel and bare rock.</summary>
        public readonly Color32[] Cover;
        public NavGrid Nav { get; }

        public IslandMap(MatchSetup setup) : this(setup.Seed, setup.Peoples, setup.Size, setup.Isles, setup.Broad) { }
        public IslandMap(int seed, int peoples = 2, MapSize size = MapSize.Medium, Isles isles = Isles.Some, bool broad = false)
        {
            Broad = broad; Size = WidthOf(size, broad); Half = half = Size / 2; Resolution = wide = Mathf.RoundToInt(Size / Step) + 1; FogOfWar.N = (int)(Size / FogOfWar.Cell); Wanted = CountOf(size, isles); Seed = seed; Starts = new Vector3[peoples];
            var random = new System.Random(seed);
            PlaceIslands(random); PlaceBridges(new System.Random(seed * 31 + 7));
            Heights = new float[Resolution * Resolution];
            foreach (var i in Islands) PlaceLakes(i, new System.Random(i.Seed));
            System.Threading.Tasks.Parallel.For(0, Resolution, z => { for (int x = 0; x < Resolution; x++) Heights[z * Resolution + x] = Mathf.Max(Generate(x * Step - Half, z * Step - Half), BridgeHeight(x * Step - Half, z * Step - Half)); });
            Cover = new Color32[Resolution * Resolution]; System.Threading.Tasks.Parallel.For(0, Resolution, z => { for (int x = 0; x < Resolution; x++) Cover[z * Resolution + x] = CoverOf(x * Step - Half, z * Step - Half); });
            for (int i = 0; i < Sample.Length; i++) Sample[i] = Heights[(int)((i + .5f) / Sample.Length * Heights.Length)];
            Nav = new NavGrid(this);
            foreach (var island in Islands) PlaceResources(island, random);
            PlaceStarts(random);
        }

        static float Range(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        /// <summary>How many islands there should be.</summary>
        public readonly int Wanted;
        /// <summary>The fewer islands share the sea, the bigger they are. Where none fits any more, smaller ones do.</summary>
        void PlaceIslands(System.Random r)
        {
            if (Broad) { PlaceBroad(r); return; } float wide = Mathf.Clamp(Size / 1500 * Mathf.Sqrt(7f / Wanted), .78f, 1.2f); bool usual = Size == 1500 && Wanted == 7; if (usual) wide = 1; for (int attempt = 0; attempt < (usual ? 4000 : 9000) && Islands.Count < Wanted; attempt++)
            {
                float radius = Mathf.Max(92, Range(r, 140, 195) * wide - attempt * .009f), edge = Half - radius - 50;
                var c = new Vector2(Range(r, -edge, edge), Range(r, -edge, edge));
                bool free = true;
                foreach (var o in Islands) free &= Vector2.Distance(c, o.Center) > radius + o.Radius + 74;
                if (free) Islands.Add(new Island { Center = c, Radius = radius, Biome = (Biome)((Islands.Count + Seed) % 4), Seed = r.Next(100000) });
            }
        }

        /// <summary>The same for wide islands: about one and a half times as wide, so more than twice as much land.</summary>
        void PlaceBroad(System.Random r)
        {
            float wide = Mathf.Clamp(Size / 2200 * Mathf.Sqrt(7f / Wanted), .78f, 1.2f); for (int attempt = 0; attempt < 12000 && Islands.Count < Wanted; attempt++)
            {
                float radius = Mathf.Max(150, Range(r, 215, 285) * wide - attempt * .012f), edge = Half - radius - 60; var c = new Vector2(Range(r, -edge, edge), Range(r, -edge, edge)); bool free = true; foreach (var o in Islands) free &= Vector2.Distance(c, o.Center) > radius + o.Radius + 80;
                if (free) Islands.Add(new Island { Center = c, Radius = radius, Biome = (Biome)((Islands.Count + Seed) % 4), Seed = r.Next(100000) });
            }
        }

        // ---------- land bridges ----------
        const float BridgeWidth = 10, BridgeKeep = 11; // half the width of the crest, and what stays free of buildings on each side of the middle
        /// <summary>Joins about half of the islands with their closest neighbours. Never in a circle, so ships can always sail around.</summary>
        void PlaceBridges(System.Random r)
        {
            var found = new List<(Bridge bridge, float length)>(); var group = new Dictionary<Island, int>(); foreach (var i in Islands) group[i] = group.Count;
            for (int i = 0; i < Islands.Count; i++) for (int k = i + 1; k < Islands.Count; k++)
            {
                Island a = Islands[i], b = Islands[k]; float far = Vector2.Distance(a.Center, b.Center); var bend = (b.Center - a.Center) / far; bend = new Vector2(bend.y, -bend.x) * far * Range(r, .08f, .2f) * (r.Next(2) * 2 - 1);
                if (far > a.Radius + b.Radius + 170) continue; int n = Mathf.CeilToInt(far / 4), low = 0; var line = new Vector2[n + 1]; var h = new float[n + 1];
                for (int s = 0; s <= n; s++) { float t = s / (float)n; line[s] = Vector2.Lerp(Vector2.Lerp(a.Center, (a.Center + b.Center) / 2 + bend, t), Vector2.Lerp((a.Center + b.Center) / 2 + bend, b.Center, t), t); h[s] = Generate(line[s].x, line[s].y); if (h[s] < h[low]) low = s; }
                int from = low, to = low; while (from > 0 && h[from] < 2) from--; while (to < n && h[to] < 2) to++; float length = (to - from) * far / n; if (from == 0 || to == n || length < 30 || length > 210) continue;
                var bridge = new Bridge { A = a, B = b }; for (int s = Mathf.Max(0, from - 1); s <= Mathf.Min(n, to + 1); s++) bridge.Line.Add(line[s]);
                bool free = true; foreach (var c in Islands) if (c != a && c != b) free &= Away(bridge.Line, c.Center.x, c.Center.y) > c.Radius * 1.2f + 45; if (free) found.Add((bridge, length));
            }
            found.Sort((x, y) => x.length.CompareTo(y.length));
            foreach (var (bridge, _) in found)
            {
                int a = group[bridge.A], b = group[bridge.B]; if (a == b || Bridges.Count >= Islands.Count / 2 + 1 || Bridges.Exists(o => o.Line.Exists(p => Away(bridge.Line, p.x, p.y) < 70))) continue;
                Bridges.Add(bridge); foreach (var i in Islands) if (group[i] == b) group[i] = a;
            }
        }

        static float Away(List<Vector2> line, float x, float z)
        {
            float best = float.MaxValue; var p = new Vector2(x, z); for (int i = 1; i < line.Count; i++) { Vector2 a = line[i - 1], d = line[i] - a; best = Mathf.Min(best, (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)).sqrMagnitude); }
            return Mathf.Sqrt(best);
        }

        float BridgeHeight(float x, float z)
        {
            float best = -26; foreach (var b in Bridges)
            {
                if ((new Vector2(x, z) - b.Middle).sqrMagnitude > 260 * 260) continue; float d = Away(b.Line, x, z) + 5 * Noise.Fbm(x / 30, z / 30, 3, Seed + 61), crest = 2.1f + .9f * Noise.Fbm(x / 22, z / 22, 3, Seed + 62);
                float side = d - BridgeWidth; best = Mathf.Max(best, side < 0 ? crest : crest - side * (.12f + .2f * Mathf.Clamp01(side / 16)));
            }
            return best;
        }

        /// <summary>The narrow way between two islands, which nothing may close.</summary>
        public bool OnBridge(Vector3 p, float radius = 0) { foreach (var b in Bridges) if ((new Vector2(p.x, p.z) - b.Middle).sqrMagnitude < 190 * 190 && Away(b.Line, p.x, p.z) < BridgeKeep + radius) return true; return false; }

        float Generate(float x, float z)
        {
            float best = -26;
            foreach (var i in Islands)
            {
                float dx = (x - i.Center.x) / i.Radius, dz = (z - i.Center.y) / i.Radius;
                float round = dx * dx + dz * dz; if (round > 3.2f) continue;
                float q = Wider(i), bend = 120 * q, coast = 78 * q; // the outline grows with the island, everything smaller stays as it is
                float warpX = .24f * Noise.Fbm(x / bend, z / bend, 3, i.Seed + 1), warpZ = .24f * Noise.Fbm(x / bend, z / bend, 3, i.Seed + 2);
                float m = 1 - new Vector2(dx + warpX, dz + warpZ).magnitude + .3f * Noise.Fbm(x / coast, z / coast, 4, i.Seed);
                float h;
                if (m <= 0) h = Mathf.Max(-26, Mathf.Lerp(m * i.Radius * .3f, -26, (round - 2.2f) / .9f));
                else
                {
                    float beach = m * i.Radius * .16f, low = 3.2f + 2.8f * Mathf.SmoothStep(0, 1, m / .3f) + 2.8f * Noise.Fbm(x / 60, z / 60, 3, i.Seed + 3) * Mathf.Clamp01(m * 5);
                    h = Mathf.Min(beach, Mathf.Lerp(beach, low, Mathf.Clamp01(beach / 5)));
                    float cliff = Mathf.SmoothStep(0, 1, (Noise.Fbm(x / 95, z / 95, 2, i.Seed + 9) - .1f) / .14f); if (cliff > 0) h += cliff * (3.4f + 2 * Noise.Fbm(x / 14, z / 14, 2, i.Seed + 10)) * Mathf.SmoothStep(0, 1, (m * i.Radius - 1.5f) / 5.5f); // steep coast
                    float hills = Mathf.SmoothStep(0, 1, (m + .2f * Noise.Fbm(x / 70, z / 70, 3, i.Seed + 5) - (Broad ? .63f : .52f)) / .3f); // wide islands have more flat land around their mountains
                    float ridge = Noise.Ridged(x / 100, z / 100, 4, i.Seed + 7);
                    h += hills * (5 + ridge * i.Biome switch { Biome.Highland => 70, Biome.Mediterranean => 40, Biome.Tropical => 46, _ => 34 });
                    foreach (var l in i.Lakes) { float d = Vector2.Distance(new Vector2(x, z), l.Center) / l.Radius + .3f * Noise.Fbm(x / 17, z / 17, 2, i.Seed + 13); if (d < 1.95f) h = Mathf.Min(h, Mathf.Lerp(-1.5f, h, Mathf.SmoothStep(0, 1, (d - .62f) / 1.3f))); }
                }
                best = Mathf.Max(best, h);
            }
            return best;
        }

        /// <summary>Lakes lie in flat land, far enough from the sea and the hills.</summary>
        void PlaceLakes(Island i, System.Random r)
        {
            var found = new List<Lake>(); int want = More(i, 1) + r.Next(2); for (int k = 0; k < 260 && found.Count < want; k++)
            {
                float a = Range(r, 0, Mathf.PI * 2), d = Range(r, .1f, .72f) * i.Radius, radius = Range(r, 13, 21); var c = i.Center + new Vector2(Steady.Cos(a), Steady.Sin(a)) * d; if (found.Exists(l => Vector2.Distance(l.Center, c) < 90)) continue;
                bool flat = true; for (int s = 0; s < 12 && flat; s++) { float b = s * Mathf.PI / 6; float h = Generate(c.x + Steady.Cos(b) * radius * 1.6f, c.y + Steady.Sin(b) * radius * 1.6f), far = Generate(c.x + Steady.Cos(b) * (radius + 32), c.y + Steady.Sin(b) * (radius + 32)); flat = h > 2.6f && h < 9 && far > 1.6f; } if (flat) found.Add(new Lake(c, radius));
            }
            i.Lakes.AddRange(found);
        }

        // ---------- woods, meadows and marshes ----------
        /// <summary>How deep in the forest a place lies: 0 open land, 1 deep in the woods.</summary>
        public float Woods(float x, float z, Island i)
        {
            if (i == null) return 0; float wood = Noise.Fbm(x / 74, z / 74, 3, i.Seed + 40) + .1f * Noise.Fbm(x / 21, z / 21, 2, i.Seed + 41), glade = Noise.Fbm(x / 27, z / 27, 2, i.Seed + 42); float open = i.Biome switch { Biome.Mediterranean => .05f, Biome.Tropical => -.05f, _ => -.025f };
            return Mathf.SmoothStep(0, 1, (wood - open) / .13f) * (1 - Mathf.SmoothStep(0, 1, (glade - .3f) / .08f));
        }
        Island Closest(float x, float z) { Island best = null; float bd = 1.5f; foreach (var i in Islands) { float d = Vector2.Distance(new Vector2(x, z), i.Center) / i.Radius; if (d < bd) { bd = d; best = i; } } return best; }
        Color32 CoverOf(float x, float z)
        {
            float h = HeightAt(x, z); var i = Closest(x, z); if (h < -2 || i == null) return default; float slope = SlopeAt(x, z); float forest = Woods(x, z, i) * Mathf.SmoothStep(0, 1, (h - 1.8f) / 1.6f) * Mathf.SmoothStep(0, 1, (38 - h) / 6) * Mathf.SmoothStep(0, 1, (1 - slope) / .25f);
            float dry = Mathf.SmoothStep(0, 1, (Noise.Fbm(x / 46, z / 46, 3, i.Seed + 50) + i.Biome switch { Biome.Mediterranean => .3f, Biome.Highland => .06f, Biome.Tropical => -.16f, _ => -.06f }) / .22f) * (1 - forest * .8f); float wet = 0; foreach (var l in i.Lakes) wet = Mathf.Max(wet, 1 - Mathf.SmoothStep(0, 1, (Vector2.Distance(new Vector2(x, z), l.Center) / l.Radius + .3f * Noise.Fbm(x / 13, z / 13, 2, i.Seed + 51) - 1.25f) / .8f)); wet *= Mathf.SmoothStep(0, 1, (4.4f - h) / 2);
            float stony = Mathf.Max(Mathf.SmoothStep(0, 1, (slope - .3f) / .35f), Mathf.SmoothStep(0, 1, (Noise.Fbm(x / 24, z / 24, 3, i.Seed + 52) - .3f) / .12f) * .8f); stony = Mathf.Max(stony, Mathf.SmoothStep(0, 1, (h - 22) / 14)); dry *= 1 - wet; if (h > 15) wet = i.Biome == Biome.Highland ? Mathf.SmoothStep(0, 1, (h + 9 * Noise.Fbm(x / 19, z / 19, 3, i.Seed + 53) - 27) / 9) : 0; // up there the marsh becomes snow
            return new Color32((byte)(forest * 255), (byte)(dry * 255), (byte)(wet * 255), (byte)(stony * 255));
        }
        public Color32 CoverAt(Vector3 p) => Cover[Mathf.Clamp(Mathf.RoundToInt((p.z + half) / Step), 0, wide - 1) * wide + Mathf.Clamp(Mathf.RoundToInt((p.x + half) / Step), 0, wide - 1)];

        /// <summary>How much water a well gives here: more close to lakes and marshes, less on dry meadows and heath.</summary>
        public float WellAt(Vector3 p)
        {
            var c = CoverAt(p); if (p.y <= 15 && c.b > 64) return Balance.WetGround; if (Closest(p.x, p.z) is { } isle) foreach (var l in isle.Lakes) if (Vector2.Distance(new Vector2(p.x, p.z), l.Center) - l.Radius < Balance.NearLake) return Balance.WetGround;
            return c.g > Balance.DryFrom ? Balance.DryGround : 1;
        }

        public float HeightAt(float x, float z)
        {
            float gx = Mathf.Clamp((x + half) / Step, 0, wide - 1.001f), gz = Mathf.Clamp((z + half) / Step, 0, wide - 1.001f);
            int ix = (int)gx, iz = (int)gz; float fx = gx - ix, fz = gz - iz; int i = iz * wide + ix;
            return Mathf.Lerp(Mathf.Lerp(Heights[i], Heights[i + 1], fx), Mathf.Lerp(Heights[i + wide], Heights[i + wide + 1], fx), fz);
        }
        public float HeightAt(Vector3 p) => HeightAt(p.x, p.z);
        public Vector3 OnGround(Vector3 p) { p.y = HeightAt(p.x, p.z); return p; }
        public float SlopeAt(float x, float z, float e = 3) => new Vector2(HeightAt(x + e, z) - HeightAt(x - e, z), HeightAt(x, z + e) - HeightAt(x, z - e)).magnitude / (2 * e);

        public Island IslandAt(Vector3 p, float margin = 1.35f)
        {
            Island best = null; float bd = float.MaxValue;
            foreach (var i in Islands)
            {
                float d = Vector2.Distance(new Vector2(p.x, p.z), i.Center) / i.Radius;
                if (d < bd) { bd = d; best = i; }
            }
            return bd < margin ? best : null;
        }

        /// <summary>Levels the ground for a building: level all over it and a little beyond, and from there a slope. Refreshes the walkable cells around it.</summary>
        public void Flatten(Terrace t)
        {
            Terraces.Add(t); float far = t.Reach, cos = Steady.Cos(t.Turn * Mathf.Deg2Rad), sin = Steady.Sin(t.Turn * Mathf.Deg2Rad); int r = Mathf.CeilToInt(far / Step), cx = Mathf.RoundToInt((t.At.x + Half) / Step), cz = Mathf.RoundToInt((t.At.z + Half) / Step);
            for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(Resolution - 1, cz + r); z++) for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(Resolution - 1, cx + r); x++)
            {
                float dx = x * Step - Half - t.At.x, dz = z * Step - Half - t.At.z, away = new Vector2(Mathf.Max(0, Mathf.Abs(dx * cos - dz * sin) - t.Half.x), Mathf.Max(0, Mathf.Abs(dx * sin + dz * cos) - t.Half.y)).magnitude - t.Edge; if (away > t.Rim) continue; ref float h = ref Heights[z * Resolution + x]; if (h < -.3f) continue;
                h = Mathf.Lerp(t.Height, h, t.Rim > 0 ? Mathf.SmoothStep(0, 1, away / t.Rim) : 0);
            }
            Nav.Refresh(t.At, far + 6);
        }

        // ---------- Hearth sites ----------
        /// <summary>A place on the squares where a Hearth looks out to sea, in one of four directions. Quarter: only this direction counts.</summary>
        public bool TryHearthSite(Vector3 near, out HearthSite site, int quarter = -1)
        {
            site = default; float best = 0; Vector3 at = default, dir = default; var size = Balance.Buildings[BuildingKind.Hearth].Plot; for (int i = 0; i < 4; i++)
            {
                if (quarter >= 0 && i != quarter) continue; var d = Raster.Turn(i * 2) * Vector3.forward; var side = new Vector3(d.z, 0, -d.x); var p = Raster.Snap(near, size, i); float h = HeightAt(p); if (h < .9f || h > 8 || OnBridge(p, 13)) continue;
                float close = HeightAt(p + d * 22), mid = HeightAt(p + d * 30), far = HeightAt(p + d * 40); if (close > -.5f || mid > -1.4f || far > -2.2f || HeightAt(p + d * 8) < .2f) continue; float score = 10 - Mathf.Max(close, -4) - Mathf.Max(mid, -6); if (score <= best) continue;
                bool good = true; foreach (var q in new[] { p - d * 12, p + side * 11, p - side * 11, p - d * 9 + side * 10, p - d * 9 - side * 10 }) { float g = HeightAt(q); good &= g >= .5f && g <= 11; } if (good) (best, at, dir) = (score, p, d);
            }
            if (best <= 0 || !Nav.Nearest(at + dir * 52, true, 30, out var anchorage)) return false; at.y = HearthLevel; site = new HearthSite(at, Quaternion.LookRotation(dir), anchorage); return true;
        }
        /// <summary>The same for the making of the world, in 24 directions and beside the squares. Forests, stone and gold depend on it, so it has to stay as it is.</summary>
        bool TryHarbour(Vector3 p, out HearthSite site)
        {
            site = default;
            float h = HeightAt(p); if (h < .9f || h > 8 || OnBridge(p, 13)) return false;
            float best = 0; Vector3 dir = default;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12; var d = new Vector3(Steady.Sin(a), 0, Steady.Cos(a));
                float near = HeightAt(p + d * 22), mid = HeightAt(p + d * 30), far = HeightAt(p + d * 40);
                if (near > -.5f || mid > -1.4f || far > -2.2f || HeightAt(p + d * 8) < .2f) continue;
                float score = 10 - Mathf.Max(near, -4) - Mathf.Max(mid, -6);
                if (score > best) { best = score; dir = d; }
            }
            if (best <= 0) return false;
            var side = new Vector3(dir.z, 0, -dir.x);
            foreach (var q in new[] { p - dir * 12, p + side * 11, p - side * 11, p - dir * 9 + side * 10, p - dir * 9 - side * 10 }) { float g = HeightAt(q); if (g < .5f || g > 11) return false; }
            var anchorage = p + dir * 52;
            if (!Nav.Nearest(anchorage, true, 30, out anchorage)) return false;
            p.y = HearthLevel; site = new HearthSite(p, Quaternion.LookRotation(dir), anchorage); return true;
        }

        public bool FindHearthSite(Vector3 near, float search, out HearthSite site)
        {
            if (TryHearthSite(near, out site)) return true;
            for (float r = 4; r <= search; r += 4)
                for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; if (TryHearthSite(near + new Vector3(Steady.Cos(a), 0, Steady.Sin(a)) * r, out site)) return true; }
            return false;
        }

        delegate bool SiteTest(Vector3 near, out HearthSite site);
        /// <summary>Places for a Hearth all around an island.</summary>
        public List<HearthSite> HearthSites(Island island) => Shores(island, (Vector3 p, out HearthSite s) => TryHearthSite(p, out s));
        List<HearthSite> Harbours(Island island) => Shores(island, TryHarbour);
        List<HearthSite> Shores(Island island, SiteTest test)
        {
            var list = new List<HearthSite>();
            for (int i = 0; i < 32; i++)
            {
                float a = i * Mathf.PI / 16; var d = new Vector3(Steady.Cos(a), 0, Steady.Sin(a)); var c = new Vector3(island.Center.x, 0, island.Center.y);
                for (float r = island.Radius * 1.5f; r > 20; r -= 3)
                    if (HeightAt(c + d * r) > .3f) { for (float k = 10; k <= 19; k += 3) if (test(c + d * (r - k), out var s)) { list.Add(s); break; } break; }
            }
            return list;
        }

        /// <summary>A place on the squares at the waterline: solid ground here and deeper water a few steps ahead. The rotation looks out to sea, in one of four directions.</summary>
        public bool TryShoreSite(BuildingKind kind, Vector3 near, out Vector3 position, out Quaternion rotation, int quarter = -1)
        {
            position = OnGround(near); rotation = Quaternion.identity; float best = float.MaxValue; var size = Balance.Buildings[kind].Plot; for (int i = 0; i < 4; i++)
            {
                if (quarter >= 0 && i != quarter) continue; var d = Raster.Turn(i * 2) * Vector3.forward; var p = Raster.Snap(near, size, i); float h = HeightAt(p + d * ShoreFoot); if (h < .7f || h > 4.5f) continue; float close = HeightAt(p + d * (ShoreFoot + 7)), far = HeightAt(p + d * (ShoreFoot + 12));
                if (close > -.1f || far > -1.1f || HeightAt(p + d * (ShoreFoot - 5)) < .9f || HeightAt(p + d * (ShoreFoot - 9)) < .9f) continue; float score = Mathf.Max(close, -2) + Mathf.Max(far, -4); if (score < best) { best = score; position = OnGround(p); rotation = Raster.Turn(i * 2); }
            }
            return best < float.MaxValue;
        }
        /// <summary>So far in front of its middle a building at the shore should stand on low ground.</summary>
        const float ShoreFoot = 1.6f;
        /// <summary>The closest such place around a point. Fits: what else has to be right there.</summary>
        public bool FindShoreSite(BuildingKind kind, Vector3 near, float search, out Vector3 position, out Quaternion rotation, System.Func<Vector3, Quaternion, bool> fits = null)
        {
            for (int r = 0; r * Raster.Side <= search; r++) { float best = float.MaxValue; Vector3 at = default; Quaternion turn = default; for (int x = -r; x <= r; x++) for (int z = -r; z <= r; z += x == -r || x == r ? 1 : Mathf.Max(1, 2 * r)) for (int i = 0; i < 4; i++) { var p = near + new Vector3(x, 0, z) * Raster.Side; if (!TryShoreSite(kind, p, out p, out var q, i) || fits != null && !fits(p, q)) continue; float d = Game.Flat(p, near) + Mathf.Clamp(HeightAt(p + q * Vector3.forward * (ShoreFoot + 12)) + 4, 0, 4) * .5f; if (d < best) (best, at, turn) = (d, p, q); } if (best < float.MaxValue) { position = at; rotation = turn; return true; } }
            position = OnGround(near); rotation = Quaternion.identity; return false;
        }

        // ---------- resources ----------
        /// <summary>Can people walk here? Asked while the world is made, always in cells of 2.5 m: with others the same seed would give another world.</summary>
        bool Dry(Vector3 p) { const float cell = 2.5f; int n = Mathf.CeilToInt(Size / cell); float x = (Mathf.Clamp((int)((p.x + Half) / cell), 0, n - 1) + .5f) * cell - Half, z = (Mathf.Clamp((int)((p.z + Half) / cell), 0, n - 1) + .5f) * cell - Half; return HeightAt(x, z) > NavGrid.Shore && SlopeAt(x, z) < NavGrid.Steep; }
        void PlaceResources(Island island, System.Random r)
        {
            var c = new Vector3(island.Center.x, 0, island.Center.y); var taken = new List<(Vector3 p, float r)>();
            float turn = Range(r, 0, Mathf.PI * 2); // each kind is spread around the island so every shore has something to offer
            bool Free(Vector3 p, float radius) { if (OnBridge(p, radius)) return false; foreach (var t in taken) if ((t.p - p).sqrMagnitude < (t.r + radius) * (t.r + radius)) return false; return true; }
            bool Spot(float radius, float minH, float maxH, float slope, out Vector3 p, int sector = 0, int sectors = 1)
            {
                for (int i = 0; i < 300; i++)
                {
                    float a = turn + (i < 220 ? (sector + (float)r.NextDouble()) / sectors : (float)r.NextDouble()) * Mathf.PI * 2, d = Mathf.Sqrt((float)r.NextDouble()) * island.Radius * 1.15f; p = OnGround(c + new Vector3(Steady.Cos(a), 0, Steady.Sin(a)) * d);
                    if (p.y > minH && p.y < maxH && SlopeAt(p.x, p.z) < slope && Dry(p) && Free(p, radius)) return true;
                }
                p = default; return false;
            }
            void Cluster(int clusters, int count, float spread, string model, ResourceKind kind, float amount, float gap, float maxH)
            {
                for (int k = 0; k < clusters; k++)
                {
                    if (!Spot(12, 2.2f, maxH, .35f, out var m, k, clusters)) continue;
                    for (int i = 0, n = 0; i < 80 && n < count; i++)
                    {
                        var p = OnGround(m + new Vector3(Range(r, -spread, spread), 0, Range(r, -spread, spread)));
                        if (p.y < 1.6f || SlopeAt(p.x, p.z) > .5f || !Free(p, gap)) continue;
                        Nodes.Add(new NodeSpawn(model, kind, p, amount)); taken.Add((p, gap)); n++;
                    }
                }
            }
            Cluster(More(island, 5), 6, 8, "BerryBush", ResourceKind.Food, 150, 1.9f, 10);
            Cluster(More(island, 5), 3, 9, "StoneDeposit", ResourceKind.Stone, 450, 2.8f, 16);
            Cluster(More(island, 4), 2, 8, "GoldDeposit", ResourceKind.Gold, 600, 3.2f, 20);
            // fill the gaps: berries, stone and gold within a short walk of every possible harbour
            foreach (var s in Harbours(island))
                foreach (var kind in new[] { ResourceKind.Food, ResourceKind.Stone, ResourceKind.Gold })
                {
                    if (Nodes.Exists(n => n.Kind == kind && Vector3.Distance(n.Position, s.Position) < 95 && Nav.SameRegion(n.Position, s.Position))) continue;
                    for (int i = 0, n = 0; i < 400 && n < (kind == ResourceKind.Gold ? 2 : 3); i++)
                    {
                        float a = Range(r, 0, Mathf.PI * 2), gap = 3f; var p = OnGround(s.Position + new Vector3(Steady.Cos(a), 0, Steady.Sin(a)) * Range(r, 28, 85));
                        if (p.y < 1.8f || p.y > 18 || SlopeAt(p.x, p.z) > .45f || !Dry(p) || !Nav.SameRegion(p, s.Position) || !Free(p, gap)) continue;
                        Nodes.Add(kind == ResourceKind.Food ? new NodeSpawn("BerryBush", kind, p, 150) : kind == ResourceKind.Stone ? new NodeSpawn("StoneDeposit", kind, p, 450) : new NodeSpawn("GoldDeposit", kind, p, 600)); taken.Add((p, gap)); n++;
                    }
                }
            int herds = More(island, 4); for (int k = 0; k < herds; k++) if (Spot(9, 2.6f, 10, .32f, out var m, k, herds)) { Herds.Add(new HerdSpawn(AnimalKind.Deer, m, 4 + r.Next(2))); taken.Add((m, 5)); }
            if (Spot(8, 3, 16, .4f, out var b)) { Herds.Add(new HerdSpawn(AnimalKind.Boar, b, 2)); taken.Add((b, 4)); }
            // wolves live in the hills, away from every possible harbour
            var harbours = Harbours(island); for (int k = 0; k < 40; k++) if (Spot(8, 5, 30, .6f, out var w) && !harbours.Exists(h => (h.Position - w).sqrMagnitude < 62 * 62)) { Herds.Add(new HerdSpawn(AnimalKind.Wolf, w, 2 + r.Next(2))); break; }
            if (Relics.Count < 5 && Spot(5, 3, 24, .4f, out var holy)) { Relics.Add(holy); taken.Add((holy, 4.5f)); }
            PlaceForests(island, taken, harbours); PlaceRemains(island, taken, harbours.Concat(HearthSites(island)).ToList());
        }

        // ---------- forests and undergrowth ----------
        /// <summary>The kind of tree for a place: groves of one kind grow together.</summary>
        public static string TreeFor(Biome biome, float height, float grove, float pick) => biome switch
        {
            Biome.Highland => height > 17 || grove > .1f ? pick < .55f ? "PineTall" : "Pine" : grove < -.2f ? pick < .7f ? "Birch" : "Pine" : pick < .45f ? "Pine" : pick < .8f ? "PineTall" : "OakGold",
            Biome.Mediterranean => grove > .13f ? pick < .75f ? "StonePine" : "Cypress" : grove < -.12f ? pick < .8f ? "Olive" : "Cypress" : pick < .4f ? "Olive" : pick < .75f ? "StonePine" : "Oak",
            Biome.Tropical => height < 3 ? "Palm" : grove > 0 ? pick < .7f ? "Jungle" : "Palm" : pick < .45f ? "Jungle" : pick < .7f ? "Palm" : "Oak",
            _ => height > 17 ? pick < .6f ? "PineTall" : "Pine" : grove > .16f ? pick < .8f ? "Birch" : "OakGold" : grove < -.18f ? pick < .8f ? "Pine" : "PineTall" : pick < .75f ? "Oak" : pick < .88f ? "OakGold" : "Birch"
        };

        void PlaceForests(Island island, List<(Vector3 p, float r)> taken, List<HearthSite> harbours)
        {
            const float gap = 4.3f; float reach = island.Radius * 1.4f; int n = Mathf.CeilToInt(reach / gap), seed = island.Seed; var c = island.Center;
            bool Open(Vector3 p, float radius) { if (OnBridge(p, radius + 2)) return false; foreach (var t in taken) if ((t.p - p).sqrMagnitude < (t.r + radius) * (t.r + radius)) return false; return true; }
            foreach (var h in harbours) // the shore stays open where someone may found a Hearth
            {
                int r = Mathf.CeilToInt(38 / Step), hx = Mathf.RoundToInt((h.Position.x + Half) / Step), hz = Mathf.RoundToInt((h.Position.z + Half) / Step);
                for (int z = Mathf.Max(0, hz - r); z <= Mathf.Min(Resolution - 1, hz + r); z++) for (int x = Mathf.Max(0, hx - r); x <= Mathf.Min(Resolution - 1, hx + r); x++) { ref var k = ref Cover[z * Resolution + x]; k.r = (byte)Mathf.Min(k.r, 255 * Mathf.SmoothStep(0, 1, (Vector2.Distance(new Vector2(x * Step - Half, z * Step - Half), new Vector2(h.Position.x, h.Position.z)) - 20 + 8 * Noise.Fbm(x / 6f, z / 6f, 2, seed + 45)) / 14)); }
            }
            for (int z = -n; z <= n; z++) for (int x = -n; x <= n; x++)
            {
                float R(int k) => Noise.Hash(x, z, seed + k); var p = OnGround(new Vector3(c.x + (x + (R(60) - .5f) * .85f) * gap, 0, c.y + (z + (R(61) - .5f) * .85f) * gap)); if (p.y < 1.1f || p.y > 40 || IslandAt(p, 9) != island) continue;
                float slope = SlopeAt(p.x, p.z), wood = CoverAt(p).r / 255f, wet = CoverAt(p).b / 255f, chance = R(62), harbour = 99; foreach (var h in harbours) harbour = Mathf.Min(harbour, Game.Flat(h.Position, p));
                bool beach = p.y < 2.5f, palms = beach && island.Biome is Biome.Tropical or Biome.Mediterranean && !(wet > .1f) && island.Biome == Biome.Tropical; float grove = Noise.Fbm(p.x / 52, p.z / 52, 2, seed + 43), pick = R(63);
                bool tree = slope < .8f && harbour > 20 && (palms ? chance < .1f + .25f * Mathf.Clamp01(Noise.Fbm(p.x / 30, p.z / 30, 2, seed + 44) * 4) : p.y > 2 && p.y < 38 && (chance < wood * .93f || chance > (island.Biome == Biome.Mediterranean ? .965f : .982f) && wet < .3f)); // now and then a tree stands alone
                if (tree && Open(p, 1.6f)) { Nodes.Add(new NodeSpawn(palms ? "Palm" : TreeFor(island.Biome, p.y, grove, pick), ResourceKind.Wood, p, 90)); }
                // undergrowth between the trees, bushes at the edge of the forest, reeds at the lakes, rocks in the hills
                for (int k = 0; k < 2; k++)
                {
                    var q = OnGround(p + new Vector3(R(70 + k) - .5f, 0, R(72 + k) - .5f) * gap * 1.5f); float dice = R(74 + k), size = .75f + R(76 + k) * .6f, turn = R(78 + k) * 360; if (q.y < -.4f) continue; float w = CoverAt(q).r / 255f, damp = CoverAt(q).b / 255f, stony = CoverAt(q).a / 255f, edge = w * (1 - w) * 4; string what = null;
                    if (q.y < .9f || damp > .55f && q.y < 1.4f) { if (damp > .25f && dice < .62f) what = "Reeds"; else if (damp < .1f && dice < .02f) what = dice < .012f ? "RockSmall" : "Driftwood"; }
                    else if (dice < w * (island.Biome == Biome.Tropical ? .34f : .22f)) what = pick < .62f ? "Fern" : pick < .93f ? "Bush" : pick < .97f ? "Log" : "Mushrooms"; else if (dice < w * .3f + edge * .3f) what = island.Biome == Biome.Mediterranean ? "BushDry" : "Bush"; else if (dice > 1 - .055f * stony - .006f) what = p.y > 12 && R(80 + k) < .3f ? "RockLarge" : R(81 + k) < .4f ? "Rock" : "RockSmall"; else if (dice > .975f - .012f * CoverAt(q).g / 255f && q.y > 2.4f) what = island.Biome is Biome.Mediterranean or Biome.Highland ? "BushDry" : "Bush";
                    if (what == null || harbour < 17 || !Open(q, what == "RockLarge" ? 3.5f : 1.2f)) continue; Decor.Add(new DecorSpawn(what, q, size, turn));
                }
            }
        }

        // ---------- what others left behind ----------
        /// <summary>Ruins, graves, standing stones, wrecks and dead trees: only to look at, a building may replace them. They have dice of their own, so that nothing else on the island depends on them.</summary>
        void PlaceRemains(Island island, List<(Vector3 p, float r)> taken, List<HearthSite> harbours)
        {
            var r = new System.Random(island.Seed * 13 + 5); var c = new Vector3(island.Center.x, 0, island.Center.y); var kept = new List<(Vector3 p, float r)>(taken); var trees = new List<Vector3>(); foreach (var n in Nodes) if (Game.Flat(n.Position, c) < island.Radius * 1.5f) { if (n.Kind == ResourceKind.Wood) trees.Add(n.Position); else kept.Add((n.Position, 2)); }
            void Leave(string model, int count, float room, float low, float high, float uneven, bool shore = false)
            {
                count = More(island, count); float crown = room + (room < 2.5f ? .7f : 4), landing = room + (shore ? 20 : 29); for (int i = 0; i < 400 && count > 0; i++)
                {
                    float a = Range(r, 0, Mathf.PI * 2), d = Mathf.Sqrt((float)r.NextDouble()) * island.Radius * 1.2f, size = Range(r, .9f, 1.12f), turn = Range(r, 0, 360); var way = new Vector3(Steady.Cos(a), 0, Steady.Sin(a)); if (shore) for (d = island.Radius * 1.5f; d > 20 && HeightAt(c + way * d) < -.1f;) d -= 1.5f;
                    var p = OnGround(c + way * d); if (p.y < low || p.y > high || IslandAt(p, 9) != island || OnBridge(p, room + 3)) continue; bool good = true; for (int k = 0; k < 8 && good; k++) good = Mathf.Abs(HeightAt(p + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * room) - p.y) < uneven;
                    foreach (var h in harbours) good &= Game.Flat(h.Position, p) > landing; if (good) foreach (var t in trees) if ((t - p).sqrMagnitude < crown * crown) { good = false; break; } if (good) foreach (var t in kept) if ((t.p - p).sqrMagnitude < (t.r + room) * (t.r + room)) { good = false; break; } if (!good) continue;
                    if (shore) turn = Quaternion.LookRotation(new Vector3(HeightAt(p.x, p.z - 5) - HeightAt(p.x, p.z + 5), 0, HeightAt(p.x + 5, p.z) - HeightAt(p.x - 5, p.z)) + Vector3.right * .001f).eulerAngles.y + Range(r, -22, 22); // wrecks lie along the beach
                    Decor.Add(new DecorSpawn(model, p, size, turn)); kept.Add((p, room + 1)); count--;
                }
            }
            var b = island.Biome; bool south = b is Biome.Mediterranean or Biome.Tropical; Leave("OldWreck", 2, 5.5f, -.5f, .8f, 2.6f, true); Leave("OldTemple", b == Biome.Mediterranean ? 2 : south ? 1 : 0, 5, 2.4f, 18, .7f); Leave("OldWall", south ? 1 : 2, 4.4f, 2.4f, 18, .7f); Leave("OldStones", b == Biome.Mediterranean ? 0 : b == Biome.Highland ? 2 : 1, 3.4f, 3, 26, .8f);
            Leave("OldGraves", 1 + r.Next(2), 3.6f, 2.4f, 16, .5f); Leave("OldBattle", 2, 2.8f, 2, 20, .8f); Leave("OldCairn", 2, 1.6f, 9, 34, 1); Leave("OldBones", south ? 2 : 1, 3, 1.6f, 18, .6f); Leave("DeadTree", b == Biome.Tropical ? 5 : 8, 2.2f, 2, 24, 1.4f); Leave("DeadTree2", b == Biome.Tropical ? 4 : 8, 2.2f, 2, 24, 1.4f); Leave("DeadPine", south ? 2 : 12, 1.6f, 2, 34, 1.6f);
        }

        void PlaceStarts(System.Random r)
        {
            float best = -1;
            Vector3 Water() { for (int i = 0; i < 500; i++) { var p = new Vector3(Range(r, -Half + 45, Half - 45), 0, Range(r, -Half + 45, Half - 45)); if (Nav.IsSailable(p) && ShoreDistance(p) > 45) return p; } return Vector3.zero; }
            for (int i = 0; i < 160; i++)
            {
                Vector3 a = Water(), b = Water(); float d = Vector3.Distance(a, b);
                if (!Nav.Connected(a, b, true) || a == Vector3.zero || b == Vector3.zero) continue;
                if (d > best) { best = d; Starts[0] = a; Starts[1] = b; }
                if (d > Size * .52f && i > 6) break;
            }
            for (int s = 2; s < Starts.Length; s++) // everybody else begins as far away from the others as possible
            {
                best = -1; Starts[s] = Starts[s - 2]; for (int i = 0; i < 160; i++) { var c = Water(); if (c == Vector3.zero || !Nav.Connected(c, Starts[0], true)) continue; float near = float.MaxValue; for (int k = 0; k < s; k++) near = Mathf.Min(near, Vector3.Distance(c, Starts[k])); if (near > best) { best = near; Starts[s] = c; } }
            }
        }

        float ShoreDistance(Vector3 p)
        {
            for (float r = 10; r < 130; r += 8) for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; if (HeightAt(p + new Vector3(Steady.Cos(a), 0, Steady.Sin(a)) * r) > 0) return r; }
            return 130;
        }
    }
}
