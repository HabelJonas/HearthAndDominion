using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Everything stands on squares, walls run straight or at 45 degrees, and nothing leaks.</summary>
    public sealed class GridTests : MatchBase
    {
        readonly List<Vector3> way = new();
        bool Gets(Player p, Vector3 from, Vector3 to) => game.Map.Nav.FindPath(from, to, false, way, null, .8f, p.Index) && game.Map.Nav.Arrives;
        IEnumerator Ready(int seed, CivKind me = CivKind.Germans) { goods = true; yield return Settled(seed, me, me == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Calm(); game.Fog.Revealed = true; foreach (var p in game.Players) p.Reach(Age.Dominion); }
        /// <summary>An octagon of walls. Its corners, clockwise.</summary>
        static Vector3[] Octagon(Vector3 at, int far, int side) => new[] { (-side, far), (side, far), (far, side), (far, -side), (side, -far), (-side, -far), (-far, -side), (-far, side) }.Select(c => at + new Vector3(c.Item1, 0, c.Item2) * Raster.Side).ToArray();
        List<Building> Around(BuildingKind kind, Vector3 at, int far, int side) { var c = Octagon(at, far, side); var made = new List<Building>(); for (int i = 0; i < 8; i++) made.AddRange(game.PlaceWall(Me, kind, c[i], c[(i + 1) % 8], clear: true)); Finish(made); return made; }
        Vector3 Room(int far, int side) { for (int i = 0; i < 4000; i++) { var q = Raster.Middle(Raster.At(Me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (45 + i * .03f))); var c = Octagon(q, far, side); if (Gets(Me, q, Me.Home.Doorstep) && Enumerable.Range(0, 8).All(k => game.WallLine(Me, BuildingKind.Wall, c[k], c[(k + 1) % 8]).All(s => s.Problem == null) && game.Map.Nav.IsWalkable(q + (c[k] - q) * 1.4f))) return game.Map.OnGround(q); } Assert.Fail("no room for a round wall"); return default; }

        /// <summary>However it is placed, a building fills its squares exactly, no two share one, and the model keeps inside of its own.</summary>
        [UnityTest]
        public IEnumerator BuildingsFillTheirSquares([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Ready(2, civ); var dice = new System.Random(5); foreach (var kind in Balance.BuildMenu.Concat(Balance.Buildings.Keys.Where(k => Balance.Buildings[k].Landmark && game.WhyNot(Me, k) == null).Take(3))) for (int n = 0; n < 2; n++)
            {
                Building b = null; string why = ""; for (int i = 0; i < 4000 && !b; i++) { var q = Me.Home.transform.position + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (22 + i * .04f); var turn = Quaternion.Euler(0, dice.Next(360), 0); if (Balance.AtShore(kind) && !game.Map.FindShoreSite(kind, q, 14, out q, out turn)) continue; if (game.CanPlace(Me, kind, q, turn, out why, true)) b = game.PlaceBuilding(Me, kind, game.Map.OnGround(q), turn, true); } if (!b) { if (n == 0) Debug.Log($"PLAYTEST no room for a {kind}: {why}"); break; } b.Work(9000);
                var f = b.Foot; Assert.AreEqual(0, Mathf.DeltaAngle(0, b.transform.eulerAngles.y * 4), .1f, kind + " looks north, east, south or west"); foreach (var (x, z) in new[] { (-f.X, -f.Z), (f.X, f.Z) }) { var c = f.World(x, z) / Raster.Side; if (kind != BuildingKind.Well) Assert.Less(Mathf.Abs(c.x - Mathf.Round(c.x)) + Mathf.Abs(c.z - Mathf.Round(c.z)), .01f, $"{kind}: its corner lies at {c}"); }
                var own = Game.Squares(kind, b.transform.position, b.transform.rotation).ToList(); Assert.AreEqual(b.Info.Plot.x * b.Info.Plot.y, own.Distinct().Count()); foreach (var s in own) Assert.AreSame(b, game.BuildingOn(s));
                if (Balance.AtShore(kind)) continue; float over = 0; foreach (var m in b.Model.GetComponentsInChildren<MeshFilter>()) foreach (var v in m.sharedMesh.vertices) { var p = m.transform.TransformPoint(v); float up = p.y - b.transform.position.y; if (up > .1f && up < 2.5f) over = Mathf.Max(over, new Footprint(b.transform.position, b.transform.rotation, new BuildingInfo { Foot = (Vector2)b.Info.Plot * 1.5f }, true).Outside(p)); } Assert.Less(over, .3f, $"{b.Shape} reaches over the edge");
            }
            foreach (var b in Me.Buildings) foreach (var o in Me.Buildings) if (b != o && !b.IsWall && !o.IsWall) Assert.IsFalse(b.Foot.Overlaps(o.Foot, -.05f), $"{b.Title} and {o.Title}");
        }

        /// <summary>Whatever two points somebody draws from and to: every piece touches the next one, and the line bends once at most.</summary>
        [Test]
        public void LinesBendOnceAtMost()
        {
            var dice = new System.Random(3); for (int i = 0; i < 400; i++)
            {
                Vector2Int a = new(dice.Next(-20, 20), dice.Next(-20, 20)), b = new(dice.Next(-20, 20), dice.Next(-20, 20)); foreach (bool late in new[] { false, true })
                {
                    var line = Raster.Way(a, b, late); Assert.AreEqual(a, line[0]); Assert.AreEqual(b, line[^1]); var steps = line.Skip(1).Zip(line, (q, p) => q - p).ToList(); foreach (var s in steps) Assert.IsTrue(Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y)) == 1, $"{a} to {b}: a step of {s}"); Assert.LessOrEqual(steps.Skip(1).Zip(steps, (q, p) => q != p ? 1 : 0).Sum(), 1, $"{a} to {b} bends more than once");
                }
                var near = Raster.Tidy(a, b) - a; Assert.IsTrue(near.x == 0 || near.y == 0 || Mathf.Abs(near.x) == Mathf.Abs(near.y) || near == b - a, "beside a straight line it becomes one"); Assert.LessOrEqual((Raster.Tidy(a, b) - b).magnitude, 6);
            }
        }

        /// <summary>For every way in which a piece of wall can be joined to others there is a model.</summary>
        [UnityTest]
        public IEnumerator EveryCornerHasAModel()
        {
            yield return Load(1); int shapes = 0; var seen = new HashSet<string>(); for (int links = 0; links < 256; links++)
            {
                bool can = true; for (int k = 1; k < 8; k += 2) if ((links >> k & 1) != 0 && ((links >> k - 1 & 1) != 0 || (links >> (k + 1 & 7) & 1) != 0)) can = false; if (!can) continue; shapes++; // over a corner only when both squares beside it are free
                foreach (var kind in new[] { BuildingKind.Wall, BuildingKind.Palisade }) foreach (var civ in Civilization.All) for (int i = 0; i < 16; i++) { string model = Building.ModelOf(kind, civ, Age.Kingdom) + Building.Look(kind, links, new(i & 3, i >> 2)); if (!seen.Add(model)) continue; Assert.IsTrue(game.Assets.Models.Any(m => m.name == model), model); Assert.IsTrue(ModelPoints.All.ContainsKey(model), model); }
            }
            Assert.Greater(shapes, 40); Debug.Log($"PLAYTEST {shapes} ways to join walls, {seen.Count} models");
        }

        /// <summary>A round wall with sides at 45 degrees: closed for everyone, one can walk all the way round on top, and gates in slanted sides work like all others.</summary>
        [UnityTest]
        public IEnumerator RoundWallsAreClosed([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Ready(4, civ); var at = Room(9, 4); var ring = Around(BuildingKind.Wall, at, 9, 4); Assert.AreEqual(4 * 8 + 4 * 5, ring.Count); foreach (var b in ring) Assert.AreEqual(2, Enumerable.Range(0, 8).Count(k => (b.Links >> k & 1) != 0), "every piece has two neighbours"); Assert.AreEqual(8, ring.Count(b => !b.Even), "and there are eight corners");
            for (int i = 0; i < 16; i++) { var outside = at + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * 40; if (game.Map.Nav.IsWalkable(outside)) foreach (var p in game.Players) Assert.IsFalse(Gets(p, outside, at), $"closed from {i * 22.5f} degrees"); }
            var round = game.AlongTheTop(ring[0], ring[ring.Count / 2]); Assert.Greater(round.Count, ring.Count / 2 - 2, "along the top to the other side"); var men = new List<Soldier>(); for (int i = 0; i < 3; i++) men.Add(At<Soldier>(Me, UnitKind.Archer, at + new Vector3(i * 2, 0, 0))); foreach (var m in men) Assert.IsTrue(m.Man(ring[2])); Assert.IsTrue(Run(40, () => men.All(m => m.OnTop)), string.Join(", ", men.Select(m => m.Status)));
            var spots = new[] { (BuildingKind.Gate, 1), (BuildingKind.Gate, 3), (BuildingKind.Gate, 4) }; foreach (var (kind, e) in spots)
            {
                var side = at + Raster.Turn(e) * Vector3.forward * ((e & 1) != 0 ? 6.5f * Raster.Slant : 9 * Raster.Side); var gate = game.PlaceGate(Me, kind, side, Quaternion.identity, true); Assert.IsNotNull(gate, "a gate into side " + e); Assert.AreEqual((e & 1) != 0, Raster.Leans(gate.transform.rotation), "it runs with the wall"); Assert.Greater(Vector3.Dot(gate.transform.forward, gate.transform.position - Me.Home.transform.position), 0, "looks away from home"); Finish(new[] { gate }); yield return null;
                Vector3 outer = gate.transform.position + (gate.transform.position - at).normalized * 14; Assert.IsTrue(Gets(Me, outer, at), "open for its own people"); float length = 0; var p = outer; foreach (var q in way) { length += Game.Flat(p, q); p = q; } Assert.Less(length, Game.Flat(outer, at) + 8, "straight through it"); Assert.IsFalse(Gets(Foe, outer, at), "and closed for the enemy");
            }
            var beyond = Me.Buildings.Where(b => b.Kind == BuildingKind.Wall && b.Posts > 0).OrderByDescending(b => Game.Flat(b.transform.position, men[0].transform.position)).First(); Assert.IsTrue(men[0].Man(beyond)); bool fell = false; Assert.IsTrue(Run(60, () => { fell |= !men[0].OnTop; return Game.Flat(men[0].transform.position, beyond.transform.position) < 4 && !men[0].IsMoving; }), men[0].Status); Assert.IsFalse(fell, "over the gates to the other side without coming down");
            // one piece less, and everybody gets in
            var hole = Me.Buildings.First(b => b.Kind == BuildingKind.Wall && Raster.IsSlanted(b.Links)); var gap = hole.transform.position; game.Demolish(hole); yield return null; Assert.IsTrue(Gets(Foe, gap + (gap - at).normalized * 14, at), "open where a slanted piece is missing");
        }

        /// <summary>Siege towers lean on slanted walls too. Sent to a corner or right beside a gate, where there is no room, they take the closest piece where they fit.</summary>
        [UnityTest]
        public IEnumerator SiegeTowersFindRoomAtTheWall([Values(CivKind.Germans, CivKind.Greeks)] CivKind foe)
        {
            yield return Ready(4, foe == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); var at = Room(10, 5); var ring = Around(BuildingKind.Wall, at, 10, 5); var gate = game.PlaceGate(Me, BuildingKind.Gate, at + Vector3.forward * 30, Quaternion.identity, true); Assert.IsNotNull(gate); Finish(new[] { gate }); yield return null; var walls = ring.Where(b => b.Here()).ToList();
            foreach (var (what, wall) in new[] { ("a slanted piece", walls.Where(b => Raster.IsSlanted(b.Links)).OrderBy(b => Game.Flat(b.transform.position, at + Raster.Turn(1) * Vector3.forward * 7.5f * Raster.Slant)).First()), ("beside the gate", walls.OrderBy(b => Game.Flat(b.transform.position, gate.transform.position)).First()), ("a corner", walls.First(b => !b.Even)) })
            {
                var away = (wall.transform.position - at).normalized; var tower = At<Soldier>(Foe, UnitKind.SiegeTower, wall.transform.position + away * 15); var second = At<Soldier>(Foe, UnitKind.SiegeTower, wall.transform.position + away * 22); tower.Assault(wall); second.Assault(wall); Assert.IsTrue(Run(60, () => tower.Docked && second.Docked), $"{what}: both towers dock: {tower.Status}, {second.Status}"); Assert.AreNotSame(tower.Docked, second.Docked, what); Assert.Greater(Game.Flat(tower.transform.position, second.transform.position), 4, what + ": side by side"); Assert.Less(Game.Flat(tower.Docked.transform.position, wall.transform.position), 14, what); Assert.IsTrue(tower.Docked.Even, what); var foot = new Footprint(tower.transform.position, tower.transform.rotation, new BuildingInfo { Foot = new Vector2(2, 2.2f) }, true); foreach (var b in Me.Buildings) if (b != tower.Docked) Assert.IsFalse(b.Foot.Overlaps(foot), $"{what}: it stands in a {b.Title}"); Assert.Less(Mathf.Abs(Vector3.Dot(tower.transform.forward, tower.Docked.Foot.Forward)), 1.01f); Assert.Greater(Mathf.Abs(Vector3.Dot(tower.transform.forward, tower.Docked.Foot.Forward)), .99f, what + ": it looks straight at the wall");
                var men = new List<Soldier>(); for (int i = 0; i < 6; i++) men.Add(At<Soldier>(Foe, UnitKind.Spearman, tower.transform.position - tower.transform.forward * (7 + i % 2 * 2) + tower.transform.right * (i / 2 * 2 - 2))); foreach (var m in men) m.MoveTo(at); Assert.IsTrue(Run(60, () => men.All(m => Game.Flat(m.transform.position, at) < 12)), $"{what}: everyone gets over: " + string.Join(", ", men.Select(m => m.Status))); foreach (var m in men.Append(tower).Append(second).ToList()) m.Hurt(1e6f, null); Run(1);
            }
            Assert.IsTrue(walls.All(b => b.Here() && b.Life > .99f), "and nothing is broken");
        }

        /// <summary>A wall can be drawn over a wooden one, at 45 degrees as well, and the pieces beside it join it.</summary>
        [UnityTest]
        public IEnumerator StoneTakesThePlaceOfWoodAtEveryAngle()
        {
            yield return Ready(4); var at = Room(8, 4); var wood = Around(BuildingKind.Palisade, at, 8, 4); var gate = game.PlaceGate(Me, BuildingKind.PalisadeGate, at + Raster.Turn(1) * Vector3.forward * 6 * Raster.Slant, Quaternion.identity, true); Assert.IsNotNull(gate); Finish(new[] { gate }); yield return null; var c = Octagon(at, 8, 4); var stone = new List<Building>(); for (int i = 0; i < 8; i++) stone.AddRange(game.PlaceWall(Me, BuildingKind.Wall, c[i], c[(i + 1) % 8], clear: true)); Finish(stone); yield return null;
            Assert.AreEqual(0, Me.Buildings.Count(b => b.Kind == BuildingKind.Palisade), "no wood is left"); Assert.IsFalse(wood.Any(b => b)); var outside = at + Raster.Turn(1) * Vector3.forward * 45; Assert.IsTrue(gate.Here() && Gets(Me, outside, at), "the wooden gate stays open for its people"); Assert.IsFalse(Gets(Foe, outside, at)); Assert.IsTrue(stone.All(b => Enumerable.Range(0, 8).Count(k => (b.Links >> k & 1) != 0) == 2));
        }

        /// <summary>Workshops have a yard in front of the house. People get into it even when houses stand all around, because the way in stays free.</summary>
        [UnityTest]
        public IEnumerator YardsStayOpen([Values(BuildingKind.Bakery, BuildingKind.Brewery, BuildingKind.Weaver)] BuildingKind kind)
        {
            yield return Ready(2, kind == BuildingKind.Brewery ? CivKind.Greeks : CivKind.Germans); var shop = Put(Me, kind, 40, true); var f = shop.Foot; Vector3 front = shop.transform.forward, side = shop.transform.right; Assert.IsFalse(game.CanPlace(Me, BuildingKind.House, game.Map.OnGround(f.World(0, f.Z + 4.5f)), shop.transform.rotation, out var why, true)); StringAssert.Contains("yard", why); Assert.IsFalse(game.CanPlaceWall(Me, BuildingKind.Wall, Raster.Middle(Raster.At(f.World(1, f.Z + 1.5f))), Quaternion.identity, out why, true)); StringAssert.Contains("yard", why);
            int around = 0; foreach (var (x, z) in new[] { (-10.5f, 1.5f), (10.5f, 1.5f), (-10.5f, -7.5f), (10.5f, -7.5f), (0, -10.5f), (-4.5f, 13.5f), (4.5f, 13.5f) }) if (game.PlaceBuilding(Me, BuildingKind.House, game.Map.OnGround(f.World(x, z)), shop.transform.rotation, true) is { } h) { h.Work(9000); around++; } Assert.Greater(around, 1, "houses right beside it");
            var men = new List<Villager>(); for (int i = 0; i < 3; i++) { var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); v.Gather(shop.Source); men.Add(v); } float before = Me.Stock[shop.Info.Makes.Value]; Assert.IsTrue(Run(120, () => Me.Stock[shop.Info.Makes.Value] > before + 10), "goods are made: " + string.Join(", ", men.Select(m => m.Status)));
            Assert.IsTrue(Run(40, () => men.Any(m => shop.Foot.Contains(m.transform.position))), "in the yard"); for (int i = 0; i < 300; i++) { game.Tick(.1f); foreach (var m in men) Assert.IsFalse(game.Map.Nav.InWall(m.transform.position, -.3f, null, Me.Index), "nobody walks through the house"); }
        }

        // ---------- buildings side by side ----------
        /// <summary>Squares a walker can get to from here when every building is as wide as its squares: straight on, and over a corner only when both squares beside it are free.</summary>
        HashSet<Vector2Int> Flood(Vector2Int from, Vector2Int low, Vector2Int high)
        {
            bool Free(Vector2Int s) => (game.BuildingOn(s) is not { } b || b.Kind == BuildingKind.Farm) && game.Map.Nav.IsWalkable(Raster.Middle(s), Me.Index); var seen = new HashSet<Vector2Int> { from }; var next = new Queue<Vector2Int>(seen); while (next.Count > 0) { var s = next.Dequeue(); for (int k = 0; k < 8; k++) { var t = s + Raster.Around[k]; if (t.x < low.x || t.y < low.y || t.x > high.x || t.y > high.y || seen.Contains(t) || !Free(t) || (k & 1) != 0 && !(Free(s + Raster.Around[k - 1]) && Free(s + Raster.Around[k + 1 & 7]))) continue; seen.Add(t); next.Enqueue(t); } } return seen;
        }
        /// <summary>For the message when something is wrong: north is up, # a building, w a well, ~ steep or wet, + what can be reached, A and B.</summary>
        string Map(Vector2Int low, Vector2Int high, Vector2Int a, Vector2Int b, HashSet<Vector2Int> there) => string.Join("\n", Enumerable.Range(0, high.y - low.y + 1).Select(r => string.Concat(Enumerable.Range(low.x, high.x - low.x + 1).Select(x => { var s = new Vector2Int(x, high.y - r); return s == a ? 'A' : s == b ? 'B' : game.BuildingOn(s) is { } o ? o.Kind == BuildingKind.Well ? 'w' : o.Kind == BuildingKind.Farm ? 'f' : '#' : !game.Map.Nav.IsWalkable(Raster.Middle(s), Me.Index) ? '~' : there.Contains(s) ? '+' : '.'; }))));
        /// <summary>Buildings of all kinds, crammed together at random: wherever two of them touch there is no way through, not at a well, not through a yard. And wherever there is a free square between them, there is one.</summary>
        [UnityTest]
        public IEnumerator NobodyWalksBetweenBuildings([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            yield return Ready(seed, seed % 2 == 0 ? CivKind.Germans : CivKind.Greeks); var dice = new System.Random(seed); var at = Room(8, 4); foreach (var n in game.Nodes.Where(n => !n.Owner && Game.Flat(n.Position, at) < 50).ToList()) n.Remove(); var kinds = new[] { BuildingKind.House, BuildingKind.Well, BuildingKind.Bakery, BuildingKind.Well, BuildingKind.Weaver, BuildingKind.Storehouse, BuildingKind.Well, BuildingKind.Brewery, BuildingKind.Workshop, BuildingKind.Lookout, BuildingKind.Farm, BuildingKind.Smithy, BuildingKind.ArrowTower, BuildingKind.Palisade, BuildingKind.Wall };
            var town = new List<Building>(); string why = ""; for (int i = 0; i < 6000 && town.Count < 34; i++) { var kind = kinds[dice.Next(kinds.Length)]; var q = at + new Vector3(dice.Next(-12, 13), 0, dice.Next(-12, 13)) * Raster.Side; var turn = Raster.Turn(dice.Next(4) * 2); if (town.Count > 0 && !Game.Squares(kind, Raster.Snap(q, Balance.Buildings[kind].Plot, Raster.Quarter(turn)), turn).Any(s => Raster.Around.Any(d => game.BuildingOn(s + d) is { } o && town.Contains(o)))) continue; if (!game.CanPlace(Me, kind, q, turn, out why, true)) continue; var b = Balance.Buildings[kind].Part switch { WallPart.Piece => game.PlaceWall(Me, kind, q, q, clear: true).FirstOrDefault(), WallPart.None => game.PlaceBuilding(Me, kind, game.Map.OnGround(q), turn, true), _ => game.PlaceGate(Me, kind, q, turn, true) }; if (b) town.Add(b); }
            Finish(town); yield return null; Assert.Greater(town.Count(b => b.Here()), 20, why); Vector2Int low = Raster.At(at) - Vector2Int.one * 17, high = Raster.At(at) + Vector2Int.one * 17; var spots = new List<Vector2Int>(); for (int i = 0; i < 4000 && spots.Count < 60; i++) { var s = new Vector2Int(dice.Next(low.x + 3, high.x - 2), dice.Next(low.y + 3, high.y - 2)); if (game.BuildingOn(s) is null && game.Map.Nav.IsWalkable(Raster.Middle(s), Me.Index) && Raster.Around.All(d => game.BuildingOn(s + d) is not null || game.Map.Nav.IsWalkable(Raster.Middle(s + d), Me.Index))) spots.Add(s); } // not beside a slope: people may take the last steps over steep ground
            int ways = 0, closed = 0; foreach (var a in spots.Take(25)) { var there = Flood(a, low, high); foreach (var b in spots)
            {
                Vector3 p = Raster.Middle(a), q = Raster.Middle(b); bool gets = Gets(Me, p, q) && !game.Map.Nav.Squeezes && Game.Flat(way[^1], q) < 1; if (there.Contains(b)) { Assert.IsTrue(gets, $"from {a} to {b} there is a free way"); ways++; } else if (gets) { var from = p; foreach (var step in way) { for (float t = 0; t <= 1; t += .02f) { var x = Raster.At(Vector3.Lerp(from, step, t)); if (x.x < low.x || x.y < low.y || x.x > high.x || x.y > high.y) goto around; } from = step; } Assert.Fail($"from {a} to {b} somebody slips through: {string.Join(" ", way.Select(w => $"{w.x / 3:0.0} {w.z / 3:0.0}"))}; {string.Join(", ", town.Where(t => t.Here() && way.Any(w => t.Foot.Distance(w) < 3)).Select(t => $"{t.Kind} {t.transform.position / 3:0.0}"))}\n{Map(low, high, a, b, there)}"); around:; } else closed++;
            } }
            Debug.Log($"PLAYTEST {town.Count} buildings side by side, {ways} ways, {closed} times closed, {town.Count(b => b.Here() && b.Hemmed != 0)} wells with neighbours");
            // all of it is still the same after saving and loading
            if (seed is 3 or 5)
            {
                bool Way(Vector2Int a, Vector2Int b) => Gets(Me, Raster.Middle(a), Raster.Middle(b)) && Game.Flat(way[^1], Raster.Middle(b)) < 1; var pairs = spots.Take(12).SelectMany(a => spots.Select(b => (a, b))).ToList(); var before = pairs.Select(p => Way(p.a, p.b)).ToList(); string Wells() => string.Join(" ", Me.Buildings.Where(b => b.Kind == BuildingKind.Well).OrderBy(b => b.Id).Select(b => $"{b.Id}:{b.Hemmed}:{b.Source.PlaceAt(1) - b.transform.position:0.0}")); string wells = Wells(); var data = game.Save();
                Game.Pending = data; yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Game"); yield return null; game = Object.FindAnyObjectByType<Game>(); game.enabled = false; Assert.IsTrue(game.Running); Assert.AreEqual(wells, Wells()); for (int i = 0; i < pairs.Count; i++) Assert.AreEqual(before[i], Way(pairs[i].a, pairs[i].b), $"from {pairs[i].a} to {pairs[i].b} after loading"); town = Me.Buildings.ToList();
            }
            // whoever wants to draw water gets to every well, and the walls of the houses hold in a crowd as well
            foreach (var well in town.Where(b => b.Here() && b.Kind == BuildingKind.Well && b.Hemmed != 0).Take(3).ToList()) { var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); if (!v.Gather(well.Source)) continue; float before = Me.Stock[ResourceKind.Water]; bool way = Gets(Me, Me.Home.Doorstep, well.Source.PlaceAt(well.Source.PlaceOf(v))); if (way) Assert.IsTrue(Run(120, () => { Assert.IsFalse(game.Map.Nav.InWall(v.transform.position, -.2f, null, Me.Index), "through a wall"); return v.Carrying > 0; }), $"draws water: {v.Status}, {v.transform.position - well.transform.position}"); v.Hurt(1e6f, null); }
        }

        /// <summary>A ring of nothing but houses, with a well in it, is as good as a wall. The way in can be closed with a house, the enemy has to break one, and the well gives water inside.</summary>
        [UnityTest]
        public IEnumerator HousesSideBySideAreAWall([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Ready(4, civ); Vector3 at = default; var tiles = new List<Vector2Int>(); for (int x = -2; x < 3; x++) for (int z = -2; z < 3; z++) if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) == 2 && (x, z) != (0, -2)) tiles.Add(new(x, z)); Vector3 Tile(Vector2Int t) => at + new Vector3(t.x, 0, t.y) * 9; bool found = false;
            for (int i = 0; i < 6000 && !found; i++) { at = Raster.Middle(Raster.At(Me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (50 + i * .02f))); found = Gets(Me, at, Me.Home.Doorstep) && tiles.Append(new(0, -2)).All(t => game.CanPlace(Me, BuildingKind.House, Tile(t), Quaternion.identity, out _, true)); } Assert.IsTrue(found, "room for fifteen houses"); at = game.Map.OnGround(at);
            var ring = new List<Building>(); foreach (var t in tiles) { var h = game.PlaceBuilding(Me, BuildingKind.House, game.Map.OnGround(Tile(t)), Quaternion.identity, true); if (h) ring.Add(h); } Finish(ring); Assert.AreEqual(15, ring.Count); foreach (var n in game.Nodes.Where(n => !n.Owner && Game.Flat(n.Position, at) < 14).ToList()) n.Remove(); var outside = game.Map.OnGround(at + Vector3.back * 32); Assert.IsTrue(Gets(Me, outside, at) && Gets(Foe, outside, at), "one tile is still open");
            // the last gap: a well with one row of palisades beside it, open to the inside and to the outside, but not from one to the other
            var gap = Tile(new(0, -2)); var well = game.PlaceBuilding(Me, BuildingKind.Well, gap + new Vector3(-1.5f, 0, -1.5f), Quaternion.identity, true); Assert.IsNotNull(well); Assert.IsTrue(Gets(Foe, outside, at), "beside the well"); var fence = game.PlaceWall(Me, BuildingKind.Palisade, gap + new Vector3(3, 0, -3), gap + new Vector3(3, 0, 0), clear: true); Assert.AreEqual(2, fence.Count); Finish(fence.Append(well)); yield return null;
            foreach (var p in game.Players) for (int i = 0; i < 12; i++) { var from = at + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 34; if (game.Map.Nav.IsWalkable(from)) { Assert.IsFalse(Gets(p, from, at), $"{p.Name} from {i * 30} degrees"); Assert.IsFalse(game.Map.Nav.Squeezes); } }
            var men = new List<Villager>(); for (int i = 0; i < 4; i++) { var v = At<Villager>(Me, UnitKind.Villager, i < 2 ? at : outside + Vector3.right * i); Assert.IsTrue(v.Gather(well.Source)); men.Add(v); } Assert.IsTrue(Run(60, () => men.All(v => v.Carrying > 0)), "they draw water on both sides: " + string.Join(", ", men.Select(v => $"{v.Status} {v.transform.position - well.transform.position}"))); Assert.IsTrue(men.Take(2).All(v => v.transform.position.z > well.transform.position.z) && men.Skip(2).All(v => v.transform.position.z < well.transform.position.z), "everyone on their own side"); foreach (var v in men) v.Hurt(1e6f, null);
            // the enemy marches in: somebody has to break something
            var foes = new List<Soldier>(); for (int i = 0; i < 10; i++) { var s = At<Soldier>(Foe, UnitKind.Champion, outside + new Vector3(i % 5 * 2 - 4, 0, -i / 5 * 2)); s.AttackMove(at); foes.Add(s); } int stood = Me.Buildings.Count(); bool early = false; Assert.IsTrue(Run(200, () => { if (Me.Buildings.Count() == stood) early |= foes.Any(s => s && Mathf.Max(Mathf.Abs(s.transform.position.x - at.x), Mathf.Abs(s.transform.position.z - at.z)) < 12); return foes.Any(s => s && Game.Flat(s.transform.position, at) < 9); }), "they get in: " + string.Join(", ", foes.Where(s => s).Select(s => s.Status))); Assert.IsFalse(early, "nobody was inside before something fell"); Assert.Less(Me.Buildings.Count(), stood);
        }

        /// <summary>The last free side of a well stays free, and the computer never shuts its own people in with houses.</summary>
        [UnityTest]
        public IEnumerator WellsKeepAWayIn()
        {
            yield return Ready(2); var well = Put(Me, BuildingKind.Well, 34, true); foreach (var n in game.Nodes.Where(n => !n.Owner && Game.Flat(n.Position, well.transform.position) < 20).ToList()) n.Remove(); int stood = 0; string why = ""; foreach (var (x, z) in new[] { (4.5f, 0f), (-4.5f, 0f), (0f, 4.5f), (0f, -4.5f) }) for (int half = -1; half < 2; half += 2) { var q = well.transform.position + new Vector3(x != 0 ? x : half * 1.5f, 0, z != 0 ? z : half * 1.5f); if (game.CanPlace(Me, BuildingKind.Palisade, q, Quaternion.identity, out why, true)) { Finish(game.PlaceWall(Me, BuildingKind.Palisade, q, q, clear: true)); stood++; } else StringAssert.Contains("well", why); }
            Assert.AreEqual(7, stood, "one square stays free: " + why); var men = new List<Villager>(); for (int i = 0; i < 4; i++) { var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); v.Gather(well.Source); men.Add(v); } float before = Me.Stock[ResourceKind.Water]; Assert.IsTrue(Run(120, () => Me.Stock[ResourceKind.Water] > before + 60), "all the same they draw water: " + string.Join(", ", men.Select(v => $"{v.Status} {v.transform.position - well.transform.position}")));
        }

        /// <summary>Between two houses there is always room for what fits in there, on a slope as well. Only a cliff of more than five metres is too much.</summary>
        [UnityTest]
        public IEnumerator GapsOnASlopeCanBeClosed([Values(1, 2)] int seed)
        {
            yield return Ready(seed); var dice = new System.Random(seed); var fillers = new[] { (BuildingKind.House, 3), (BuildingKind.Well, 2), (BuildingKind.Palisade, 1), (BuildingKind.Wall, 1), (BuildingKind.Storehouse, 4), (BuildingKind.ArrowTower, 2) }; int pairs = 0; float most = 0; for (int i = 0; i < 20000 && pairs < 40; i++)
            {
                var (kind, wide) = fillers[dice.Next(fillers.Length)]; bool deep = dice.Next(2) == 0; var a = Raster.Middle(Raster.At(Me.Home.transform.position + Quaternion.Euler(0, dice.Next(360), 0) * Vector3.forward * dice.Next(30, 160))); var b = a + (deep ? Vector3.forward : Vector3.right) * ((3 + wide) * Raster.Side); var face = Raster.Turn(deep ? 2 : 0); if (!game.CanPlace(Me, BuildingKind.House, a, Quaternion.identity, out _, true) || !game.CanPlace(Me, BuildingKind.House, b, Quaternion.identity, out _, true)) continue;
                var pair = new[] { a, b }.Select(p => game.PlaceBuilding(Me, BuildingKind.House, game.Map.OnGround(p), Quaternion.identity, true)).Where(h => h).ToList(); var mid = (a + b) / 2; if (pair.Count == 2 && !Game.Squares(kind, Raster.Snap(mid, Balance.Buildings[kind].Plot, Raster.Quarter(face)), face).Any(s => game.BuildingOn(s) is not null))
                {
                    float step = Mathf.Abs(pair[0].transform.position.y - pair[1].transform.position.y); if (step > 5) { foreach (var h in pair) h.Hurt(1e9f, null); continue; } most = Mathf.Max(most, step); pairs++; Assert.IsTrue(game.CanPlace(Me, kind, mid, face, out var why, true), $"{kind} at {mid} between houses with a step of {step:0.0} m: {why}"); if (Balance.Buildings[kind].Part == WallPart.None) { var h = game.PlaceBuilding(Me, kind, game.Map.OnGround(mid), face, true); foreach (var n in pair) Assert.LessOrEqual(Mathf.Abs(n.transform.position.y - h.transform.position.y), 2.61f); pair.Add(h); }
                } foreach (var h in pair) h.Hurt(1e9f, null); if (i % 20 == 0) yield return null;
            } Debug.Log($"PLAYTEST {pairs} gaps closed, the highest step {most:0.0} m"); Assert.Greater(pairs, 15); Assert.Greater(most, 1.6f, "some of them on a slope");
        }

        /// <summary>A row of buildings goes up a hill: where each of them could stand alone, they can stand side by side as well, unless it is really steep.</summary>
        [UnityTest]
        public IEnumerator RowsGoUpAHill([Values(1, 2)] int seed)
        {
            yield return Ready(seed); var dice = new System.Random(seed); var kinds = new[] { BuildingKind.House, BuildingKind.Well, BuildingKind.Storehouse, BuildingKind.Bakery, BuildingKind.Barracks, BuildingKind.ArrowTower }; int rows = 0, next = 0; float high = 0; var no = new List<string>(); var turn = Raster.Turn(4); for (int i = 0; i < 30000 && rows < 40; i++)
            {
                Rich(Me); var o = Me.Home.transform.position + Quaternion.Euler(0, dice.Next(360), 0) * Vector3.forward * dice.Next(30, 160); o = new Vector3(Mathf.Round(o.x / Raster.Side), 0, Mathf.Round(o.z / Raster.Side)) * Raster.Side; var row = new List<(BuildingKind kind, Vector3 p)>(); float x = 0; for (int k = 0; k < 4; k++) { var kind = kinds[dice.Next(kinds.Length)]; var plot = Balance.Buildings[kind].Plot; row.Add((kind, o + new Vector3(x + plot.x / 2f, 0, -plot.y / 2f) * Raster.Side)); x += plot.x; }
                if (!row.All(r => game.CanPlace(Me, r.kind, r.p, turn, out _, true))) continue; rows++; high = Mathf.Max(high, Mathf.Abs(game.Map.HeightAt(row[0].p) - game.Map.HeightAt(row[3].p))); var built = new List<Building>(); foreach (var (kind, p) in row) { if (built.Count > 0) next++; if (game.CanPlace(Me, kind, p, turn, out var why, true)) built.Add(kind == BuildingKind.ArrowTower ? game.PlaceGate(Me, kind, p, turn, true) : game.PlaceBuilding(Me, kind, game.Map.OnGround(p), turn, true)); else no.Add($"{kind}: {why}"); }
                foreach (var b in built) b.Hurt(1e9f, null); if (rows % 10 == 0) yield return null;
            } Debug.Log($"PLAYTEST {rows} rows up to {high:0.0} m high, {no.Count} of {next} neighbours refused: {string.Join(", ", no)}"); Assert.Greater(rows, 20); Assert.Greater(high, 5); Assert.LessOrEqual(no.Count, next / 33, string.Join(", ", no));
        }
    }
}
