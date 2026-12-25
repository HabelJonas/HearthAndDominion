using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Walls, gates, towers, the people on top, and everything that brings walls down.</summary>
    public sealed class WallTests : MatchBase
    {
        readonly List<Vector3> way = new();
        bool Gets(Player p, Vector3 from, Vector3 to) => game.Map.Nav.FindPath(from, to, false, way, null, .8f, p.Index) && game.Map.Nav.Arrives;
        IEnumerator Ready(int seed, CivKind me = CivKind.Germans, CivKind foe = CivKind.Greeks) { yield return Settled(seed, me, foe); Calm(); game.Fog.Revealed = true; foreach (var p in game.Players) p.Reach(Age.Dominion); }

        [UnityTest]
        public IEnumerator AWallKeepsEnemiesOutAndAGateLetsYouThrough([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Ready(4, civ); var at = Site(15, 28); Vector3 inside = at, outside = at + Vector3.forward * 26; Assert.IsTrue(Gets(Foe, outside, inside)); float stone = Me.Stock[ResourceKind.Stone]; var ring = Ring(Me, BuildingKind.Wall, at, 15); Assert.AreEqual(20, ring.Count, "five pieces on every side"); Assert.AreEqual(stone - 20 * 14, Me.Stock[ResourceKind.Stone], .1f, "every piece costs stone"); Assert.AreEqual(0, game.PlaceWall(Me, BuildingKind.Wall, at + new Vector3(-15, 0, -15), at + new Vector3(15, 0, -15)).Count, "no wall twice");
            Assert.IsFalse(Gets(Foe, outside, inside), "closed for the enemy"); Assert.IsFalse(Gets(Me, outside, inside), "closed for everyone without a gate"); var spot = at + Vector3.forward * 15 + Vector3.right * 2; Assert.IsFalse(game.PlaceBuilding(Me, BuildingKind.House, game.Map.OnGround(spot), Quaternion.identity), "no house on a wall");
            var gate = game.PlaceGate(Me, BuildingKind.Gate, spot, Quaternion.identity); Assert.IsNotNull(gate, "a gate fits into the wall"); Finish(new[] { gate }); Assert.AreEqual(18, Me.Buildings.Count(b => b.Kind == BuildingKind.Wall), "it takes the place of two pieces"); Assert.AreEqual(12, gate.Length, .1f); Assert.Greater(Vector3.Dot(gate.transform.forward, gate.transform.position - Me.Home.transform.position), 0, "the front looks away from home");
            Assert.IsTrue(Gets(Me, outside, inside), "own people walk through the gate"); Assert.IsFalse(Gets(Foe, outside, inside), "the enemy does not"); var v = At<Villager>(Me, UnitKind.Villager, outside); v.MoveTo(inside); Assert.IsTrue(Run(30, () => v.IsIdle)); Assert.Less(Game.Flat(v.transform.position, inside), 2, "a villager gets in"); var foe = At<Villager>(Foe, UnitKind.Villager, outside); foe.MoveTo(inside); Run(30); Assert.Greater(Game.Flat(foe.transform.position, inside), 14, "an enemy stays outside");
            var tower = game.PlaceGate(Me, BuildingKind.ArrowTower, at + new Vector3(14, 0, 13), Quaternion.identity); Assert.IsNotNull(tower, "a tower stands on the corner"); Assert.Less(Game.Flat(tower.transform.position, at + new Vector3(15, 0, 15)), .3f); Finish(new[] { tower }); Assert.AreEqual(4, tower.Arrows); Assert.IsTrue(Run(40, () => !foe.Here()), "and shoots at the enemy");
            var piece = ring.First(b => b); float before = Me.Stock[ResourceKind.Stone]; Assert.IsTrue(game.Demolish(piece)); Assert.Greater(Me.Stock[ResourceKind.Stone], before); yield return null; Assert.IsTrue(Gets(Foe, outside, inside), "open again");
        }

        [UnityTest]
        public IEnumerator PalisadesBecomeWallsAndGatesWorkInEveryDirection()
        {
            yield return Ready(4); var at = Site(15, 20); var line = game.PlaceWall(Me, BuildingKind.Palisade, at - Vector3.right * 15, at + Vector3.right * 15); Assert.AreEqual(5, line.Count); Finish(line); var stone = game.PlaceWall(Me, BuildingKind.Wall, at - Vector3.right * 15, at + Vector3.right * 15); Assert.AreEqual(5, stone.Count, "stone takes the place of wood"); yield return null; Assert.AreEqual(0, Me.Buildings.Count(b => b.Kind == BuildingKind.Palisade)); foreach (var b in stone) game.Demolish(b); yield return null;
            for (int i = 0; i < 24; i++)
            {
                var turn = Quaternion.Euler(0, i * 15 + 4, 0); var k = i % 2 == 0 ? BuildingKind.Gate : BuildingKind.PalisadeGate; var here = at + new Vector3(i % 5 * .37f, 0, i % 7 * .21f); game.CanPlaceWall(Me, k, here, turn, 0, out var why); var gate = game.PlaceGate(Me, k, here, turn); Assert.IsNotNull(gate, "gate " + i + ": " + why); Finish(new[] { gate }); Vector3 a = gate.transform.position + gate.transform.forward * 9, b = gate.transform.position - gate.transform.forward * 9; Assert.IsTrue(Gets(Me, a, b)); float length = 0; var p = a; foreach (var q in way) { length += Game.Flat(p, q); p = q; } Assert.Less(length, 20, "straight through the gate at " + turn.eulerAngles.y); Gets(Foe, a, b); length = 0; p = a; foreach (var q in way) { length += Game.Flat(p, q); p = q; } Assert.Greater(length, 21, "the enemy walks around it"); game.Demolish(gate); yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ArchersClimbWallsAndFightFromThere([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Ready(4, civ); var at = Site(18, 24); var wall = game.PlaceWall(Me, BuildingKind.Wall, at - Vector3.right * 18, at + Vector3.right * 18); Assert.AreEqual(6, wall.Count); Finish(wall); var men = new List<Soldier>(); for (int i = 0; i < 8; i++) men.Add(At<Soldier>(Me, UnitKind.Archer, at + new Vector3(i - 4, 0, -9))); float reach = men[0].Reach, armor = men[0].Armor(true);
            foreach (var m in men) Assert.IsTrue(m.Man(wall[2])); Assert.IsTrue(Run(40, () => men.All(m => m.OnTop)), "everyone gets up: " + string.Join(", ", men.Select(m => m.Status))); Run(6); foreach (var m in men) { Assert.AreEqual(m.Wall.Top, m.transform.position.y, .15f, "stands on top"); Assert.IsTrue(wall.Contains(m.Wall)); } Assert.AreEqual(8, men.Select(m => (m.Wall, m.PostAt)).Distinct().Count(), "everyone has an own place"); Assert.AreEqual(reach + Balance.WallReach, men[0].Reach, .01f); Assert.Greater(men[0].Armor(true), armor);
            var sword = At<Soldier>(Foe, UnitKind.Spearman, at + new Vector3(0, 0, 20)); Assert.IsFalse(game.CanFight(sword, men[0]), "swords do not reach them"); sword.AttackMove(at + Vector3.forward * 3); Assert.IsTrue(Run(30, () => !sword.Here()), "they shoot down"); Assert.IsTrue(men.All(m => m.OnTop && m.Life > .99f));
            var one = men[0]; var last = wall[5]; Assert.IsTrue(one.Man(last)); bool fell = false; Assert.IsTrue(Run(30, () => { fell |= !one.OnTop; return one.Wall == last && !one.IsMoving; }), "walks along the wall: " + one.Status); Assert.IsFalse(fell, "without coming down");
            one.MoveTo(at + new Vector3(16, 0, 12)); Assert.IsTrue(Run(30, () => one.IsIdle)); Assert.IsFalse(one.OnTop); Assert.Less(Game.Flat(one.transform.position, at + new Vector3(16, 0, 12)), 2, "comes down again"); Assert.AreEqual(game.FloorAt(one.transform.position), one.transform.position.y, .1f);
            var other = men.First(m => m.OnTop); var under = other.Wall; float life = other.Life; under.Hurt(1e6f, null); Run(.3f); Assert.IsFalse(other.OnTop, "falls with the wall"); Assert.Less(other.Life, life); Assert.AreEqual(game.FloorAt(other.transform.position), other.transform.position.y, .1f);
            var hunter = At<Villager>(Me, UnitKind.Hunter, at + new Vector3(-8, 0, -8)); Assert.IsTrue(hunter.Guard(wall[0])); Assert.IsTrue(Run(30, () => hunter.OnTop), "hunters too: " + hunter.Status); Assert.IsFalse(At<Soldier>(Me, UnitKind.Spearman, at).Man(wall[0]), "spears stay below");
        }

        [UnityTest]
        public IEnumerator ArmiesBreakThroughWalls([Values(CivKind.Germans, CivKind.Greeks)] CivKind foe)
        {
            yield return Ready(4, CivKind.Germans, foe); var at = Site(15, 29, 85); var ring = Ring(Me, BuildingKind.Palisade, at, 15); var goal = At<Villager>(Me, UnitKind.Villager, at); var men = new List<Soldier>(); for (int i = 0; i < 8; i++) men.Add(At<Soldier>(Foe, UnitKind.Spearman, at + new Vector3(i * 1.5f - 6, 0, 27)));
            foreach (var m in men) m.AttackMove(at); Assert.IsTrue(Run(15, () => men.Any(m => m.Breach)), "they look for a weak place"); Assert.IsTrue(Run(150, () => ring.Any(b => !b.Here())), "a palisade falls to spears"); Assert.IsTrue(Run(60, () => !goal.Here()), "and they get in: " + string.Join(", ", men.Select(m => m.Status).Distinct())); foreach (var m in men) m.Hurt(1e6f, null); Run(1); foreach (var b in ring) if (b.Here()) game.Demolish(b); yield return null;
            // rams against stone
            ring = Ring(Me, BuildingKind.Wall, at, 15); goal = At<Villager>(Me, UnitKind.Villager, at); var rams = new[] { At<Soldier>(Foe, UnitKind.Ram, at + new Vector3(-4, 0, 26)), At<Soldier>(Foe, UnitKind.Ram, at + new Vector3(4, 0, 26)) }; Assert.IsFalse(game.CanFight(rams[0], goal), "rams do not fight people"); foreach (var r in rams) r.AttackMove(at); float t = 0; Assert.IsTrue(Run(120, () => { t += .1f; return ring.Any(b => !b.Here()); }), "rams break stone: " + rams[0].Status); Debug.Log($"PLAYTEST two rams of the {foe} need {t:0} s for a wall"); Assert.Greater(t, 10); Assert.Less(t, 55); foreach (var r in rams) if (r.Here()) r.Hurt(1e6f, null);
            // stones from far away
            var target = ring.First(b => b.Here() && b.transform.position.z > at.z + 10); var thrower = At<Soldier>(Foe, UnitKind.Catapult, at + new Vector3(0, 0, 60)); thrower.Assault(target); float life = target.Life; Assert.IsTrue(Run(60, () => target.Life < life), "a catapult hits the wall: " + thrower.Status); Assert.Greater(Game.Flat(thrower.transform.position, target.transform.position), 40, "from far away"); var near = At<Soldier>(Me, UnitKind.Rider, thrower.transform.position + Vector3.right * 6); near.Assault(thrower); Assert.IsTrue(Run(60, () => !thrower.Here()), "and is helpless up close");
            var archers = new List<Soldier>(); for (int i = 0; i < 3; i++) { var a = At<Soldier>(Me, UnitKind.Archer, target.transform.position + new Vector3(i, 0, -6)); a.Man(target); archers.Add(a); } Assert.IsTrue(Run(30, () => archers.All(a => a.OnTop))); thrower = At<Soldier>(Foe, UnitKind.Catapult, at + new Vector3(0, 0, 66)); thrower.Assault(target); Assert.IsTrue(Run(60, () => archers.Any(a => !a.Here() || a.Life < 1)), "stones hit the people on top as well");
        }

        [UnityTest]
        public IEnumerator ASiegeTowerBringsTroopsOverTheWall([Values(CivKind.Germans, CivKind.Greeks)] CivKind foe)
        {
            yield return Ready(4, CivKind.Greeks, foe); var at = Site(15, 32); var ring = Ring(Me, BuildingKind.Wall, at, 15); var tower = At<Soldier>(Foe, UnitKind.SiegeTower, at + new Vector3(3, 0, 30)); var side = ring.First(b => b.transform.position.z > at.z + 14 && Mathf.Abs(b.transform.position.x - at.x) < 1); tower.Assault(side); Assert.IsTrue(Run(60, () => tower.Docked), "the tower docks: " + tower.Status); Assert.AreEqual(side, tower.Docked);
            var men = new List<Soldier>(); for (int i = 0; i < 16; i++) men.Add(At<Soldier>(Foe, i < 12 ? UnitKind.Spearman : UnitKind.Archer, at + new Vector3(i % 8 * 1.5f - 5, 0, 29 + i / 8))); foreach (var m in men) m.MoveTo(at); float high = 0; bool inside() => men.All(m => Game.Flat(m.transform.position, at) < 9); Assert.IsTrue(Run(70, () => { high = Mathf.Max(high, men.Max(m => m.transform.position.y)); return inside(); }), "everyone gets over: " + string.Join(", ", men.Select(m => m.Status + " " + (m.transform.position - at)))); Assert.Greater(high, side.Top, "over the bridge"); Assert.IsTrue(ring.All(b => b.Here() && b.Life > .99f), "and nothing is broken");
            foreach (var m in men) m.MoveTo(at + new Vector3(0, 0, 30)); Assert.IsTrue(Run(8) && men.All(m => Game.Flat(m.transform.position, at) < 16), "nobody walks back through the wall"); tower.MoveTo(at + new Vector3(0, 0, 40)); Run(5); Assert.IsNull(tower.Docked, "rolls away again"); var rider = At<Soldier>(Foe, UnitKind.Rider, at + new Vector3(0, 0, 28)); rider.MoveTo(at); Run(10); Assert.Greater(Game.Flat(rider.transform.position, at), 14, "riders stay outside");
        }

        [UnityTest]
        public IEnumerator TowersShootWithTheirWeapons([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Ready(4, civ); foreach (var kind in new[] { BuildingKind.BallistaTower, BuildingKind.CatapultTower, BuildingKind.FireTower })
            {
                var at = Site(8, 20); var tower = game.PlaceGate(Me, kind, at, Quaternion.identity); Assert.IsNotNull(tower, kind.ToString()); Finish(new[] { tower }); float range = tower.Info.Arm.Range; var men = new List<Soldier>(); for (int i = 0; i < 4; i++) { var m = At<Soldier>(Foe, UnitKind.Spearman, at + new Vector3(i * 1.6f, 0, 18)); m.Hold(); men.Add(m); }
                float t = 0; Assert.IsTrue(Run(60, () => { t += .1f; return men.All(m => !m.Here()); }), kind + " kills four spearmen"); Debug.Log($"PLAYTEST {civ} {kind}: four spearmen in {t:0.0} s"); game.Demolish(tower); Run(8); yield return null;
            }
            var castle = Put(Me, BuildingKind.Castle, 50, true); Assert.AreEqual(8, castle.Arrows); foreach (var k in new[] { UnitKind.Spearman, UnitKind.Archer, UnitKind.Rider, UnitKind.Champion }) Assert.IsNull(castle.WhyNot(k), k.ToString()); Assert.IsTrue(castle.Make(Upgrade.ThickWalls)); Run(80); Assert.IsTrue(Me.Upgrades.Contains(Upgrade.ThickWalls)); var shop = Put(Me, BuildingKind.SiegeWorkshop, 40, true); foreach (var k in new[] { UnitKind.Ram, UnitKind.Ballista, UnitKind.Catapult, UnitKind.SiegeTower }) { for (int i = 0; i < 3 && Me.Housing < Me.People + 20; i++) Put(Me, BuildingKind.House, 30, true); Assert.IsTrue(shop.Train(k), k.ToString()); } Assert.IsTrue(Run(240, () => Have(Me, UnitKind.Ram) + Have(Me, UnitKind.Ballista) + Have(Me, UnitKind.Catapult) + Have(Me, UnitKind.SiegeTower) == 4), "all siege weapons are built");
        }

        [UnityTest]
        public IEnumerator VillagersBuildAWholeWall()
        {
            yield return Ready(4); var at = Site(18, 24); var men = new List<Villager>(); for (int i = 0; i < 3; i++) men.Add(At<Villager>(Me, UnitKind.Villager, at + new Vector3(i * 3, 0, -8))); Assert.IsTrue(game.Orders.Wall(BuildingKind.Wall, at - Vector3.right * 18, at + Vector3.right * 18, men, false)); Assert.IsTrue(Run(90, () => Me.Buildings.Where(b => b.IsWall).All(b => b.Complete)), $"{Me.Buildings.Count(b => b.IsWall && b.Complete)} of {Me.Buildings.Count(b => b.IsWall)} stand, {string.Join(", ", men.Select(m => m.Status))}"); Assert.AreEqual(6, Me.Buildings.Count(b => b.Kind == BuildingKind.Wall));
        }

        [UnityTest]
        public IEnumerator PicturesOfWalls([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HD_SHOTS"))) yield break; var other = civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans; yield return Ready(4, civ, other); string n = "wall-" + civ.ToString().ToLowerInvariant(); var rig = Object.FindAnyObjectByType<RtsCamera>(); var controls = Object.FindAnyObjectByType<Controls>(); var at = Site(18, 32, 75); Quaternion no = Quaternion.identity; for (int i = game.Nodes.Count - 1; i >= 0; i--) if (!game.Nodes[i].Owner && Game.Flat(game.Nodes[i].transform.position, at) < 85) game.Nodes[i].Remove(); yield return null;
            var ring = Ring(Me, BuildingKind.Wall, at, 18); var gate = game.PlaceGate(Me, BuildingKind.Gate, at + new Vector3(2, 0, -18), no); var spots = new[] { (BuildingKind.ArrowTower, -18, -18), (BuildingKind.BallistaTower, 18, -18), (BuildingKind.CatapultTower, 18, 18), (BuildingKind.FireTower, -18, 18) }; foreach (var (k, x, z) in spots) { var q = at + new Vector3(x, 0, z); var t = no; game.SnapToWall(Me, k, ref q, ref t, out _); game.CanPlaceWall(Me, k, q, t, 0, out var why); Assert.IsNotNull(game.PlaceGate(Me, k, at + new Vector3(x, 0, z), no, true), k + ": " + why); } Finish(Me.Buildings.Where(b => b.IsWall));
            var front = ring.Where(b => b && b.transform.position.z < at.z - 17).ToList(); for (int i = 0; i < 10; i++) At<Soldier>(Me, UnitKind.Archer, at + new Vector3(i - 5, 0, -8 + i % 3)).Man(front[i % front.Count]); Run(20); At<Soldier>(Me, UnitKind.Spearman, at + new Vector3(0, 0, -26)).MoveTo(at); var climber = At<Soldier>(Me, UnitKind.Archer, at + new Vector3(-9, 0, -12)); climber.Man(front[0]); Run(40, () => climber.Climbs); Run(.8f); controls.Select(Me.Soldiers.Where(s => s.Kind == UnitKind.Archer).Cast<Entity>().ToArray()); for (int i = 0; i < 4; i++) yield return null;
            yield return Shot(n + "-1-ring", rig, at, 20, 78); yield return Shot(n + "-2-front", rig, at + new Vector3(0, 3, -17), 12, 34); yield return Shot(n + "-3-back", rig, at + new Vector3(0, 3, 6), 200, 46);
            // the enemy comes
            var foes = new List<Soldier>(); for (int i = 0; i < 2; i++) { var ram = At<Soldier>(Foe, UnitKind.Ram, at + new Vector3(-8 - i * 3.5f, 0, -30)); ram.Assault(i == 0 ? front[0] : front[1]); foes.Add(ram); } var belfry = At<Soldier>(Foe, UnitKind.SiegeTower, at + new Vector3(12, 0, -31)); belfry.Assault(front.Last()); var cat = At<Soldier>(Foe, UnitKind.Catapult, at + new Vector3(4, 0, -48)); cat.Assault(gate); var bal = At<Soldier>(Foe, UnitKind.Ballista, at + new Vector3(-4, 0, -42)); bal.Assault(gate); foreach (var a in Me.Soldiers.Where(s => s.Kind == UnitKind.Archer).Take(6).ToList()) a.Hurt(1e6f, null); foreach (var b in Me.Buildings.Where(b => b.Info.Part == WallPart.Tower && b.transform.position.z < at.z).ToList()) game.Demolish(b); yield return null; Run(40, () => belfry.Docked); for (int i = 0; i < 14; i++) { var s = At<Soldier>(Foe, UnitKind.Spearman, at + new Vector3(9 + i * .9f, 0, -33 - i % 2)); s.MoveTo(at + new Vector3(6, 0, 4)); foes.Add(s); }
            Assert.IsTrue(Run(60, () => foes.Count(s => s && s.Climbs) >= 3), "they go over the bridge"); controls.Select(belfry); float until = game.Clock + 1.2f; while (game.Clock < until) { game.Tick(Time.deltaTime); yield return null; } Debug.Log($"PLAYTEST {n}: {string.Join(", ", foes.Where(s => s).Select(s => s.Status))}; tower {(belfry ? belfry.Status : "gone")}, catapult {(cat ? cat.Status : "gone")}");
            yield return Shot(n + "-4-siege", rig, at + new Vector3(0, 0, -26), 340, 66); yield return Shot(n + "-5-belfry", rig, at + new Vector3(13, 3, -22), 60, 30); yield return Shot(n + "-6-ram", rig, front[0].transform.position + new Vector3(0, 1, -4), 60, 24); yield return Shot(n + "-7-engines", rig, at + new Vector3(0, 1, -45), 330, 32);
            // castle, workshop, and how a new wall looks before it is built
            foreach (var s in Foe.Soldiers.ToList()) s.Hurt(1e6f, null); Run(4); var castle = Put(Me, BuildingKind.Castle, 52, true); var shop = Put(Me, BuildingKind.SiegeWorkshop, 44, true); controls.Select(castle); for (int i = 0; i < 4; i++) yield return null; yield return Shot(n + "-8-castle", rig, castle.transform.position, castle.transform.eulerAngles.y + 160, 66); controls.Select(shop); for (int i = 0; i < 4; i++) yield return null; yield return Shot(n + "-9-workshop", rig, shop.transform.position, shop.transform.eulerAngles.y + 160, 44);
            controls.Select(At<Villager>(Me, UnitKind.Villager, at)); for (int i = 0; i < 4; i++) yield return null; yield return Shot(n + "-10-menu", rig, at, 20, 78); controls.Select(front[1]); for (int i = 0; i < 4; i++) yield return null; yield return Shot(n + "-12-wall", rig, front[1].transform.position, 20, 40); controls.StartPlacing(BuildingKind.Wall); var palisade = Site(12, 16, 60); game.PlaceWall(Me, BuildingKind.Palisade, palisade - Vector3.right * 12, palisade + Vector3.right * 12); game.PlaceGate(Me, BuildingKind.PalisadeGate, palisade, no); int left = 2; foreach (var b in Me.Buildings.Where(b => b.Kind is BuildingKind.Palisade or BuildingKind.PalisadeGate)) { b.Work(left-- > 0 ? 1.6f : 1000); } Run(1); yield return Shot(n + "-11-palisade", rig, palisade, 20, 36);
        }

        /// <summary>Walks around a ring as an enemy and looks for a way in that leads through no wall.</summary>
        List<string> Leaks(Player owner, ComputerPlayer mason)
        {
            var other = game.Players.First(p => p != owner); var home = owner.Home.Doorstep; var found = new List<string>(); for (int i = 0; i < 24; i++)
            {
                var dir = Quaternion.Euler(0, i * 15, 0) * Vector3.forward; float r = 20; while (r < 130 && mason.Within(home + dir * r)) r += 2; var start = home + dir * (r + 22); if (!game.Map.Nav.IsWalkable(start) || !game.Map.Nav.SameRegion(start, home) || mason.Within(start) || !Gets(other, start, home)) continue;
                var p = start; Vector3 hole = default; foreach (var q in way) { for (float t = 0; t < 1 && hole == default; t += 1 / Mathf.Max(1, Game.Flat(p, q))) { var x = Vector3.Lerp(p, q, t); if (mason.Within(x)) hole = x; } p = q; } var spot = game.Map.OnGround(hole); if (found.Any(f => f.StartsWith($"{spot.x / 8:0} {spot.z / 8:0} "))) continue;
                game.CanPlaceWall(owner, BuildingKind.Wall, spot, Quaternion.LookRotation(spot - home), 6, out var why, false, false); found.Add($"{spot.x / 8:0} {spot.z / 8:0} height {spot.y:0.0} slope {game.Map.SlopeAt(spot.x, spot.z):0.0}, a wall there: {why ?? "fits"}, nearest wall {owner.Buildings.Where(b => b.Info.Closes).Select(b => b.Foot.Distance(spot)).DefaultIfEmpty(99).Min():0.0} m, {owner.Buildings.OrderBy(b => b.Foot.Distance(spot)).First().Title}");
            }
            return found;
        }
        static string Undone(Player p) => string.Join(", ", p.Buildings.Where(b => !b.Complete).Select(b => $"{b.Title} {b.Progress:0%} at height {b.transform.position.y:0.0}{(b.CutOff ? " cut off" : "")} with {b.Builders} builders"));

        /// <summary>Three building sites behind closed fences do not keep the rival from everything else: it gives them up and builds where it gets to.</summary>
        [UnityTest]
        public IEnumerator TheRivalGivesUpWhatNobodyReaches()
        {
            yield return Settled(4); foreach (var p in game.Players) p.Reach(Age.Settlement); var lost = new List<Building>(); for (int i = 0; i < 3; i++) { var at = Site(9, 14, 30, Foe); at = game.Map.OnGround(at); Assert.IsTrue(game.CanPlace(Foe, BuildingKind.House, at, Quaternion.identity, out var why), why); lost.Add(game.PlaceBuilding(Foe, BuildingKind.House, at, Quaternion.identity)); Ring(Foe, BuildingKind.Palisade, at, 9); }
            while (Foe.VillagerCount < 24) Make<Villager>(Foe, UnitKind.Villager, Foe.Home.Doorstep); int before = Foe.Buildings.Count(b => !b.Info.Closes && b.Complete); var mind = new ComputerPlayer(game, Foe, Difficulty.Normal); game.Computers.Add(mind); float gone = 0, t = 0; Run(240, () => { t += .1f; if (gone == 0 && lost.All(b => !b.Here())) gone = t; return false; });
            int now = Foe.Buildings.Count(b => !b.Info.Closes && b.Complete); Debug.Log($"PLAYTEST three sites nobody gets to: given up after {gone:0} s, {before} buildings before, {now} after four minutes"); Assert.Greater(gone, 0, "gives them up"); Assert.Greater(now, before + 4, "and builds elsewhere"); Assert.IsFalse(Foe.Buildings.Any(b => !b.Complete && b.CutOff && !b.Info.Closes), "every new site can be reached");
        }

        /// <summary>Where the town is full, the rival looks farther and farther away instead of waiting for ever.</summary>
        [UnityTest]
        public IEnumerator TheRivalFindsRoomFartherAway()
        {
            yield return Settled(4); foreach (var p in game.Players) p.Reach(Age.Stronghold); var home = Foe.Home.transform.position; int full = 0; for (float z = -98; z <= 98; z += 7) for (float x = -98; x <= 98; x += 7) { var q = game.Map.OnGround(home + new Vector3(x, 0, z)); if (Game.Flat(q, home) < 98 && game.CanPlace(Foe, BuildingKind.House, q, Quaternion.identity, out _)) { game.PlaceBuilding(Foe, BuildingKind.House, q, Quaternion.identity).Work(1000); full++; } }
            while (Foe.VillagerCount < 24) Make<Villager>(Foe, UnitKind.Villager, Foe.Home.Doorstep); game.Computers.Add(new ComputerPlayer(game, Foe, Difficulty.Normal)); Building temple = null; float t = 0; Run(240, () => { t += .1f; return (temple = Foe.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Temple)) != null; });
            Assert.IsNotNull(temple, $"finds a place for a temple beside {full} houses"); Debug.Log($"PLAYTEST beside {full} houses the rival builds its temple {Game.Flat(temple.transform.position, home):0} m away, after {t:0} s"); Assert.IsTrue(Run(120, () => temple.Here() && temple.Complete), "and finishes it");
        }

        /// <summary>The rival fortifies its home, keeps watch on the walls, and nobody of its own is shut out.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator TheRivalBuildsAFortress([Values(1, 2, 3)] int seed)
        {
            yield return Load(seed, true, Civs[seed % 2], Civs[(seed + 1) % 2], Difficulty.Normal); game.Computers.RemoveAll(c => c.Me == Me); game.Fog.Revealed = true; Foe.KnowsMap = true; Run(150, () => Foe.Hearth && Foe.Hearth.Complete); Rich(Foe); Foe.Reach(Age.Kingdom); for (int i = 0; i < 6; i++) Put(Foe, BuildingKind.House, 26, true); for (int i = 0; i < 24; i++) Make<Villager>(Foe, UnitKind.Villager, Foe.Home.Doorstep); int hungry = 0; float until = game.Clock + 60 * 12;
            while (game.Clock < until) { for (int i = 0; i < 100; i++) game.Tick(.1f); if (Foe.Stock[ResourceKind.Wood] < 500) Rich(Foe); if (Foe.Villagers.Count(v => v.IsIdle) > 6) hungry++; yield return null; } int Of(BuildingKind k) => Foe.Buildings.Count(b => b.Kind == k && b.Complete);
            Debug.Log($"PLAYTEST rival {seed}: {string.Join(", ", new[] { BuildingKind.Wall, BuildingKind.Gate, BuildingKind.ArrowTower, BuildingKind.BallistaTower, BuildingKind.CatapultTower, BuildingKind.FireTower, BuildingKind.Castle, BuildingKind.SiegeWorkshop }.Select(k => k + " " + Of(k)))}; on the walls {Foe.Soldiers.Count(s => s.OnTop)}, engines {Foe.Soldiers.Count(s => s.IsSiege)}, unfinished {Foe.Buildings.Count(b => !b.Complete)}, idle {Foe.Villagers.Count(v => v.IsIdle)} (often {hungry}), {game.Computers[0].Fortress}, landings {game.Computers[0].Landings}, slow paths {game.Map.Nav.DeadEnds}; unfinished: {Undone(Foe)}; leaks: {string.Join(" | ", Leaks(Foe, game.Computers[0]))}");
            Assert.Greater(Of(BuildingKind.Wall), 12); Assert.Greater(Of(BuildingKind.Gate), 0); Assert.Greater(Of(BuildingKind.ArrowTower) + Of(BuildingKind.BallistaTower), 1); Assert.AreEqual(1, Of(BuildingKind.Castle)); Assert.Greater(Foe.Soldiers.Count(s => s.OnTop), 2, "archers on the walls"); Assert.Less(hungry, 12, "its people find their way");
            foreach (var t in new[] { ResourceKind.Wood, ResourceKind.Stone, ResourceKind.Gold }) { var n = game.FindNode(Foe, t, Foe.Home.Doorstep, 200); if (n) Assert.IsTrue(Gets(Foe, Foe.Home.Doorstep, n.transform.position) || game.Map.Nav.NearestOn(n.transform.position, Foe.Home.Doorstep, 12, out var side) && Gets(Foe, Foe.Home.Doorstep, side), "a way to " + t); }
            var rig = Object.FindAnyObjectByType<RtsCamera>(); yield return Shot("rival-" + seed, rig, Foe.Home.Doorstep, Foe.Home.transform.eulerAngles.y + 20, 190);
        }

        /// <summary>One computer builds a whole fortress, the other one has to get in.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator TheRivalBreaksIn([Values(1, 2)] int seed)
        {
            yield return Load(1, true, Civs[seed % 2], Civs[(seed + 1) % 2], Difficulty.Normal); game.Fog.Revealed = true; var mine = game.Computers.First(c => c.Me == Me); var rival = game.Computers.First(c => c.Me == Foe); game.Computers.Clear(); foreach (var p in game.Players) p.KnowsMap = true; var sites = game.Map.Bridges.Select(b => (a: game.Map.HearthSites(b.A), b: game.Map.HearthSites(b.B))).First(p => p.a.Count > 0 && p.b.Count > 0);
            Assert.IsTrue(Me.Ship.Found(seed == 1 ? sites.a[0] : sites.b[0])); Assert.IsTrue(Foe.Ship.Found(seed == 1 ? sites.b[0] : sites.a[0])); Run(200, () => Me.Hearth && Me.Hearth.Complete && Foe.Hearth && Foe.Hearth.Complete); Calm(); foreach (var p in game.Players) { Rich(p); p.Reach(Age.Kingdom); for (int i = 0; i < 7; i++) Put(p, BuildingKind.House, 26, true); for (int i = 0; i < 24; i++) Make<Villager>(p, UnitKind.Villager, p.Home.Doorstep); }
            game.Computers.Add(mine); float until = game.Clock + 60 * 9; while (game.Clock < until) { for (int i = 0; i < 100; i++) game.Tick(.1f); Rich(Me); yield return null; } game.Computers.Clear(); foreach (var s in Me.Soldiers.Where(s => !s.Bound).ToList()) s.Hurt(1e6f, null); string plan = mine.Fortress; int walls = Me.Buildings.Count(b => b.Info.Closes), towers = Me.Buildings.Count(b => b.Info.Part == WallPart.Tower); Assert.Greater(walls, 12, plan); plan += ", leaks: " + string.Join(" | ", Leaks(Me, mine)) + ", unfinished: " + Undone(Me);
            foreach (var b in Me.Buildings.Where(b => !b.IsWall && b != Me.Home && !mine.Within(b.transform.position)).ToList()) game.Demolish(b); foreach (var k in new[] { BuildingKind.Barracks, BuildingKind.ArcheryRange, BuildingKind.SiegeWorkshop }) Put(Foe, k, 30, true); game.Computers.Add(rival); var used = new HashSet<string>(); var times = new Dictionary<string, float>(); float start = game.Clock; var rig = Object.FindAnyObjectByType<RtsCamera>(); int Left() => Me.Buildings.Count(b => b.Info.Closes);
            void Note(string what, bool now) { if (now && !times.ContainsKey(what)) times[what] = (game.Clock - start) / 60; } var shots = new HashSet<string>(); while (game.Clock < start + 60 * 25 && Me.Home)
            {
                Rich(Foe); Run(3, () => { Note("march", rival.Landings > 0); Note("ram at work", Foe.Soldiers.Any(s => s.Kind == UnitKind.Ram && s.IsStriking && s.Foe is Building { IsWall: true })); Note("docked", Foe.Soldiers.Any(s => s.Docked)); Note("over the bridge", Foe.Soldiers.Any(s => s.Climbs && s.Wall && s.Wall.Owner == Me)); Note("wall broken", Left() < walls); Note("inside", Foe.Soldiers.Count(s => s.Present && mine.Within(s.transform.position)) > 2); return Me.Home == null; });
                if (!times.ContainsKey("inside") && Me.Home) Me.Home.Heal(9999); foreach (var s in Foe.Soldiers) if (s.IsSiege) used.Add(s.Kind + " " + s.Status); foreach (var (what, who) in new[] { ("ram at work", UnitKind.Ram), ("over the bridge", UnitKind.SiegeTower) }) if (times.ContainsKey(what) && Foe.Soldiers.FirstOrDefault(s => s.Kind == who && s.Present && (s.IsStriking || s.Docked)) is { } one && shots.Add(what)) yield return Shot($"rival-siege-{seed}-{who}", rig, one.transform.position, one.transform.eulerAngles.y + 40, 62); yield return null;
            }
            Debug.Log($"PLAYTEST break in {seed}: {plan}, {walls} walls, {towers} towers; the Hearth {(Me.Home ? "stands" : "fell")} after {(game.Clock - start) / 60:0.0} min; {string.Join(", ", times.Select(t => $"{t.Key} {t.Value:0.0}"))}; {walls - Left()} walls broken, {rival.Landings} attacks, lost {Foe.Losses}, now {rival.Mood}; {game.Map.Nav.DeadEnds} dead ends in {game.Map.Nav.Searches} searches; {string.Join(", ", used.OrderBy(u => u))}"); Assert.IsTrue(times.ContainsKey("inside"), "they get through the walls"); Assert.IsFalse(Me.Home, "and win");
        }

        /// <summary>The computer lets its people out of a yard that has no gate, and it does not take long.</summary>
        [UnityTest]
        public IEnumerator TheRivalLetsItsPeopleOut([Values(false, true)] bool poor)
        {
            yield return Settled(2); Foe.Reach(Age.Stronghold); var at = Site(12, 24, 70, Foe); Ring(Foe, BuildingKind.Palisade, at, 12); var shut = new List<Villager>(); for (int i = 0; i < 3; i++) { var v = (Villager)game.SpawnUnit(Foe, UnitKind.Villager, game.Map.OnGround(at + new Vector3(i * 2 - 2, 0, 0))); shut.Add(v); } if (poor) foreach (var k in Balance.Resources) if (k is not (ResourceKind.Food or ResourceKind.Water)) Foe.Stock.Add(k, -Foe.Stock[k]);
            var way = new List<Vector3>(); bool Home(Villager v) => game.Map.Nav.FindPath(v.transform.position, Foe.Home.Doorstep, false, way, null, .8f, Foe.Index) && game.Map.Nav.Arrives; Assert.IsFalse(shut.Any(Home), "shut in at first"); var computer = new ComputerPlayer(game, Foe, Difficulty.Normal); game.Computers.Add(computer); Assert.IsTrue(Run(150, () => shut.All(v => !v.Here() || Home(v))), $"they get out, {computer.Rescues} openings"); Assert.Greater(computer.Rescues, 0); Assert.LessOrEqual(computer.Rescues, 2, "one opening is enough");
        }
    }
}
