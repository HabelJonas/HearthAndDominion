using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Burning arrows, burning houses, fires that jump, and the people who run with buckets.</summary>
    public sealed class FireTests : MatchBase
    {
        /// <summary>Another building with this much room to the first one, wall to wall.</summary>
        Building Beside(Building b, BuildingKind kind, float gap, float room = 1.5f)
        {
            for (float r = 4; r < 75; r += .5f) for (int i = 0; i < 24; i++)
            {
                var q = game.Map.OnGround(b.transform.position + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * r); var turn = b.transform.rotation; float g = new Footprint(q, turn, Balance.Buildings[kind], true).Gap(b.Foot); if (g < gap || g > gap + room || !game.CanPlace(b.Owner, kind, q, turn, out _)) continue;
                var made = game.PlaceBuilding(b.Owner, kind, q, turn); if (!made) continue; made.Work(5000); return made;
            }
            Assert.Fail($"no place for a {kind} {gap} m beside the {b.Title}"); return null;
        }
        void Gone(Unit u) => game.Died(u, null);
        void Until(float size, Building b, float most = 200) => Assert.IsTrue(Run(most, () => b.Fire >= size), $"grows to {size}: {b.Fire}");
        IEnumerator Town(int seed, CivKind civ = CivKind.Germans) { yield return Settled(seed, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Calm(); foreach (var p in game.Players) p.Reach(Age.Stronghold); }

        // ---------- catching fire ----------
        [UnityTest]
        public IEnumerator OneRollForEveryVolley()
        {
            yield return Town(3); var house = Put(Me, BuildingKind.House, 26, true); var temple = Put(Me, BuildingKind.Temple, 30, true); Assert.IsFalse(house.OfStone); Assert.IsTrue(temple.OfStone);
            foreach (var (b, n, chance) in new[] { (house, 1, .05f), (house, 3, .15f), (house, 5, .25f), (house, 20, .25f), (temple, 1, .016f), (temple, 5, .08f), (temple, 20, .08f) }) Assert.AreEqual(chance, b.ChanceOfFire(n, Foe), .0001f, $"{n} archers at the {b.Title}");
            int Lit(Building b, int archers, int volleys) { int lit = 0; for (int i = 0; i < volleys; i++) { for (int a = 0; a < archers; a++) for (int shot = 0; shot < 3; shot++) b.Singe(900000 + a, Foe); for (float t = 0; t < 4.05f; t += .15f) b.Tick(.15f); if (!b.Burning) continue; lit++; while (b.Burning) b.Quench(); } return lit; }
            int few = Lit(house, 2, 1500), many = Lit(house, 12, 1500), stone = Lit(temple, 12, 1500); Debug.Log($"PLAYTEST lit in 1500 volleys: house by 2 archers {few} (150), by 12 {many} (375), temple by 12 {stone} (120)"); Assert.AreEqual(150, few, 40); Assert.AreEqual(375, many, 55); Assert.AreEqual(120, stone, 36);
            Foe.Upgrades.Add(Upgrade.FireArrows); Foe.Recount(); foreach (var (b, n, chance) in new[] { (house, 1, .08f), (house, 5, .4f), (house, 9, .4f), (temple, 1, .026f), (temple, 9, .13f) }) Assert.AreEqual(chance, b.ChanceOfFire(n, Foe), .0021f, $"improved: {n} archers at the {b.Title}");
            var site = Put(Me, BuildingKind.House, 26); for (int i = 0; i < 3000; i++) { site.Singe(1, Foe); site.Tick(.1f); } Assert.IsFalse(site.Burning, "what is not finished does not burn");
        }

        [UnityTest]
        public IEnumerator ArchersLightWhatTheyShootAt([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(3, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans, civ); Calm(); game.Fog.Revealed = true; foreach (var p in game.Players) { p.KnowsMap = true; p.Reach(Age.Settlement); } var house = Put(Me, BuildingKind.Barracks, 30, true); var from = house.Foot.Edge(house.transform.position + house.transform.forward * 30, 12); var bows = Enumerable.Range(0, 6).Select(i => At<Soldier>(Foe, UnitKind.Archer, from + new Vector3(i - 3, 0, 0))).ToList();
            foreach (var a in bows) a.Assault(house); float life = house.Life; Run(20); Assert.Less(house.Life, life, "arrows hurt"); Assert.IsFalse(house.Burning, "no fire arrows before the Stronghold Age"); Assert.IsFalse(game.InAir("FireArrow"));
            Foe.Reach(Age.Stronghold); bool burning = false; int arrows = 0, most = 0; for (int i = 0; i < 1200 && !burning; i++) { game.Tick(.1f); if (game.InAir("FireArrow")) arrows++; most = Mathf.Max(most, house.Volley); burning = house.Burning; foreach (var a in bows) a.Heal(99); } Debug.Log($"PLAYTEST {civ}: up to {most} archers in a volley, burning {burning}, {bows.Count(b => b.Here())} archers left"); Assert.Greater(arrows, 1); Assert.IsTrue(burning, $"6 archers light a barracks within two minutes: {house.Life}, {arrows}"); Assert.AreEqual(Balance.NewFire, house.Fire);
            foreach (var a in bows) Gone(a); int before = house.Fire; Run(13); Assert.Greater(house.Fire, before, "it burns on when they have left");
            var man = Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); var bow = At<Soldier>(Foe, UnitKind.Archer, man.transform.position + Vector3.right * 9); bow.Assault(man); for (int i = 0; i < 60; i++) { game.Tick(.1f); Assert.IsFalse(game.InAir("FireArrow"), "plain arrows for people"); }
        }

        // ---------- burning ----------
        [UnityTest]
        public IEnumerator AForgottenFireBurnsEverythingDown()
        {
            yield return Town(3); var barracks = Put(Me, BuildingKind.Barracks, 30, true); barracks.Ignite(-1); Assert.AreEqual(3, barracks.Fire); Run(5.9f); Assert.AreEqual(3, barracks.Fire); Run(.3f); Assert.AreEqual(4, barracks.Fire); Until(12, barracks); float grown = 0; float start = game.Clock;
            Assert.IsTrue(Run(200, () => !barracks.Here()), "burns down"); grown = game.Clock - start + 54; Debug.Log($"PLAYTEST wood burns down in {grown:0} s"); Assert.AreEqual(105, grown, 5);
            var well = Put(Me, BuildingKind.Well, 24, true); well.Ignite(-1); start = game.Clock; bool most = false; Assert.IsTrue(Run(400, () => { if (!well.Here()) return true; most |= well.Fire == 8; Assert.LessOrEqual(well.Fire, 8); return false; })); Debug.Log($"PLAYTEST stone burns down in {game.Clock - start:0} s"); Assert.IsTrue(most); Assert.AreEqual(330, game.Clock - start, 10);
            var hut = Put(Me, BuildingKind.House, 26, true); hut.Hurt(hut.MaxHealth * .5f, null); float life = hut.Life; hut.Ignite(-1); Assert.IsTrue(hut.Repair(1)); Assert.AreEqual(life, hut.Life, .0001f, "no repairs while it burns"); while (hut.Burning) hut.Quench(); hut.Repair(1); Assert.Greater(hut.Life, life);
        }

        /// <summary>Walls that have burned stay black, but what is built afterwards is clean.</summary>
        [UnityTest]
        public IEnumerator SootStaysWhereItBurned()
        {
            yield return Town(3); game.Fog.Revealed = true; float Soot(Building b) { var block = new MaterialPropertyBlock(); b.Model.GetComponentInChildren<Renderer>().GetPropertyBlock(block); return block.GetFloat("_Char"); }
            var store = Put(Me, BuildingKind.Storehouse, 26, true); store.Ignite(-1); Assert.IsTrue(Run(120, () => store.Life < .6f)); yield return null; yield return null; Assert.Greater(Soot(store), .3f, "black walls"); var site = Put(Me, BuildingKind.House, 26); yield return null; yield return null; Assert.AreEqual(0, Soot(site), "a new building site is clean"); site.Work(site.Info.Seconds / 2); yield return null; Assert.AreEqual(0, Soot(site)); Assert.Greater(Soot(store), .3f);
        }

        [UnityTest]
        public IEnumerator FiresJumpToNeighbours()
        {
            yield return Town(3); int pairs = 0, jumped = 0, far = 0; var from = new List<Building>();
            for (int i = 0; i < 9; i++) { var a = Put(Me, BuildingKind.House, 30 + i * 9, true); if (Me.Buildings.Any(b => b != a && b.Foot.Gap(a.Foot) <= 8.5f)) { game.Demolish(a); continue; } var near = Beside(a, BuildingKind.House, 5, 2); var away = Beside(a, BuildingKind.House, 9, 6); if (near.Foot.Gap(away.Foot) < 8.2f) { game.Demolish(away); away = null; } pairs++; a.Ignite(-1); from.Add(a); bool caught = false, wrong = false; Run(115, () => { caught |= near.Here() && near.Burning; wrong |= away && away.Here() && away.Burning && !caught; return false; }); if (caught) jumped++; if (wrong) far++; foreach (var b in Me.Buildings.Where(b => b.Kind == BuildingKind.House).ToList()) game.Demolish(b); yield return null; }
            Debug.Log($"PLAYTEST {jumped} of {pairs} fires jumped to the house beside them (67% expected), {far} further than 8 m"); Assert.GreaterOrEqual(pairs, 5); Assert.Greater(jumped, 0); Assert.AreEqual(0, far);
            // palisades burn, but pass nothing on
            var at = Site(6, 12, 40); var fence = game.PlaceWall(Me, BuildingKind.Palisade, at - Vector3.right * 6, at + Vector3.right * 6); Finish(fence); fence[0].Ignite(-1); Assert.IsTrue(fence[0].Burning); Assert.IsTrue(Run(140, () => !fence[0].Here()), "the palisade burns down"); Assert.IsTrue(fence.Skip(1).All(b => b.Here() && !b.Burning), "and the next piece stands");
        }

        // ---------- putting it out ----------
        [UnityTest]
        public IEnumerator PeopleAtTheWellPutOutFires([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Town(3, civ); var well = Put(Me, BuildingKind.Well, 24, true); var house = Beside(well, BuildingKind.House, 12, 4); var men = Enumerable.Range(0, 4).Select(_ => Make<Villager>(Me, UnitKind.Villager, well.transform.position)).ToList(); foreach (var v in men) v.Gather(well.Source); Run(12); Assert.IsTrue(men.All(v => v.Task == VillagerTask.Gathering)); Assert.AreEqual(4, well.Source.Workers);
            var said = new HashSet<string>(); float water = Me.Stock[ResourceKind.Water]; house.Ignite(1); float start = game.Clock; Assert.IsTrue(Run(60, () => { foreach (var v in men) said.Add(v.Status); return !house.Burning; }), $"out: {house.Fire}, {string.Join(", ", men.Select(v => v.Status))}"); Debug.Log($"PLAYTEST {Game.Flat(well.transform.position, house.transform.position):0} m from the well, 4 villagers on their own: out after {game.Clock - start:0.0} s, {water - Me.Stock[ResourceKind.Water]:0} L; {string.Join(", ", said)}");
            foreach (var s in new[] { "Filling a bucket", "Carrying water to the fire", "Putting out the fire" }) Assert.IsTrue(said.Contains(s), s); Run(10); Assert.AreEqual(4, well.Source.Workers); Assert.IsTrue(men.All(v => v.Task == VillagerTask.Gathering && v.GatheringKind == ResourceKind.Water), "back at the well: " + string.Join(", ", men.Select(v => v.Status))); Assert.AreEqual(0, house.Helpers.Count);
            // too far away for them, but an order reaches any distance
            Building far = null; for (int i = 0; i < 20 && !far; i++) { var b = Put(Me, BuildingKind.Storehouse, 70 + i * 4, true); if (Game.Flat(b.transform.position, well.transform.position) > 58) far = b; else game.Demolish(b); } Assert.IsTrue(far); Assert.IsFalse(Game.HasWell(Me, far.transform.position)); far.Ignite(-1); Run(12); Assert.AreEqual(0, far.Helpers.Count, "outside of the area"); for (int i = 0; i < 5; i++) men.Add(Make<Villager>(Me, UnitKind.Villager, well.transform.position)); foreach (var v in men) Assert.IsTrue(v.Give(new Errand { Deed = Deed.Douse, Who = far, At = far.transform.position, Text = "put out the fire" }, false)); Assert.AreEqual(9, far.Helpers.Count); Assert.IsTrue(Run(150, () => !far.Burning)); Assert.IsTrue(far.Here(), "saved"); Run(2); Assert.IsTrue(men.Take(4).All(v => v.Task == VillagerTask.Gathering), "and back to work: " + string.Join(", ", men.Select(v => v.Status)));
        }

        /// <summary>The numbers that the rules were made with: how long it takes and how much water it costs, for a wooden building and help that is on its way after 6 seconds.</summary>
        [UnityTest]
        public IEnumerator HowLongItTakes()
        {
            yield return Town(3); var well = Put(Me, BuildingKind.Well, 24, true); var rows = new List<string>(); foreach (float far in new[] { 15f, 30f, 45f })
            {
                Building New() => Beside(well, BuildingKind.House, far - .5f, 1); var house = New();
                foreach (int n in new[] { 2, 4, 6 })
                {
                    if (!house) break; while (house.Burning) house.Quench(); var men = Enumerable.Range(0, n).Select(_ => Make<Villager>(Me, UnitKind.Villager, well.transform.position)).ToList(); Run(1); house.Ignite(-1); Run(6); float start = game.Clock - 6, water = Me.Stock[ResourceKind.Water]; foreach (var v in men) Assert.IsTrue(v.Douse(house, true)); Run(170, () => !house.Here() || !house.Burning); bool saved = house.Here(); if (!saved) house = null; rows.Add($"{far} m, {n} villagers: {(!saved ? "lost" : house.Burning ? "still burning" : "out")} after {game.Clock - start:0} s, {water - Me.Stock[ResourceKind.Water]:0} L{(saved ? $", {house.Life * 100:0}% left" : "")}"); foreach (var v in men) Gone(v); if (saved && house.Life < 1) { while (house.Life < 1 && !house.Burning && house.Repair(5)) { } }
                    if (!saved) { yield return null; house = New(); }
                }
                game.Demolish(house); yield return null;
            }
            Debug.Log("PLAYTEST " + string.Join(" | ", rows));
        }

        [UnityTest]
        public IEnumerator NobodyRunsIntoEnemiesWithoutAnOrder()
        {
            yield return Town(3); var well = Put(Me, BuildingKind.Well, 24, true); var house = Beside(well, BuildingKind.House, 14, 4); var men = Enumerable.Range(0, 3).Select(_ => Make<Villager>(Me, UnitKind.Villager, well.transform.position)).ToList(); foreach (var v in men) v.Gather(well.Source); Run(8);
            var foe = At<Soldier>(Foe, UnitKind.Ram, house.Foot.Edge(house.transform.position + (house.transform.position - well.transform.position), 6)); house.Ignite(-1); Assert.IsTrue(house.Besieged); Run(10); Assert.AreEqual(0, house.Helpers.Count, "they stay back"); Assert.IsTrue(men.All(v => v.Task == VillagerTask.Gathering));
            Assert.IsTrue(men[0].Give(new Errand { Deed = Deed.Douse, Who = house, At = house.transform.position, Text = "put out the fire" }, false)); Run(6); Assert.AreEqual(1, house.Helpers.Count, "an order always counts"); Assert.IsTrue(men[0].Summoned); Gone(foe); Run(3); Assert.AreEqual(3, house.Helpers.Count, "the others come when the enemy is gone"); Assert.IsTrue(Run(60, () => !house.Burning)); Run(4); Assert.IsTrue(men.All(v => v.Task == VillagerTask.Gathering), string.Join(", ", men.Select(v => v.Status)));
        }

        [UnityTest]
        public IEnumerator AnEmptyStockTakesLonger()
        {
            yield return Town(3); var well = Put(Me, BuildingKind.Well, 24, true); var house = Beside(well, BuildingKind.House, 12, 3); var man = Make<Villager>(Me, UnitKind.Villager, well.transform.position); float Trip(out float used) { house.Ignite(-1); float before = Me.Stock[ResourceKind.Water]; Assert.IsTrue(man.Douse(house, true)); int fire = house.Fire; float start = game.Clock; bool first = false; float at = 0; Run(60, () => { if (house.Fire < fire) { if (first) return true; first = true; at = game.Clock; } fire = house.Fire; return false; }); used = before - Me.Stock[ResourceKind.Water]; float took = game.Clock - at; while (house.Burning) house.Quench(); Run(1); return took; }
            float full = Trip(out float paid); Me.Stock.Consume(ResourceKind.Water, 1e6f); Assert.AreEqual(0, Me.Stock[ResourceKind.Water]); float empty = Trip(out float none); Debug.Log($"PLAYTEST one run takes {full:0.0} s with water in the stock, {empty:0.0} s without; {paid} L and {none} L for two buckets"); Assert.AreEqual(20, paid, .01f); Assert.AreEqual(0, none, .01f); Assert.AreEqual(4, empty - full, .8f); Assert.AreEqual(0, Me.Stock[ResourceKind.Water]);
            // a bucket that is not needed any more goes back into the stock
            Me.Stock.Add(ResourceKind.Water, 10); house.Ignite(-1); man.Douse(house, true); Assert.IsTrue(Run(30, () => man.HasWater)); Assert.AreEqual(0, Me.Stock[ResourceKind.Water], .01f); man.Stop(); Assert.AreEqual(10, Me.Stock[ResourceKind.Water], .01f); Assert.IsFalse(man.Dousing); Assert.AreEqual(0, house.Helpers.Count);
            // the improvement: faster runs and a larger area
            while (house.Burning) house.Quench(); Rich(Me); float area = Game.WellArea(Me), slow = Trip(out _); Assert.AreEqual(40, area); Assert.IsTrue(well.Make(Upgrade.FireBrigade), well.WhyNot(Upgrade.FireBrigade)); Assert.IsTrue(Run(200, () => Me.Upgrades.Contains(Upgrade.FireBrigade))); Assert.AreEqual(55, Game.WellArea(Me)); float fast = Trip(out _); Debug.Log($"PLAYTEST with a fire brigade {slow:0.0} s become {fast:0.0} s"); Assert.AreEqual(slow / 1.3f, fast, .8f);
        }

        [UnityTest]
        public IEnumerator SoldiersHelpWhenToldTo()
        {
            yield return Town(3); var well = Put(Me, BuildingKind.Well, 24, true); var house = Beside(well, BuildingKind.House, 12, 4); var field = Field(Me, 8, 30); T New<T>(UnitKind k, int i) where T : Unit => At<T>(Me, k, field + new Vector3(i * 2 - 4, 0, 0)); var spear = New<Soldier>(UnitKind.Spearman, 0); var bow = New<Soldier>(UnitKind.Archer, 1); var rider = New<Soldier>(UnitKind.Rider, 2); var ram = New<Soldier>(UnitKind.Ram, 3); var hunter = New<Villager>(UnitKind.Hunter, 4); spear.Hold(); Run(1); var posts = new[] { spear, bow }.Select(s => s.transform.position).ToArray();
            house.Ignite(-1); Run(5); Assert.AreEqual(0, house.Helpers.Count); foreach (var u in new Unit[] { rider, ram }) { Assert.IsFalse(u.CanDouse); Assert.IsFalse(u.Douse(house, true), u.Title); } foreach (var u in new Unit[] { spear, bow, hunter }) Assert.IsTrue(u.Give(new Errand { Deed = Deed.Douse, Who = house, At = house.transform.position, Text = "put out the fire" }, false), u.Title); Assert.AreEqual(3, house.Helpers.Count);
            Assert.IsTrue(Run(80, () => !house.Burning), "out: " + house.Fire); Assert.IsTrue(Run(40, () => spear.IsIdle && bow.IsIdle && !spear.IsMoving && !bow.IsMoving), spear.Status + ", " + bow.Status); Assert.Less(Game.Flat(posts[0], spear.transform.position), 2.5f, "back at the post"); Assert.Less(Game.Flat(posts[1], bow.transform.position), 2.5f); Assert.IsTrue(spear.Holds);
            // archers come down from the wall and climb up again
            Me.Reach(Age.Kingdom); var at = Site(9, 14, 40); var wall = game.PlaceWall(Me, BuildingKind.Wall, at - Vector3.right * 9, at + Vector3.right * 9); Finish(wall); Assert.IsTrue(bow.Give(new Errand { Deed = Deed.Man, Who = wall[1], At = wall[1].transform.position, Text = "climb the wall" }, false)); Assert.IsTrue(Run(60, () => bow.OnTop)); house.Ignite(-1); Assert.IsTrue(bow.Give(new Errand { Deed = Deed.Douse, Who = house, At = house.transform.position, Text = "put out the fire" }, false)); Assert.IsTrue(Run(90, () => { while (house.Fire > 1) house.Quench(); return !house.Burning; }), "with one bucket: " + bow.Status); Assert.IsTrue(house.Here()); Assert.IsTrue(Run(90, () => bow.OnTop), "on the wall again: " + bow.Status);
            // no well, no water
            foreach (var b in Me.Buildings.Where(b => b.Kind == BuildingKind.Well).ToList()) game.Demolish(b); house.Ignite(-1); Assert.IsFalse(spear.Douse(house, true)); Assert.IsFalse(spear.Dousing); Run(3); Assert.IsFalse(Game.HasWater(Me));
        }

        [UnityTest]
        public IEnumerator BuildersPutOutTheFireFirst()
        {
            yield return Town(3); var well = Put(Me, BuildingKind.Well, 24, true); var house = Beside(well, BuildingKind.House, 12, 4); var man = Make<Villager>(Me, UnitKind.Villager, house.transform.position + house.transform.forward * 9); house.Hurt(house.MaxHealth * .4f, null); man.Build(house); Assert.IsTrue(Run(20, () => house.Life > .601f), man.Status); house.Ignite(-1); Assert.IsTrue(Run(2, () => man.Dousing), "leaves the hammer: " + man.Status); Assert.IsTrue(man.Summoned);
            for (int i = 0; i < 2; i++) Make<Villager>(Me, UnitKind.Villager, well.transform.position).Douse(house, true); Assert.IsTrue(Run(90, () => !house.Burning)); Assert.IsTrue(Run(5, () => man.Task == VillagerTask.Building), "and takes it up again: " + man.Status); Assert.IsTrue(Run(120, () => house.Life >= 1), "repaired");
            // a queue of orders: the fire first, then wood
            var tree = game.FindNode(Me, ResourceKind.Wood, man.transform.position, 200); house.Ignite(-1); Assert.IsTrue(man.Give(new Errand { Deed = Deed.Douse, Who = house, At = house.transform.position, Text = "put out the fire" }, false)); Assert.IsTrue(man.Give(new Errand { Deed = Deed.Gather, Node = tree, Kind = ResourceKind.Wood, At = tree.transform.position, Text = "cut wood" }, true)); while (house.Fire > 1) house.Quench(); Assert.IsTrue(Run(60, () => !house.Burning)); Run(1); Assert.AreEqual(ResourceKind.Wood, man.GatheringKind, man.Status);
        }

        // ---------- the rival ----------
        /// <summary>The rival covers its town with wells, keeps people at them, and puts out what burns. Archers of the enemy still do harm.</summary>
        [UnityTest]
        public IEnumerator TheRivalFightsFires([Values(3, 5)] int seed)
        {
            yield return Load(seed, true, Civs[seed % 2], Civs[(seed + 1) % 2]); while (game.Clock < 60 * 17) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; }
            foreach (var p in game.Players)
            {
                var wells = p.Buildings.Where(b => b.Kind == BuildingKind.Well && b.Complete).ToList(); var town = p.Buildings.Where(b => b.Complete && !b.Info.Closes).ToList(); int covered = town.Count(b => Game.HasWell(p, b.transform.position)); Debug.Log($"PLAYTEST seed {seed} {p.Civ.Name}, {p.Age}: {wells.Count} wells with {string.Join("/", wells.Select(w => $"{w.Yield * 100:0}%"))} and {string.Join("/", wells.Select(w => w.Source.Workers))} people cover {covered} of {town.Count} buildings, {p.Stock[ResourceKind.Water]:0} L, fire brigade {p.Upgrades.Contains(Upgrade.FireBrigade)}");
                Assert.Greater(covered, town.Count * .7f, "covered"); Assert.Greater(wells.Count(w => w.Source.Workers > 0), wells.Count * .6f, "people at the wells");
                int lost = 0; var took = new List<string>(); foreach (var b in town.Where(b => b.Here() && b != p.Hearth && Game.HasWell(p, b.transform.position)).Where((_, i) => i % 7 == 2).Take(5)) { string name = b.Title; float start = game.Clock; if (b.Burning || !b.Here()) continue; b.Ignite(-1); Run(200, () => !b.Here() || !b.Burning); if (!b.Here()) lost++; took.Add($"{name} {game.Clock - start:0} s"); yield return null; } Debug.Log($"PLAYTEST seed {seed} {p.Civ.Name} puts out: {string.Join(", ", took)}; {lost} lost"); Assert.LessOrEqual(lost, 1);
            }
        }

        // ---------- water ----------
        /// <summary>Whoever marches and fights on the way does not waste arrows on a house that burns already.</summary>
        [UnityTest]
        public IEnumerator ArchersGoFromHouseToHouse()
        {
            yield return Settled(3); Calm(); Foe.Reach(Age.Stronghold); game.Computers.Clear(); var houses = Enumerable.Range(0, 5).Select(_ => Put(Foe, BuildingKind.House, 26, true)).ToList(); foreach (var u in Foe.Entities.OfType<Unit>().Where(u => u is not Ship).ToList()) u.Hurt(9999, null); yield return null;
            var (a, b) = houses.SelectMany(x => houses.Where(y => y.Id > x.Id).Select(y => (x, y))).OrderBy(p => Game.Flat(p.x.transform.position, p.y.transform.position)).First(); var bow = Make<Soldier>(Me, UnitKind.Archer, Vector3.Lerp(a.transform.position, b.transform.position, .47f)); Building Next() => game.NearestFoe(bow, 60, true) as Building;
            Assert.AreSame(a, Next(), "the closest one"); a.Ignite(-1); Assert.AreSame(a, Next(), "as long as they have no burning arrows"); Me.Reach(Age.Stronghold); Assert.AreSame(b, Next(), "then the one that does not burn yet"); b.Ignite(-1); var third = Next(); Assert.IsTrue(!third.Burning || houses.TrueForAll(h => h.Burning || h.Distance(bow.transform.position) > third.Distance(bow.transform.position) + 15), third.Title);
            bow.AttackMove(a.transform.position); while (b.Burning) b.Quench(); Run(2); Assert.AreSame(b, bow.Foe, "and on the march as well"); Debug.Log($"PLAYTEST {Game.Flat(a.transform.position, b.transform.position):0} m between the houses, the third target is a {third.Title}, burning {third.Burning}");
        }

        /// <summary>A raid on a town where nobody gives orders: guards fight, the people at the wells look after the fires. It hurts, but the town stands.</summary>
        [UnityTest]
        public IEnumerator ARaidWithBurningArrows([Values(2, 3, 5)] int seed)
        {
            yield return Settled(seed); game.Computers.Clear(); Me.Reach(Age.Stronghold); Foe.Reach(Age.Stronghold); game.Fog.Revealed = true; var kinds = new[] { BuildingKind.House, BuildingKind.House, BuildingKind.House, BuildingKind.House, BuildingKind.House, BuildingKind.Storehouse, BuildingKind.Barracks, BuildingKind.ArcheryRange, BuildingKind.Workshop, BuildingKind.Smithy };
            var wells = Enumerable.Range(0, 2).Select(i => Put(Me, BuildingKind.Well, 22 + 16 * i, true, 3)).ToList(); foreach (var k in kinds) Put(Me, k, 26, true, 3); foreach (var w in wells) for (int i = 0; i < 2; i++) Make<Villager>(Me, UnitKind.Villager, w.transform.position).Gather(w.Source); var home = Me.Home.transform.position; for (int i = 0; i < 8; i++) Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); for (int i = 0; i < 4; i++) Make<Soldier>(Me, UnitKind.Archer, Me.Home.Doorstep); Run(5);
            var far = game.Map.OnGround(home); for (int i = 0; i < 400; i++) { var p = game.Map.OnGround(home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (75 + i * .1f)); if (p.y > 1 && game.Map.Nav.IsWalkable(p) && game.SameLand(p, Me.Home.Doorstep)) { far = p; break; } }
            foreach (var (kind, n) in new[] { (UnitKind.Archer, 5), (UnitKind.Spearman, 6), (UnitKind.Rider, 3) }) for (int i = 0; i < n; i++) Make<Soldier>(Foe, kind, far); Run(1); foreach (var s in Foe.Soldiers) s.AttackMove(Me.Home.Doorstep); int lit = 0, all = Me.Buildings.Count(), most = 0; var alight = new HashSet<Building>(); float over = 0, out0 = 0; float water = Me.Stock[ResourceKind.Water];
            for (int step = 0; step < 480 && (step < 60 || Foe.Soldiers.Any() || Game.Fires(Me) > 0); step++) { Run(1, () => { foreach (var b in Me.Buildings) if (b.Burning && alight.Add(b)) lit++; alight.RemoveWhere(b => !b.Here() || !b.Burning); return false; }); most = Mathf.Max(most, alight.Count); if (over == 0 && !Foe.Soldiers.Any()) over = step; if (alight.Count == 0 && out0 == 0 && over > 0) out0 = step; if (step % 40 == 0) yield return null; }
            int lost = all - Me.Buildings.Count(); Debug.Log($"PLAYTEST raid {seed}: {lit} fires, up to {most} at the same time, {lost} of {all} buildings lost, the fight was over after {(over > 0 ? over.ToString("0") : "-")} s, the fires after {(out0 > 0 ? out0.ToString("0") : "-")} s, {Me.Soldiers.Count()} of 12 defenders left, {Foe.Soldiers.Count()} raiders left, {Foe.Soldiers.Count(s => s.Kind == UnitKind.Archer)} of them archers"); Assert.Less(lost * 2, all, "the town stands");
        }

        [UnityTest]
        public IEnumerator WetGroundGivesMoreWater()
        {
            float wet = 0, dry = 0; foreach (int seed in new[] { 3, 5 })
            {
                yield return Settled(seed); float rate = Put(Me, BuildingKind.Well, 24, true) is var first ? first.Source.Rate / first.Yield : 0; var places = new Dictionary<float, Vector3>(); for (int i = 0; i < 6000; i++) { var q = game.Map.OnGround(Me.Home.transform.position + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (18 + i * .02f)); var fits = Quaternion.identity; Game.Fit(BuildingKind.Well, ref q, ref fits); float y = game.Map.WellAt(q); if (!places.ContainsKey(y) && game.CanPlace(Me, BuildingKind.Well, q, Quaternion.identity, out _)) places[y] = q; } Debug.Log($"PLAYTEST seed {seed}: " + string.Join(", ", places.Select(p => $"{p.Key * 100:0}% at {Game.Flat(p.Value, Me.Home.transform.position):0} m")));
                foreach (var (y, at) in places) { var well = game.PlaceBuilding(Me, BuildingKind.Well, at, Quaternion.identity); if (!well) continue; well.Work(5000); Assert.AreEqual(y, well.Yield); Assert.AreEqual(rate * y, well.Source.Rate, .001f); if (y > 1) wet++; if (y < 1) dry++; }
            }
            foreach (int seed in new[] { 1, 2, 3 })
            {
                yield return Load(seed); var share = new List<string>(); foreach (var i in game.Map.Islands) { var n = new int[3]; for (float z = -i.Radius; z < i.Radius; z += 6) for (float x = -i.Radius; x < i.Radius; x += 6) { var q = new Vector3(i.Center.x + x, 0, i.Center.y + z); if (game.Map.IslandAt(q) != i || !game.Map.Nav.IsWalkable(q)) continue; float y = game.Map.WellAt(game.Map.OnGround(q)); n[y < 1 ? 0 : y > 1 ? 2 : 1]++; } float all = Mathf.Max(1, n.Sum()); Assert.Greater((n[1] + n[2]) / all, .35f, $"enough good places for a well on the {i.Biome} island of map {seed}"); share.Add($"{i.Biome} {n[0] / all * 100:0}/{n[1] / all * 100:0}/{n[2] / all * 100:0}"); } Debug.Log($"PLAYTEST seed {seed}, dry/normal/wet in percent: {string.Join(", ", share)}");
            }
            Assert.Greater(wet, 0, "a wet place close to one of the homes"); Assert.Greater(dry, 0, "a dry one"); Assert.AreEqual(2, Balance.WaterPerMeal);
        }
    }
}
