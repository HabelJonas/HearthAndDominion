using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Nobody gets stuck: people around buildings, crowds in narrow lanes, and ships at sea.</summary>
    public sealed class MoveTests : MatchBase
    {
        static float Length(Vector3 from, List<Vector3> way) { float l = 0; foreach (var p in way) { l += Game.Flat(from, p); from = p; } return l; }

        /// <summary>Whoever is shut in by several tiny corners, one around the other, gets out all the same. Real walls keep everybody in.</summary>
        [UnityTest]
        public IEnumerator NobodyIsStuckInTinyCorners()
        {
            yield return Settled(4); Me.Reach(Age.Kingdom); var at = Site(12, 22); foreach (float half in new[] { 3f, 6, 9, 12 }) Ring(Me, BuildingKind.Palisade, at, half); var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); v.transform.position = game.Map.OnGround(at); var goal = game.Map.OnGround(at + Vector3.forward * 20); var way = new List<Vector3>(); var nav = game.Map.Nav;
            Assert.IsTrue(nav.FindPath(at, goal, false, way, null, .8f, Me.Index) && nav.Arrives, "there is a way out"); Assert.IsTrue(nav.Squeezes, "by squeezing through"); v.MoveTo(goal); Assert.IsTrue(Run(60, () => Game.Flat(v.transform.position, goal) < 3), $"gets out, but is still {Game.Flat(v.transform.position, at):0} m from the middle: {v.Status}");
            var yard = Site(16, 28, 80); Ring(Me, BuildingKind.Wall, yard, 16); Assert.IsFalse(nav.FindPath(yard, yard + Vector3.forward * 24, false, way, null, .8f, Me.Index) && nav.Arrives, "a yard with walls stays closed");
        }

        /// <summary>Gold behind closed walls: nobody runs against them for ever. Whoever was sent there takes another source, and for a while nobody else is sent there.</summary>
        [UnityTest]
        public IEnumerator NobodyTriesInVainForEver()
        {
            yield return Settled(4); Me.Reach(Age.Kingdom); var at = Site(16, 28); Ring(Me, BuildingKind.Wall, at, 16); ResourceNode Gold(float z) => game.AddNode(new NodeSpawn("GoldDeposit", ResourceKind.Gold, game.Map.OnGround(at + Vector3.forward * z), 500), 1); ResourceNode shut = Gold(0), free = Gold(25); ResourceNode Next(Player p) => game.FindNode(p, ResourceKind.Gold, at, 60); Assert.AreEqual(shut, Next(Me));
            var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Assert.IsTrue(v.Gather(shut)); int before = game.Map.Nav.DeadEnds; Assert.IsTrue(Run(90, () => free.Crew.Contains(v) && v.Carrying > 1), "works at the free one: " + v.Status); Assert.Less(game.Map.Nav.DeadEnds - before, 12, "without many tries"); Assert.AreEqual(free, Next(Me), "nobody else is sent there"); Assert.AreEqual(shut, Next(Foe), "the other side has its own ways"); Run(50); Assert.AreEqual(shut, Next(Me), "later it is worth a try again");
        }

        /// <summary>No building may close the only way through. Where something is closed off all the same, builders give up and nobody searches in vain again and again.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator NobodyIsWalledIn()
        {
            yield return Settled(2); Calm(); var nav = game.Map.Nav; var info = Balance.Buildings.Values.OrderByDescending(b => Mathf.Min(b.Foot.x, 11)).First(); float h = info.Foot.x * .92f, s = info.Foot.x - h, z = info.Foot.y; var c = Field(Me, h + z * 2 + 4, 50); c.y = 0; foreach (var n in game.Nodes.Where(n => Game.Flat(n.Position, c) < h + z * 2 + 6).ToList()) n.Remove();
            var walls = new List<Footprint>(); for (int i = 0; i < 4; i++) { var turn = Quaternion.Euler(0, i * 90, 0); var at = c + turn * new Vector3(s, 0, h + z); walls.Add(new Footprint(at + turn * Vector3.forward * info.FootBack, turn, info, true)); } var site = game.PlaceBuilding(Me, BuildingKind.House, game.Map.OnGround(c), Quaternion.identity); Assert.IsNotNull(site, "a house in the middle");
            Assert.IsFalse(nav.Seals(walls[0]), "one building in an open field is fine"); for (int i = 0; i < 3; i++) nav.Block(walls[i]); var way = new List<Vector3>(); Vector3 Outside(int i) { nav.NearestOn(c + Quaternion.Euler(0, i * 47, 0) * Vector3.forward * (h + z * 2 + 6), Me.Home.Doorstep, 40, out var q); return q; }
            for (int i = 0; i < 8; i++) { nav.FindPath(Outside(i), c, false, way, site.Foot); Assert.IsTrue(nav.Arrives, "there is a way in"); } Assert.IsTrue(nav.Seals(walls[3]), "the last side would close it"); nav.Block(walls[3]);
            nav.FindPath(Outside(0), c, false, way, site.Foot); Assert.IsFalse(nav.Arrives, "now it is closed"); double before = nav.Milliseconds; int asked = nav.Searches; for (int i = 0; i < 400; i++) { nav.FindPath(Outside(i), c, false, way, site.Foot); Assert.IsFalse(nav.Arrives); Assert.Greater(way.Count, 0); } double each = (nav.Milliseconds - before) / (nav.Searches - asked); Debug.Log($"PLAYTEST dead ends: {each:0.000} ms each"); Assert.Less(each, .4, "a dead end is remembered");
            string said = ""; void Hear(string text) => said += text + "|"; game.Message += Hear; var v = Make<Villager>(Me, UnitKind.Villager, Outside(3)); v.Build(site); asked = nav.Searches; Run(60); game.Message -= Hear; Assert.AreNotEqual(VillagerTask.Building, v.Task, "the builder gives up: " + v.Status); Assert.Less(nav.Searches - asked, 60, "and does not ask all the time"); StringAssert.Contains("Nobody can get to the House", said);
        }

        /// <summary>The complaint of a player: a villager stands in front of a building, the click goes behind it.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator PeopleWalkAroundEveryBuilding([Values(1, 2)] int seed)
        {
            yield return Settled(seed); Calm(); Me.Reach(Age.Dominion); int walks = 0, late = 0; float worst = 0; string notes = "";
            foreach (var kind in new[] { BuildingKind.House, BuildingKind.Storehouse, BuildingKind.Barracks, BuildingKind.Temple, BuildingKind.Marksburg, BuildingKind.Well, BuildingKind.ForesterLodge })
            {
                Me.Reach(Age.Dominion); var b = kind == BuildingKind.Marksburg ? Me.Buildings.First() : Put(Me, kind, 26, true); if (!b) continue; var crew = new List<(Villager v, Vector3 goal, float ideal)>(); var way = new List<Vector3>();
                for (int i = 0; i < 12; i++)
                {
                    var side = Quaternion.Euler(0, i * 30, 0) * Vector3.forward; var from = b.Foot.Edge(b.Foot.Center + side * 60, .47f); var to = b.Foot.Edge(b.Foot.Center - side * 60, i % 3 == 0 ? .5f : 1.5f + i % 3 * 2); from = game.Map.OnGround(from); to = game.Map.OnGround(to);
                    if (from.y < .8f || to.y < .8f || game.Map.Nav.InWall(from, .4f) || game.Map.Nav.InWall(to, .4f) || !game.SameLand(from, to)) continue; Assert.IsTrue(game.Map.Nav.FindPath(from, to, false, way)); float ideal = Length(from, way); if (Game.Flat(way[^1], to) > 1) continue;
                    var v = (Villager)game.SpawnUnit(Me, UnitKind.Villager, from); v.MoveTo(to); crew.Add((v, to, ideal));
                }
                float t = 0; var open = new List<(Villager v, Vector3 goal, float ideal)>(crew); while (open.Count > 0 && t < 40) { Run(.1f); t += .1f; for (int i = open.Count - 1; i >= 0; i--) if (!open[i].v.IsMoving) { float slow = t / (open[i].ideal / open[i].v.Info.Speed + .8f); worst = Mathf.Max(worst, slow); walks++; if (Game.Flat(open[i].v.transform.position, open[i].goal) > 2.2f || slow > 1.7f) { late++; notes += $"\n{kind}: {Game.Flat(open[i].v.transform.position, open[i].goal):0.0} m off, {slow:0.00} x the time, way {open[i].ideal:0.0} m"; } open.RemoveAt(i); } }
                foreach (var o in open) notes += $"\n{kind}: still {Game.Flat(o.v.transform.position, o.goal):0.0} m away after {t:0} s"; late += open.Count; foreach (var c in crew) game.Lost(c.v); Run(.3f);
            }
            Debug.Log($"PLAYTEST walks around buildings: {walks}, slowest {worst:0.00} x the ideal time{notes}"); Assert.Greater(walks, 30); Assert.AreEqual(0, late, notes);
        }

        /// <summary>A dense village: everyone gets from anywhere to anywhere, alone and in crowds, and never through a wall.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator NobodyGetsStuckInADenseVillage([Values(1, 3)] int seed)
        {
            yield return Settled(seed, CivKind.Greeks, CivKind.Germans); Calm(); Me.Reach(Age.Stronghold); foreach (var k in new[] { BuildingKind.House, BuildingKind.House, BuildingKind.Storehouse, BuildingKind.House, BuildingKind.Barracks, BuildingKind.House, BuildingKind.Well, BuildingKind.House, BuildingKind.Smithy, BuildingKind.House, BuildingKind.Temple, BuildingKind.House, BuildingKind.ArcheryRange, BuildingKind.House }) Put(Me, k, 20, true);
            var random = new System.Random(seed); var home = Me.Home.Doorstep; Vector3 Spot() { for (int i = 0; i < 900; i++) { var q = home + new Vector3((float)random.NextDouble() - .5f, 0, (float)random.NextDouble() - .5f) * 120; if (game.Map.Nav.IsWalkable(q) && game.SameLand(q, home) && game.Map.HeightAt(q) > .8f) return game.Map.OnGround(q); } return home; }
            var people = new List<Villager>(); for (int i = 0; i < 40; i++) people.Add((Villager)game.SpawnUnit(Me, UnitKind.Villager, Spot())); var still = new Dictionary<Villager, (Vector3 at, float since)>(); int stuck = 0, walks = 0, inside = 0; double before = game.Map.Nav.Milliseconds; int searches = game.Map.Nav.Searches;
            for (float t = 0; t < 90; t += .1f)
            {
                foreach (var v in people) if (!v.IsMoving) { v.MoveTo(Spot()); walks++; still[v] = (v.transform.position, t); } Run(.1f);
                foreach (var v in people) { if (game.Map.Nav.InWall(v.transform.position, .2f)) inside++; if (!v.IsMoving) continue; var (at, since) = still[v]; if (Game.Flat(at, v.transform.position) > 1.5f) still[v] = (v.transform.position, t); else if (t - since > 2.5f) { stuck++; still[v] = (v.transform.position, t); } }
            }
            Debug.Log($"PLAYTEST village {seed}: {walks} walks, {stuck} hold-ups, {inside} steps in walls, {(game.Map.Nav.Milliseconds - before) / (game.Map.Nav.Searches - searches):0.000} ms per search"); Assert.Greater(walks, 150); Assert.LessOrEqual(stuck, 2); Assert.LessOrEqual(inside, 12, "steps inside walls");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ShipsSailSmoothlyAndArrive([Values(1, 4, 6)] int seed)
        {
            yield return Load(seed); var ship = Me.Ship; var random = new System.Random(seed); var way = new List<Vector3>(); int trips = 0; float jerk = 0, worst = 0, turnMax = 0; var aground = 0;
            for (int k = 0; k < 14; k++)
            {
                Vector3 goal = default; for (int i = 0; i < 500; i++) { goal = new Vector3((float)random.NextDouble() - .5f, 0, (float)random.NextDouble() - .5f) * (IslandMap.Size - 90); if (game.Map.Nav.IsSailable(goal) && game.Map.Nav.SameRegion(goal, ship.transform.position) && Game.Flat(goal, ship.transform.position) > 60) break; }
                game.Map.Nav.FindPath(ship.transform.position, goal, true, way); float ideal = Length(ship.transform.position, way) / ship.FullSpeed + 4, t = 0; ship.SailTo(goal); float yaw = ship.transform.eulerAngles.y, last = 0, speed = ship.Knots;
                while (ship.IsMoving && t < ideal * 3) { Run(.05f); game.Tick(0); t += .1f; float now = ship.transform.eulerAngles.y, rate = Mathf.DeltaAngle(yaw, now) / .1f; yaw = now; turnMax = Mathf.Max(turnMax, Mathf.Abs(rate)); jerk = Mathf.Max(jerk, Mathf.Abs(rate - last)); last = rate; Assert.Less(Mathf.Abs(ship.Knots - speed), ship.FullSpeed * .2f, "speed changes gently"); speed = ship.Knots; if (game.Map.HeightAt(ship.transform.position) > -1.2f) aground++; }
                float off = Game.Flat(ship.transform.position, goal); trips++; worst = Mathf.Max(worst, t / ideal); Assert.Less(off, 9, $"trip {k} arrives, after {t:0} s of {ideal:0} s"); Assert.Less(t, ideal * 1.6f, $"trip {k} takes too long");
            }
            Debug.Log($"PLAYTEST ship on map {seed}: {trips} trips, slowest {worst:0.00} x the ideal time, turns at most {turnMax:0} deg/s, change of turn {jerk:0} deg/s per step, aground {aground}"); Assert.AreEqual(0, aground, "never on land"); Assert.Less(jerk, 40);
        }

        /// <summary>Two fleets meet head on and pass each other.</summary>
        [UnityTest, Timeout(200000)]
        public IEnumerator FleetsPassEachOther()
        {
            yield return Load(4); Vector3 a = default, b = default; var random = new System.Random(3); for (int i = 0; i < 4000; i++) { a = new Vector3((float)random.NextDouble() - .5f, 0, (float)random.NextDouble() - .5f) * (IslandMap.Size - 200); b = a + Quaternion.Euler(0, random.Next(360), 0) * Vector3.forward * 170; bool open = true; for (int k = -3; k <= 13 && open; k++) for (int s = -2; s <= 2 && open; s++) { var d = (b - a).normalized; open = game.Map.Nav.IsSailable(a + d * (k * 17) + new Vector3(d.z, 0, -d.x) * s * 16) && Mathf.Abs(a.x + d.x * k * 17) < IslandMap.Half - 40 && Mathf.Abs(a.z + d.z * k * 17) < IslandMap.Half - 40; } if (open) break; }
            var dir = (b - a).normalized; var side = new Vector3(dir.z, 0, -dir.x); var east = new List<Ship>(); var west = new List<Ship>(); for (int i = -1; i <= 1; i++) { east.Add((Ship)game.SpawnUnit(Me, UnitKind.Transport, a + side * i * 18)); west.Add((Ship)game.SpawnUnit(Me, UnitKind.Warship, b + side * i * 18)); }
            for (int i = 0; i < 3; i++) { east[i].SailTo(b + side * (i - 1) * 18); west[i].SailTo(a + side * (i - 1) * 18); } float near = 99; var all = east.Concat(west).ToList(); bool there = Run(70, () => { foreach (var x in east) foreach (var y in west) near = Mathf.Min(near, Game.Flat(x.transform.position, y.transform.position)); return all.All(s => !s.IsMoving); });
            Debug.Log($"PLAYTEST fleets: closest pass {near:0.0} m"); Assert.IsTrue(there, "all arrive"); Assert.Greater(near, 5.5f, "no ship runs through another"); for (int i = 0; i < 3; i++) { Assert.Less(Game.Flat(east[i].transform.position, b + side * (i - 1) * 18), 16); Assert.Less(Game.Flat(west[i].transform.position, a + side * (i - 1) * 18), 16); }
        }

        [UnityTest, Timeout(200000)]
        public IEnumerator ShipsCarryGoodsHome()
        {
            yield return Load(4); var ship = Me.Ship; Assert.AreEqual(Me.Stock[ResourceKind.Wood], ship.Hold[ResourceKind.Wood], "all supplies are in the hold"); var f = game.Flotsam.OrderBy(x => Game.Flat(x.transform.position, ship.transform.position)).First(); float had = ship.Hold[f.Kind]; int amount = f.Amount; var kind = f.Kind; ship.SailTo(f.transform.position); Assert.IsTrue(Run(60, () => !game.Flotsam.Contains(f)), "reaches the crate"); Assert.AreEqual(had + amount, ship.Hold[kind], .1f);
            var total = Balance.Gathered.ToDictionary(k => k, k => ship.Hold[k] - Balance.Buildings[BuildingKind.Hearth].Cost[k]); var site = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, ship.transform.position)).First(); Assert.IsTrue(ship.Found(site)); Assert.IsTrue(Run(200, () => Me.Hearth), "founds");
            Assert.AreEqual(0, Me.Stock[ResourceKind.Wood], .1f, "nothing is ashore yet"); Assert.Greater(ship.Loaded, 100); Assert.IsTrue(Run(60, () => ship.Loaded < .5f), "unloads by itself: " + ship.Status); foreach (var k in Balance.Gathered) Assert.AreEqual(total[k], Me.Stock[k] + (Player.Eaten(k) ? 0 : 0), Player.Eaten(k) ? 25 : 1, k + " is ashore");
            Assert.IsTrue(Run(60, () => Me.Home && Me.Home.Complete)); ship.Stow(ResourceKind.Wood, 200); var far = ship.transform.position; game.Map.Nav.Nearest(far + (far - Me.Home.transform.position).normalized * 130, true, 90, out var sea); ship.SailTo(sea); Assert.IsTrue(Run(60, () => !ship.IsMoving)); float wood = Me.Stock[ResourceKind.Wood];
            Run(5); Assert.AreEqual(200, ship.Hold[ResourceKind.Wood], .1f, "far from the harbour nothing is unloaded"); var controls = Object.FindAnyObjectByType<Controls>(); controls.Select(ship); controls.Command(Me.Home, null, Me.Home.transform.position); Assert.IsTrue(ship.IsBringing, "right click on the Hearth: " + ship.Status); Assert.IsTrue(Run(90, () => ship.Loaded < .5f), "unloads at home: " + ship.Status); Assert.AreEqual(wood + 200, Me.Stock[ResourceKind.Wood], .1f);
            ship.Stow(ResourceKind.Stone, 100); ship.SailTo(sea); Assert.IsTrue(Run(60, () => !ship.IsMoving)); int adrift = game.Flotsam.Count; ship.Hurt(99999, null); Run(.3f); Assert.Greater(game.Flotsam.Count, adrift, "goods of a sunken ship drift on the water");
        }
    }
}
