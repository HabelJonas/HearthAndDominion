using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace HearthAndDominion.Tests
{
    public sealed class MapTests
    {
        static readonly ResourceKind[] Land = { ResourceKind.Wood, ResourceKind.Food, ResourceKind.Stone, ResourceKind.Gold }; // water comes from wells

        [Test] public void EveryMapIsPlayable([NUnit.Framework.Range(1, 12)] int seed) => Playable(new IslandMap(seed), seed);
        [Test]
        public void EveryBroadMapIsPlayable([NUnit.Framework.Range(1, 12)] int seed) => Playable(new IslandMap(seed, broad: true), seed);
        static void Playable(IslandMap map, int seed)
        {
            Vector3 a = map.Starts[0], b = map.Starts[1]; int good = 0;
            Assert.GreaterOrEqual(map.Islands.Count, 5, "islands"); Assert.Greater(Vector3.Distance(a, b), 420, "ships start far apart"); Assert.Greater(Vector3.Distance(a, b), Balance.ShipSight * 2, "ships cannot see each other");
            Assert.IsTrue(map.Nav.IsSailable(a) && map.Nav.IsSailable(b) && map.Nav.SameRegion(a, b), "ships start in the same open sea");
            foreach (var island in map.Islands)
            {
                bool site = map.HearthSites(island).Any(s => map.Nav.SameRegion(a, s.Anchorage)); var own = map.Nodes.Where(n => map.IslandAt(n.Position) == island).ToList();
                if (site && Land.All(k => own.Any(n => n.Kind == k))) good++;
            }
            // every shore a player may pick has all resources within reach
            int shores = 0, rich = 0; foreach (var s in map.Islands.SelectMany(map.HearthSites)) { shores++; if (Land.All(k => map.Nodes.Any(n => n.Kind == k && map.Nav.SameRegion(n.Position, s.Position) && Game.Flat(n.Position, s.Position) < (k == ResourceKind.Gold ? 130 : 110)))) rich++; }
            Debug.Log($"PLAYTEST map {seed}: {map.Islands.Count} islands, {shores} shores, {rich} with everything near, starts {Vector3.Distance(a, b):0} apart"); Assert.Greater(rich, shores * .95f, "shores with all resources near");
            Assert.GreaterOrEqual(map.Relics.Count, 3, "relics"); foreach (var kind in new[] { AnimalKind.Deer, AnimalKind.Boar, AnimalKind.Wolf }) Assert.IsTrue(map.Herds.Exists(h => h.Kind == kind), kind + " on the map"); Debug.Log($"PLAYTEST map {seed}: {map.Relics.Count} relics, {string.Join(", ", map.Herds.GroupBy(h => h.Kind).Select(g => g.Count() + " herds of " + g.Key))}, {map.Nodes.Count(n => n.Kind == ResourceKind.Gold)} gold");
            Assert.GreaterOrEqual(good, 4, "islands with a harbour site and wood, food and stone");
        }

        [Test] public void BridgesJoinIslandsAndLeaveTheSeaOpen([NUnit.Framework.Range(1, 12)] int seed) => Bridged(new IslandMap(seed), seed);
        [Test]
        public void BridgesJoinBroadIslands([NUnit.Framework.Range(1, 12)] int seed) => Bridged(new IslandMap(seed, broad: true), seed);
        static void Bridged(IslandMap map, int seed)
        {
            var path = new System.Collections.Generic.List<Vector3>(); Assert.GreaterOrEqual(map.Bridges.Count, 1, "land bridges"); var c = map.Islands.ToDictionary(i => i, i => map.HearthSites(i));
            foreach (var b in map.Bridges)
            {
                Vector3 V(Vector2 p) => new(p.x, 0, p.y); Assert.IsTrue(map.Nav.Nearest(V(b.Line[0]), false, 15, out var from)); Assert.IsTrue(map.Nav.Nearest(V(b.Line[^1]), false, 15, out var to)); Assert.IsTrue(map.Nav.SameRegion(from, to), "both shores are one land"); Assert.IsTrue(map.Nav.FindPath(from, to, false, path)); Assert.Less(Game.Flat(path[^1], to), 6, "people can walk over");
                foreach (var p in b.Line) { Assert.Greater(map.HeightAt(V(p)), .8f, "dry"); Assert.IsFalse(map.Nodes.Exists(n => Game.Flat(n.Position, V(p)) < 12), "nothing stands in the way"); }
            }
            var sites = c.Values.SelectMany(s => s).ToList(); int open = sites.Count(s => map.Nav.SameRegion(map.Starts[0], s.Anchorage)); int pairs = 0, joined = 0; foreach (var i in map.Islands) foreach (var k in map.Islands) if (i != k && c[i].Count > 0 && c[k].Count > 0) { pairs++; if (map.Nav.SameRegion(c[i][0].Position, c[k][0].Position)) joined++; }
            map.Nav.FindPath(map.Starts[0], map.Starts[1], true, path); float way = 0; var at = map.Starts[0]; foreach (var p in path) { way += Game.Flat(at, p); at = p; }
            Debug.Log($"PLAYTEST bridges {seed}: {map.Bridges.Count} between {map.Islands.Count} islands, {string.Join("/", map.Bridges.Select(b => Mathf.RoundToInt(b.Line.Zip(b.Line.Skip(1), Vector2.Distance).Sum())))} m long, {100 * joined / pairs}% of island pairs joined, {open} of {sites.Count} shores reached by ship, ships sail {way:0} m for {Game.Flat(map.Starts[0], map.Starts[1]):0} m"); Assert.Greater(open, sites.Count * .95f, "the sea stays open");
        }

        [Test] public void RuinsKeepOutOfTheWay([NUnit.Framework.Range(1, 12)] int seed) => Tidy(new IslandMap(seed), seed);
        [Test]
        public void RuinsKeepOutOfTheWayOnBroadIslands([NUnit.Framework.Range(1, 12)] int seed) => Tidy(new IslandMap(seed, broad: true), seed);
        static void Tidy(IslandMap map, int seed)
        {
            var old = map.Decor.Where(d => d.Model.StartsWith("Old") || d.Model.StartsWith("Dead")).ToList(); var sites = map.Islands.SelectMany(i => map.HearthSites(i).Where(s => map.IslandAt(s.Position) == i)).ToList(); Debug.Log($"PLAYTEST ruins {seed}: " + string.Join(", ", old.GroupBy(d => d.Model).Select(g => g.Count() + " " + g.Key)));
            foreach (var kind in new[] { "OldWreck", "OldWall", "OldGraves", "OldBattle", "OldBones", "OldCairn", "DeadTree", "DeadPine" }) Assert.IsTrue(old.Exists(d => d.Model == kind), kind + " somewhere on the map");
            foreach (var d in old)
            {
                Assert.IsFalse(map.OnBridge(d.Position, 2), d.Model + " on a bridge"); foreach (var s in sites) Assert.Greater(Game.Flat(s.Position, d.Position), 18, d.Model + " where people land"); if (d.Room == 0) continue;
                foreach (var n in map.Nodes) Assert.Greater(Game.Flat(n.Position, d.Position), d.Room, $"{d.Model} on top of {n.Kind}"); if (d.Model != "OldWreck") Assert.Greater(d.Position.y, 1, d.Model + " stands on dry land");
            }
        }

        [Test] public void SameSeedGivesSameMap() { var a = new IslandMap(77); var b = new IslandMap(77); CollectionAssert.AreEqual(a.Heights, b.Heights); CollectionAssert.AreEqual(a.Starts, b.Starts); }

        [Test]
        public void ShipPathsStayOnWater()
        {
            var map = new IslandMap(5); var path = new System.Collections.Generic.List<Vector3>(); Assert.IsTrue(map.Nav.FindPath(map.Starts[0], map.Starts[1], true, path)); var p = map.Starts[0];
            foreach (var q in path) { for (float t = 0; t <= 1; t += .02f) Assert.Less(map.HeightAt(Vector3.Lerp(p, q, t)), -1f); p = q; }
        }

        /// <summary>Every size with every number of islands: all the islands that were promised, room for everybody, and a way by sea to each of them.</summary>
        [Test] public void TheWorldIsAsBigAsChosen([Values(MapSize.Small, MapSize.Medium, MapSize.Large)] MapSize size, [Values(Isles.Few, Isles.Some, Isles.Many)] Isles isles) => AsChosen(size, isles, false);
        [Test]
        public void TheBroadWorldIsAsBigAsChosen([Values(MapSize.Small, MapSize.Medium, MapSize.Large)] MapSize size, [Values(Isles.Few, Isles.Some, Isles.Many)] Isles isles) => AsChosen(size, isles, true);
        static void AsChosen(MapSize size, Isles isles, bool broad)
        {
            for (int seed = 1; seed <= 3; seed++)
            {
                var map = new IslandMap(seed, 4, size, isles, broad); Assert.AreEqual(IslandMap.WidthOf(size, broad), IslandMap.Size); Assert.AreEqual(IslandMap.Resolution * IslandMap.Resolution, map.Heights.Length); int want = IslandMap.CountOf(size, isles); Assert.GreaterOrEqual(want, 4);
                Assert.GreaterOrEqual(map.Islands.Count, size == MapSize.Medium && isles == Isles.Some && !broad ? want - 1 : want, $"islands of seed {seed}"); Assert.LessOrEqual(map.Islands.Count, want); if (broad) Assert.Greater(map.Islands.Min(i => i.Radius), 150, $"room to build on every island of seed {seed}"); var homes = map.Islands.Select(i => map.HearthSites(i)).ToList(); Assert.GreaterOrEqual(homes.Count(h => h.Count > 0), 4, $"everybody finds an island on seed {seed}");
                for (int s = 0; s < 4; s++) { Assert.IsTrue(map.Nav.IsSailable(map.Starts[s])); for (int k = 0; k < s; k++) { Assert.IsTrue(map.Nav.Connected(map.Starts[s], map.Starts[k], true)); Assert.Greater(Vector3.Distance(map.Starts[s], map.Starts[k]), 150, $"far apart on seed {seed}"); } }
                foreach (var h in homes.Where(h => h.Count > 0)) Assert.IsTrue(h.Any(p => map.Nav.Connected(map.Starts[0], p.Anchorage, true)), "a ship gets there"); foreach (var i in map.Islands) { Assert.Less(Mathf.Abs(i.Center.x) + i.Radius, IslandMap.Half); foreach (var kind in new[] { ResourceKind.Wood, ResourceKind.Food, ResourceKind.Stone, ResourceKind.Gold }) Assert.IsTrue(map.Nodes.Any(n => n.Kind == kind && map.IslandAt(n.Position) == i), $"{kind} on every island"); }
                Debug.Log($"PLAYTEST world {size} {isles} seed {seed}: {map.Islands.Count} islands of {map.Islands.Min(i => i.Radius):0} to {map.Islands.Max(i => i.Radius):0} m, {map.Bridges.Count} bridges, {map.Nodes.Count} things to gather, narrows {map.Nav.Narrows:0} m");
            }
        }
        /// <summary>A number always gives the same land, on every system and in every version. Saved games and friends count on it.</summary>
        [Test]
        [TestCase(1, MapSize.Small, Isles.Some, false, "aea86f9cb92dd73f")]
        [TestCase(7, MapSize.Small, Isles.Many, false, "f0f2abcd21f55356")]
        [TestCase(9, MapSize.Medium, Isles.Some, false, "bef237d8b653e600")]
        [TestCase(10, MapSize.Small, Isles.Some, true, "8a828fdee3a3617f")]
        public void TheLandStaysAsItWas(int seed, MapSize size, Isles isles, bool broad, string sum)
        {
            ulong h = 14695981039346656037; foreach (float v in new IslandMap(seed, 2 + seed % 3, size, isles, broad).Heights) foreach (byte b in System.BitConverter.GetBytes(v)) h = unchecked((h ^ b) * 1099511628211); Assert.AreEqual(sum, h.ToString("x16"));
        }

        /// <summary>The sine for the making of the world gives what that of Linux gives.</summary>
        [Test]
        public void TheSteadySineIsTheUsualOne()
        {
            var r = new System.Random(1); int other = 0; for (int i = 0; i < 1000000; i++) { float x = ((float)r.NextDouble() - .5f) * (i % 2 == 0 ? 13 : 1400); if (Steady.Sin(x) != (float)System.Math.Sin(x) || Steady.Cos(x) != (float)System.Math.Cos(x)) other++; } Assert.LessOrEqual(other, Application.platform == RuntimePlatform.LinuxEditor ? 0 : 5);
        }

        /// <summary>The point of the broad worlds: at least twice as much flat land for houses on an island.</summary>
        [Test]
        public void BroadIslandsHaveMoreRoomForHouses([Values(3, 5, 8)] int seed)
        {
            float Plots(bool broad) { var map = new IslandMap(seed, broad: broad); int n = 0; for (float z = -IslandMap.Half; z < IslandMap.Half; z += 9) for (float x = -IslandMap.Half; x < IslandMap.Half; x += 9) { float lo = 99, hi = -99; for (int a = 0; a < 4; a++) { float h = map.HeightAt(x + a % 2 * 9, z + a / 2 * 9); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h); } if (lo > 1 && hi - lo < 4) n++; } return n / (float)map.Islands.Count; }
            float narrow = Plots(false), broad = Plots(true); Debug.Log($"PLAYTEST plots of 9 m for each island, seed {seed}: {narrow:0} and {broad:0}"); Assert.Greater(broad, narrow * 2);
        }
        [SetUp] public void NoMatch() => MatchBase.Leave();
        [TearDown] public void UsualSize() => _ = new IslandMap(1);
    }
}
