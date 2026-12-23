using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>The flag of a building: new people go there and do what the place asks for.</summary>
    public sealed class FlagTests : MatchBase
    {
        /// <summary>Trains somebody and waits until they step out.</summary>
        T New<T>(Building b, UnitKind kind) where T : Unit { var before = Me.Entities.OfType<T>().ToList(); Assert.IsTrue(b.Train(kind), b.WhyNot(kind)); T born = null; Assert.IsTrue(Run(90, () => (born = Me.Entities.OfType<T>().FirstOrDefault(u => u.Kind == kind && !before.Contains(u))) != null), "is trained"); return born; }

        [UnityTest]
        public IEnumerator NewVillagersHelpToBuild()
        {
            yield return Settled(3); Calm(); foreach (var p in game.Players) p.Reach(Age.Kingdom); for (int i = 0; i < 3; i++) Put(Me, BuildingKind.House, 24, true); var home = Me.Home; var site = Put(Me, BuildingKind.Barracks, 34); home.PlantFlag(null, site.Doorstep, site); Assert.AreEqual("help to build the Barracks", home.FlagText); Assert.AreEqual(site.Doorstep, home.Flag.Value);
            var one = New<Villager>(home, UnitKind.Villager); Assert.AreEqual(VillagerTask.Building, one.Task, one.Status); Assert.AreSame(site, one.Site); var two = New<Villager>(home, UnitKind.Villager); Assert.AreSame(site, two.Site); Assert.IsTrue(Run(60, () => site.Builders >= 2 && site.Progress > 0), "both build: " + one.Status); Assert.IsTrue(Run(200, () => site.Complete), "it gets done"); Assert.AreEqual(3, Me.Villagers.Count() - Me.Villagers.Count(v => v != one && v != two) + 1);
            // it stands: whoever comes now goes on with the next site close by, or just walks there when nothing is left to do
            var next = Put(Me, BuildingKind.Storehouse, 40); bool close = next.Foot.Distance(site.transform.position) < 60; var three = New<Villager>(home, UnitKind.Villager); if (close) Assert.AreSame(next, three.Site, "the next site: " + three.Status); next.Work(5000); Run(1); var four = New<Villager>(home, UnitKind.Villager); Assert.AreEqual(VillagerTask.Moving, four.Task, four.Status); Assert.IsTrue(Run(60, () => four.IsIdle)); Assert.Less(Game.Flat(four.transform.position, site.Doorstep), 6);
            // damaged, burning, and gone
            site.Hurt(site.MaxHealth * .4f, null); Assert.AreEqual("repair the Barracks", home.FlagText); var five = New<Villager>(home, UnitKind.Villager); Assert.AreSame(site, five.Site, "repairs: " + five.Status); Assert.IsTrue(Run(120, () => site.Life > .99f)); var place = site.Doorstep; site.Hurt(99999, null); Run(.5f); Assert.IsNull(home.FlagText); var six = New<Villager>(home, UnitKind.Villager); Assert.AreEqual(VillagerTask.Moving, six.Task, "walks to the place: " + six.Status); Assert.Less(Game.Flat(six.Destination, place), 8);
        }

        [UnityTest]
        public IEnumerator TheFlagOnFieldsTemplesAndWalls([Values] CivKind civ)
        {
            yield return Settled(3, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Calm(); foreach (var p in game.Players) p.Reach(Age.Kingdom); for (int i = 0; i < 4; i++) Put(Me, BuildingKind.House, 24, true); var home = Me.Home; var temple = Put(Me, BuildingKind.Temple, 30, true); var farm = Put(Me, BuildingKind.Farm, 34); var range = Put(Me, BuildingKind.ArcheryRange, 34, true); var barracks = Put(Me, BuildingKind.Barracks, 34, true);
            home.PlantFlag(null, farm.Doorstep, farm); var farmer = New<Villager>(home, UnitKind.Villager); Assert.AreSame(farm, farmer.Site); Assert.IsTrue(Run(120, () => farm.Complete)); Assert.IsTrue(Run(10, () => farmer.Task == VillagerTask.Gathering), "works on the new field: " + farmer.Status); var second = New<Villager>(home, UnitKind.Villager); Assert.AreEqual(VillagerTask.Gathering, second.Task, "and so does everyone after that: " + second.Status); Assert.IsTrue(farm.Source.Workers >= 2);
            home.PlantFlag(null, temple.Doorstep, temple); Assert.AreEqual($"pray in the {temple.Title}", home.FlagText); var lay = New<Villager>(home, UnitKind.Villager); Assert.AreSame(temple, lay.Church); var other = Put(Me, BuildingKind.Temple, 44, true); temple.PlantFlag(null, other.Doorstep, other); var monk = New<Monk>(temple, UnitKind.Monk); Assert.AreSame(other, monk.Temple, "monks pray where the flag is"); temple.PlantFlag(null, null, null); Assert.AreSame(temple, New<Monk>(temple, UnitKind.Monk).Temple, "and at home without one");
            var at = Site(7, 13); var ring = Ring(Me, BuildingKind.Wall, at, 7); Finish(ring); var wall = ring.First(b => b && b.Info.Walk > 0); foreach (var b in new[] { range, barracks }) { b.PlantFlag(null, wall.Doorstep, wall); Assert.AreEqual("climb the wall if they can shoot", b.FlagText); } var archer = New<Soldier>(range, UnitKind.Archer); Assert.IsTrue(archer.Bound || archer.Wall, "archers go up: " + archer.Status); var guard = New<Soldier>(barracks, UnitKind.Spearman); Assert.IsFalse(guard.Bound); Assert.IsTrue(guard.IsMoving, "the others stand below");
        }

        [UnityTest]
        public IEnumerator TheFlagIsSavedAndSentToTheHost()
        {
            yield return Settled(3); Calm(); game.Occupy(1, true); foreach (var p in game.Players) p.Reach(Age.Stronghold); var her = game.Players[1]; var site = Put(her, BuildingKind.Barracks, 30); var mine = Put(Me, BuildingKind.Barracks, 30); var sent = new List<byte[]>(); void Order(System.Action<Orders> what) { sent.Clear(); game.Seat = 1; game.Replica = new MatchReplica(w => sent.Add(w.ToArray())); try { what(game.Orders); } finally { game.Replica = null; game.Seat = 0; } foreach (var m in sent) { var r = new Wire(m); Assert.AreEqual('O', r.Byte()); r.Byte(); game.Orders.Obey(her, r); } }
            Order(o => o.Rally(her.Home, null, site.Doorstep, site)); Assert.AreSame(site, her.Home.RallyTo); Order(o => o.Rally(her.Home, null, mine.Doorstep, mine)); Assert.AreSame(site, her.Home.RallyTo, "nobody helps the other side"); int id = site.Id; var data = game.Save(); yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Resume(data); her = game.Players[1]; Assert.AreEqual(id, her.Home.RallyTo.Id); Assert.IsTrue(her.Home.Train(UnitKind.Villager)); int people = her.Villagers.Count(); Assert.IsTrue(Run(60, () => her.Villagers.Count() > people)); Assert.AreSame(her.Home.RallyTo, her.Villagers.OrderBy(v => v.Id).Last().Site);
        }

        // ---------- how far things reach ----------
        static List<Area> Areas(BuildingKind k, Player p, Building b = null) { var l = new List<Area>(); Building.AreasOf(k, p, b, l); return l; }

        /// <summary>The circles tell the truth: whoever stands inside is hit, healed or helped, and nobody outside.</summary>
        [UnityTest]
        public IEnumerator CirclesTellTheTruth()
        {
            yield return Settled(3); Calm(); foreach (var p in game.Players) { p.Reach(Age.Dominion); p.KnowsMap = true; } float Far(BuildingKind k, Zone z) => Areas(k, Me).Single(a => a.Zone == z).Far; Assert.AreEqual(42, Far(BuildingKind.ArrowTower, Zone.Arrows)); Assert.AreEqual(34, Far(BuildingKind.Hearth, Zone.Arrows)); Assert.AreEqual(27, Far(BuildingKind.ForesterLodge, Zone.Trees)); Assert.AreEqual(16, Far(BuildingKind.Temple, Zone.Healing)); Assert.AreEqual(Game.WellArea(Me), Far(BuildingKind.Well, Zone.Water)); Assert.AreEqual(120, Far(BuildingKind.Lookout, Zone.Sight), 40); Assert.AreEqual(18, Far(BuildingKind.SiegeWorkshop, Zone.Repairs)); Assert.AreEqual(Balance.PreyRange, Far(BuildingKind.HunterLodge, Zone.Hunting)); foreach (var k in new[] { BuildingKind.CatapultTower, BuildingKind.BallistaTower, BuildingKind.FireTower }) Assert.Greater(Far(k, Zone.Weapon), 20); Assert.Greater(Areas(BuildingKind.CatapultTower, Me).Single().Near, 5); foreach (var k in new[] { BuildingKind.House, BuildingKind.Farm, BuildingKind.Storehouse, BuildingKind.Smithy }) Assert.IsEmpty(Areas(k, Me), k.ToString());
            Assert.IsEmpty(Areas(BuildingKind.Lookout, Me).Where(a => a.Zone == Zone.Arrows)); Me.Learn(Balance.Upgrades.First(u => u.Value.Perks.Any(p => p.Stat == Stat.LookoutArrows)).Key); Assert.AreEqual(1, Areas(BuildingKind.Lookout, Me).Count(a => a.Zone == Zone.Arrows), "after the improvement");
            // arrows
            var at = Site(7, 60, 80); var tower = Put(Me, BuildingKind.ArrowTower, 60, true); var way = Vector3.zero; Vector3 Stand(float d) { for (int i = 0; i < 72; i++) { var dir = Quaternion.Euler(0, i * 5, 0) * Vector3.forward; var edge = tower.Foot.Edge(tower.transform.position + dir * 100, 0); var p = game.Map.OnGround(edge + dir * d); if (Mathf.Abs(tower.Foot.Distance(p) - d) < .6f && game.Map.Nav.IsWalkable(p) && p.y > 1) return p; } Assert.Fail("no place at " + d); return default; }
            float reach = Areas(BuildingKind.ArrowTower, Me, tower).Single().Far; var near = At<Soldier>(Foe, UnitKind.Catapult, Stand(reach - 2)); var away = At<Soldier>(Foe, UnitKind.Catapult, Stand(reach + 2)); foreach (var s in new[] { near, away }) s.Hold(); for (int i = 0; i < 120; i++) { game.Tick(.1f); } Assert.Less(near.Life, 1, "inside"); Assert.AreEqual(1, away.Life, "outside");
            // archers on a wall reach further than on the ground
            var ring = Ring(Me, BuildingKind.Wall, at, 7); Finish(ring); var wall = ring.First(b => b && b.Info.Walk > 0); Assert.IsEmpty(Areas(wall.Kind, Me, wall)); var archer = At<Soldier>(Me, UnitKind.Archer, game.Map.OnGround(at)); Assert.IsTrue(archer.Man(wall)); Assert.IsTrue(Run(60, () => archer.OnTop)); var on = archer.Wall; Assert.AreEqual(archer.Reach, Areas(on.Kind, Me, on).Single().Far);
        }

        /// <summary>Where areas of one kind overlap, only the outline around all of them is drawn.</summary>
        [UnityTest]
        public IEnumerator CirclesOfOneKindBecomeOneLine()
        {
            yield return Settled(3); var at = Me.Home.transform.position; at.y = 0; var turned = Quaternion.Euler(0, 30, 0) * Vector3.right; var one = new Reach(at, turned, 6, 4, 40); var two = new Reach(at + new Vector3(45, 0, 10), Vector3.right, 0, 0, 38, 12); var far = new Reach(at + new Vector3(0, 0, -300), Vector3.right, 0, 0, 30); var inside = new Reach(at + new Vector3(4, 0, 4), Vector3.right, 0, 0, 10); var all = new List<Reach> { one, two, far, inside }; int crowd = 1;
            (int seen, int hidden) Line(Reach r, bool hole, List<Reach> others) { var ring = new RangeRing(game.transform); ring.Show(game.Map, r, hole, game.Assets.Zone, others, ++crowd); var mesh = ring.Body.GetComponent<MeshFilter>().sharedMesh; var p = mesh.vertices; var c = mesh.colors32; int seen = 0, hidden = 0; for (int i = 0; i < p.Length; i += 5) { bool covered = others != null && others.Any(o => o.Holds(p[i])); Assert.AreEqual(covered ? 0 : 255, c[i].a); if (covered) hidden++; else seen++; } Object.Destroy(ring.Body); return (seen, hidden); }
            foreach (var r in new[] { one, two }) { var (seen, hidden) = Line(r, false, all); Assert.Greater(seen, 60, "the outer part stays"); Assert.Greater(hidden, 20, "the part inside the other one goes"); Assert.AreEqual(0, Line(r, false, null).hidden, "alone it is whole"); } Assert.AreEqual(0, Line(far, false, all).hidden, "far away from the others"); Assert.AreEqual(0, Line(inside, false, all).seen, "a small one inside a large one adds nothing"); var hole = Line(two, true, all); Assert.Greater(hole.seen, 20, "too close to shoot at, for this one"); Assert.Greater(hole.hidden, 5, "but the other one reaches there");
        }
    }
}
