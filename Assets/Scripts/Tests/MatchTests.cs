using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Settling, building, ages, improvements and meals.</summary>
    public sealed class SettlementTests : MatchBase
    {
        [UnityTest]
        public IEnumerator HumanCanPlayTheOpening()
        {
            yield return Load(3); var controls = Object.FindAnyObjectByType<Controls>(); Assert.AreSame(Me.Ship, controls.Selection.Single(), "the ship starts selected");
            var target = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(Me.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, Me.Ship.transform.position)).First();
            controls.Command(null, null, target.Anchorage); Assert.IsTrue(Me.Ship.IsMoving, "the ship sails on a right click"); Assert.IsTrue(Run(150, () => !Me.Ship.IsMoving), "the ship arrives"); Assert.IsTrue(game.Fog.IsExplored(target.Position), "the island is discovered");
            Assert.IsTrue(Me.Ship.Found(target)); Assert.IsTrue(Run(60, () => Me.Hearth && Me.Hearth.Complete), "the Hearth is finished"); Assert.Less(Me.Stock[ResourceKind.Wood], Balance.ShipSupplies.Wood, "the Hearth costs wood");
            for (int i = 0; i < 4; i++) Assert.IsTrue(Me.Hearth.TrainVillager(), "villager " + i); Assert.IsTrue(Run(80, () => Me.VillagerCount == 4), "villagers arrive");
            var well = Put(Me, BuildingKind.Well, 20); foreach (var v in Me.Villagers.Take(2).ToList()) v.Build(well); Assert.IsTrue(Run(70, () => well.Complete), "the well is dug"); Run(1); Assert.AreEqual(2, Me.Gatherers(ResourceKind.Water), "the builders draw water");
            int n = 0; var kinds = new[] { ResourceKind.Wood, ResourceKind.Food }; foreach (var v in Me.Villagers.Skip(2).ToList()) { var node = game.FindNode(Me, kinds[n], Me.Hearth.Doorstep, 400); Assert.IsNotNull(node, "a node for " + kinds[n]); controls.Select(v); controls.Command(null, node, node.transform.position); n++; }
            var before = Balance.Resources.Select(k => Me.Stock[k]).ToArray(); Run(90); Assert.Greater(Me.Stock[ResourceKind.Wood], before[0], "wood arrives"); Assert.Greater(Me.Stock[ResourceKind.Food], before[1] - 12, "food arrives"); Assert.Greater(Me.Stock[ResourceKind.Water], before[2], "more water arrives than people drink"); Assert.AreEqual(0, Me.Villagers.Count(v => v.IsIdle), "nobody stands around");
            var house = Put(Me, BuildingKind.House, 22); var builder = Me.Villagers.First(); var job = builder.GatheringKind; builder.Build(house); Assert.IsTrue(Run(60, () => house.Complete), "the house is built"); Assert.AreEqual(10, Me.Housing); Run(1); Assert.AreEqual(job, builder.GatheringKind, "the builder returns to work");
        }

        [UnityTest]
        public IEnumerator VillagersBuildAndDeliverAtTheClosestSide()
        {
            yield return Settled(2); Calm(); var turn = Quaternion.Euler(0, 30, 0); var spot = Field(Me, 24); for (int i = 1; !game.CanPlace(Me, BuildingKind.Storehouse, spot, turn, out _) && i < 60; i++) spot = Field(Me, 24, 45 + i * 2); Assert.IsTrue(game.CanPlace(Me, BuildingKind.Storehouse, spot, turn, out var why), why); var store = game.PlaceBuilding(Me, BuildingKind.Storehouse, spot, turn);
            var all = new List<(Villager v, Vector3 from)>(); for (int i = 0; i < 8; i++) { var p = spot + Quaternion.Euler(0, i * 45 + 10, 0) * Vector3.forward * 20; var v = Make<Villager>(Me, UnitKind.Villager, p); all.Add((v, v.transform.position)); }
            foreach (var (v, from) in all) { v.Build(store); float straight = store.Foot.Distance(from), way = 0; var last = from; Assert.IsTrue(Run(20, () => { way += Game.Flat(last, v.transform.position); last = v.transform.position; return !v.IsMoving && store.Foot.Distance(last) < 2; }), "arrives: " + v.Status); Assert.Less(way, straight + 3.5f, $"walks straight to the closest side, from {from - spot}"); v.Stop(); }
            store.Work(100); Assert.IsTrue(store.Complete);
            // the same for deliveries, also when many arrive at once
            foreach (var (v, from) in all) v.transform.position = from; var ways = new float[all.Count]; var lasts = all.Select(a => a.from).ToArray(); var done = new bool[all.Count]; var tree = game.FindNode(Me, ResourceKind.Wood, spot, 300);
            foreach (var (v, _) in all) { v.Gather(tree); typeof(Villager).GetProperty("Carrying").SetValue(v, 10f); v.ReturnLoad(); }
            float wood = Me.Stock[ResourceKind.Wood]; Run(20, () => { for (int i = 0; i < all.Count; i++) if (!done[i]) { ways[i] += Game.Flat(lasts[i], all[i].v.transform.position); lasts[i] = all[i].v.transform.position; done[i] = all[i].v.Carrying == 0; } return done.All(d => d); });
            Assert.IsTrue(done.All(d => d), "all delivered"); Assert.GreaterOrEqual(Me.Stock[ResourceKind.Wood], wood + 79); for (int i = 0; i < all.Count; i++) Assert.Less(ways[i], store.Foot.Distance(all[i].from) + 3.5f, "drops off at the closest side, from " + (all[i].from - spot));
        }

        [UnityTest]
        public IEnumerator FiveAgesWithEveryLandmark([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ, [Values(0, 1)] int choice)
        {
            goods = true; yield return Settled(4 + choice, civ, civ); Calm(); Assert.IsNotNull(game.WhyNot(Me, Me.LandmarksFor(Age.Settlement).First()), "a landmark needs people"); while (Me.VillagerCount < 44) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Run(1); var skins = new HashSet<string>();
            foreach (var age in new[] { Age.Settlement, Age.Stronghold, Age.Kingdom, Age.Dominion })
            {
                Assert.AreEqual(age, Me.NextAge); skins.Add(Building.ModelOf(BuildingKind.Hearth, Me.Civ, Me.Age)); var two = Me.LandmarksFor(age).ToList(); Assert.AreEqual(2, two.Count, "two landmarks for " + age); if (age < Age.Dominion) Assert.IsNotNull(game.WhyNot(Me, Me.LandmarksFor(age + 1).First()), "one age after the other");
                var mark = Put(Me, two[choice], 34); Assert.IsNotNull(game.WhyNot(Me, two[1 - choice]), "only one landmark at a time"); Assert.AreSame(mark, Me.LandmarkInWork); foreach (var v in Me.Villagers.Take(8)) v.Build(mark); Assert.IsTrue(Run(260, () => mark.Complete), $"{mark.Title} is built: {mark.Progress:0.00}, {mark.Builders} builders"); Assert.AreEqual(age, Me.Age, "it brings the next age"); Assert.IsNotNull(game.WhyNot(Me, two[1 - choice]), "the other one is gone");
                foreach (var kind in Balance.BuildMenu) Assert.AreEqual(Balance.Buildings[kind].Age <= age, game.WhyNot(Me, kind) == null, $"{kind} in {age}");
            }
            Assert.AreEqual(3, skins.Count, "the Hearth grows with the ages"); Assert.AreEqual(Age.Dominion, Me.NextAge); Debug.Log($"PLAYTEST {civ} {choice}: five ages after {game.Clock / 60:0.0} minutes with free resources");
        }

        [UnityTest]
        public IEnumerator EveryBuildingEveryImprovementEveryUnit([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            goods = true; yield return Settled(6, civ, civ); Calm(); Me.Reach(Age.Dominion); foreach (var k in Balance.BuildMenu) { var b = Put(Me, k, 26); b.Work(500); Assert.IsTrue(b.Complete); Assert.IsNotNull(b.Visual.GetComponentInChildren<MeshRenderer>(), "looks like something: " + k); }
            for (int i = 0; i < 8; i++) Put(Me, BuildingKind.House, 30, true); foreach (var kind in Balance.BuildMenu) Assert.IsTrue(Balance.UpgradesAt(kind).Any(), "every building has improvements: " + kind); Assert.IsTrue(Balance.UpgradesAt(BuildingKind.Hearth).Any());
            float Sum() => System.Enum.GetValues(typeof(Stat)).Cast<Stat>().Sum(s => Me.Of(s));
            foreach (var u in Balance.Upgrades.Keys.Where(game.Offers).OrderBy(u => Balance.Upgrades[u].Age).ThenBy(u => u).ToList())
            {
                var at = Me.Buildings.First(b => b.Kind == Balance.Upgrades[u].At); float before = Sum(); Assert.IsTrue(at.Make(u), $"{u}: {at.WhyNot(u)}"); Assert.IsTrue(Run(90, () => Me.Upgrades.Contains(u)), u + " finishes"); Assert.AreNotEqual(before, Sum(), u + " changes something"); Assert.IsFalse(at.CanMake(u), "only once");
            }
            Assert.AreEqual(Balance.Upgrades.Keys.Count(game.Offers), Me.Upgrades.Count); foreach (UnitKind kind in System.Enum.GetValues(typeof(UnitKind)))
            {
                if (kind == UnitKind.Hearthbearer) continue; var at = Me.Buildings.FirstOrDefault(b => b.Trains.Contains(kind)); Assert.IsNotNull(at, kind + " can be trained somewhere"); int had = Have(Me, kind); Assert.IsTrue(at.Train(kind), $"{kind}: {at.WhyNot(kind)}"); Assert.IsTrue(Run(120, () => Have(Me, kind) > had), $"{kind} arrives, {Me.People}/{Me.Housing} people"); var made = Me.Entities.OfType<Unit>().Last(u => u.Kind == kind);
                var body = made.Visual.GetComponentInChildren<Figure>(); Assert.IsNotNull(body, kind + " has a body"); Assert.Greater(body.GetComponent<MeshFilter>().sharedMesh.vertexCount, 100, kind + " can be seen"); Assert.Greater(body.Bones.Length, 1, kind + " can move"); if (made is not Ship) Assert.IsTrue(game.Map.Nav.IsWalkable(made.transform.position), kind + " stands on free ground");
            }
        }

        [UnityTest]
        public IEnumerator CivilizationsAreDifferent()
        {
            yield return Settled(5, CivKind.Germans, CivKind.Greeks); var both = game.Players; CollectionAssert.IsEmpty(both[0].Civ.Landmarks.Intersect(both[1].Civ.Landmarks), "own landmarks"); Assert.AreEqual(8, both[0].Civ.Landmarks.Length); Assert.AreEqual(8, both[1].Civ.Landmarks.Length); CollectionAssert.AreNotEqual(both[0].Civ.Blessings, both[1].Civ.Blessings);
            foreach (var kind in Balance.BuildMenu.Append(BuildingKind.Hearth)) { var (a, b) = (Building.ModelOf(kind, both[0].Civ, Age.Landfall), Building.ModelOf(kind, both[1].Civ, Age.Landfall)); Assert.AreNotEqual(a, b); Assert.IsTrue(game.Assets.Has(a) && game.Assets.Has(b), $"{a} and {b} exist"); }
            foreach (UnitKind k in System.Enum.GetValues(typeof(UnitKind))) Assert.IsTrue(game.Assets.Has(both[0].Info(k).Model) && game.Assets.Has(both[1].Info(k).Model), "models for " + k); Assert.IsNotNull(game.WhyNot(Me, BuildingKind.Parthenon), "Germans cannot build the Parthenon");
            Assert.IsTrue(System.Enum.GetValues(typeof(Stat)).Cast<Stat>().Any(s => both[0].Of(s) != both[1].Of(s)), "different strengths");
        }

        [UnityTest]
        public IEnumerator EachMealTakesOneFoodAndTwoLitres()
        {
            yield return Settled(1, rich: false); for (int i = 0; i < 3; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Me.Recount(); Me.Stock.Consume(ResourceKind.Food, 1e6f); Me.Stock.Consume(ResourceKind.Water, 1e6f);
            int n = Me.People; Assert.AreEqual(3, n); Assert.AreEqual(n * Me.Of(Stat.MealFood), Me.MealNeed(ResourceKind.Food), .01f); Assert.AreEqual(2 * n, Me.MealNeed(ResourceKind.Water), .01f);
            Me.Stock.Add(ResourceKind.Food, n); Me.Stock.Add(ResourceKind.Water, 2 * n); Assert.AreEqual(1, Me.MealsLeft(ResourceKind.Water)); float normal = Me.WorkRate; Me.Tick(Me.NextMeal + .01f); Assert.AreEqual(n - Me.MealNeed(ResourceKind.Food), Me.Stock[ResourceKind.Food], .01f); Assert.AreEqual(0, Me.Stock[ResourceKind.Water], .01f); Assert.IsFalse(Me.Hungry || Me.Thirsty); Assert.AreEqual(30, Me.NextMeal, .1f, "every 30 seconds");
            Me.Tick(30); Assert.IsTrue(Me.Thirsty, "nothing to drink"); Assert.Less(Me.WorkRate, normal, "thirsty people work slower");
        }

        [UnityTest]
        public IEnumerator WorkplacesDoTheirJob()
        {
            yield return Settled(2); Calm(); Me.Reach(Age.Settlement); var fisher = Put(Me, BuildingKind.FisherHut, 24, true); var forester = Put(Me, BuildingKind.ForesterLodge, 24, true); var farm = Put(Me, BuildingKind.Farm, 24, true); int trees = forester.TreesAround; Run(60); Assert.Greater(forester.TreesAround, Mathf.Min(trees, 15), "the forester plants trees");
            var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); v.Gather(fisher.Source); Assert.IsTrue(Run(60, () => v.IsWorkingAt(fisher.Source)), "a villager fishes: " + v.Status); Assert.Greater(v.transform.position.y, 1.2f, "on the pier, not in the water"); var w = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); w.Gather(farm.Source); Assert.IsTrue(Run(60, () => w.IsWorkingAt(farm.Source)), "a villager farms: " + w.Status);
            float food = Me.Stock[ResourceKind.Food]; Run(29); Assert.Greater(Me.Stock[ResourceKind.Food], food, "both bring food");
            var gold = game.FindNode(Me, ResourceKind.Gold, Me.Home.Doorstep, 300); Assert.IsNotNull(gold, "gold on the island"); v.Gather(gold); float had = Me.Stock[ResourceKind.Gold]; Assert.IsTrue(Run(90, () => Me.Stock[ResourceKind.Gold] > had), "gold arrives: " + v.Status);
        }

        [UnityTest]
        public IEnumerator EveryPierLeadsHomeAndMerchantsTrade([Values(1, 2, 3)] int seed)
        {
            yield return Settled(seed); Calm(); Me.Reach(Age.Settlement); var workers = new List<(Villager v, Building hut)>(); for (int i = 0; i < 5; i++) { var hut = Put(Me, BuildingKind.FisherHut, 24 + i * 14, true); var v = Make<Villager>(Me, UnitKind.Villager, hut.Doorstep); v.Gather(hut.Source); workers.Add((v, hut)); }
            float food = Me.Stock[ResourceKind.Food]; Run(80); foreach (var (v, _) in workers) Assert.AreEqual(VillagerTask.Gathering, v.Task, $"keeps fishing: {v.Status} at {v.transform.position}"); Assert.Greater(Me.Stock[ResourceKind.Food], food + 100, "all bring fish"); foreach (var (v, _) in workers) { v.MoveTo(Me.Home.Doorstep); } Run(60); foreach (var (v, _) in workers) Assert.Less(Game.Flat(v.transform.position, Me.Home.Doorstep), 12, "walks off the pier");
            Assert.IsFalse(Me.Trade(0), "no merchants yet"); Put(Me, BuildingKind.Dock, 24, true); float gold = Me.Stock[ResourceKind.Gold], price = Me.PriceOf(0); Assert.IsTrue(Me.Trade(0)); Assert.AreEqual(gold + price, Me.Stock[ResourceKind.Gold], .01f); Assert.Less(Me.PriceOf(0), price, "the price falls"); Run(15); Assert.AreEqual(price, Me.PriceOf(0), "and recovers"); float wood = Me.Stock[ResourceKind.Wood]; Assert.IsTrue(Me.Trade(2)); Assert.AreEqual(wood + 100, Me.Stock[ResourceKind.Wood], .01f);
        }

        [UnityTest]
        public IEnumerator ShipPicksUpFlotsam()
        {
            yield return Load(4); Assert.Greater(game.Flotsam.Count, 6); var f = game.Flotsam.OrderBy(x => Game.Flat(x.transform.position, Me.Ship.transform.position)).First(); Assert.Less(Game.Flat(f.transform.position, Me.Ship.transform.position), 140, "something to find near the start");
            float before = Me.Stock[f.Kind]; int amount = f.Amount; var kind = f.Kind; Me.Ship.SailTo(f.transform.position); Assert.IsTrue(Run(60, () => !game.Flotsam.Contains(f)), "the ship reaches it"); Assert.GreaterOrEqual(Me.Stock[kind], before + amount); Assert.AreEqual(Me.Stock[kind], Me.Ship.Hold[kind], "it lies in the hold");
        }
    }
}
