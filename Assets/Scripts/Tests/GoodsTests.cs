using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace HearthAndDominion.Tests
{
    /// <summary>Bread, ale, wine and cloth: how they are made, who gets them, and what they and everything else do to the mood of a people.</summary>
    public sealed class GoodsTests : MatchBase
    {
        readonly List<string> told = new();
        [SetUp] public void Trade() { goods = true; told.Clear(); }
        IEnumerator Begin(int seed, CivKind me = CivKind.Germans, bool rich = true) { yield return Settled(seed, me, me == CivKind.Germans ? CivKind.Greeks : CivKind.Germans, rich); Calm(); game.Message += told.Add; }
        bool Told(string part) => told.Any(t => t.Contains(part));
        List<Villager> Crew(int n, Vector3 at) => Enumerable.Range(0, n).Select(i => Make<Villager>(Me, UnitKind.Villager, at + new Vector3(i % 4, 0, i / 4))).ToList();
        void Beds(int people) { while (Me.Housing < people) Put(Me, BuildingKind.House, 26, true); }

        [UnityTest]
        public IEnumerator WithoutGoodsNothingChanges()
        {
            goods = false; yield return Begin(3); Me.Reach(Age.Dominion); Assert.AreEqual("There are no goods in this match", game.WhyNot(Me, BuildingKind.Bakery)); Assert.IsFalse(game.Offers(Upgrade.StoneOvens)); Assert.IsFalse(Me.Cares); Crew(30, Me.Home.Doorstep); Me.Stock.Consume(ResourceKind.Food, 1e6f); Run(200); Assert.AreEqual(1, Me.MoodRate); Assert.AreEqual(0, Me.GoodNeed(ResourceKind.Bread)); Assert.Greater(Me.VillagerCount, 25, "nobody leaves");
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement; yield return null; yield return null; Assert.AreEqual(DisplayStyle.None, root.Q("mood").resolvedStyle.display);
        }

        /// <summary>Everyone has a place in the yard, looks at what is made there, and the store gives what is needed for it, but never the last two meals.</summary>
        [UnityTest]
        public IEnumerator WorkshopsMakeGoods([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ, [Values(BuildingKind.Bakery, BuildingKind.Brewery, BuildingKind.Weaver)] BuildingKind kind)
        {
            yield return Begin(2, civ); Me.Reach(Age.Kingdom); var shop = Put(Me, kind, 26, true); var good = shop.Info.Makes.Value; var men = Crew(4, shop.Doorstep); Assert.AreEqual(3, shop.Source.Slots); foreach (var v in men.Take(3)) Assert.IsTrue(v.Gather(shop.Source)); Assert.IsTrue(Run(60, () => men.Take(3).All(v => v.IsWorkingAt(shop.Source))), string.Join(", ", men.Select(v => v.Status))); Run(.3f); Assert.AreEqual(3, shop.Source.Workers); Assert.IsFalse(shop.Source.HasRoom);
            var places = ShopPlaces.All[shop.Shape].Select(p => shop.transform.TransformPoint(p.stand)).ToList(); foreach (var p in places) Assert.AreEqual(1, men.Take(3).Count(v => Game.Flat(v.transform.position, p) < .9f), $"one at {p}: {string.Join(", ", men.Take(3).Select(v => v.transform.position))}"); foreach (var v in men.Take(3)) { var view = shop.WorkView(v.transform.position, 0) - v.transform.position; view.y = 0; Assert.Less(Vector3.Angle(v.transform.forward, view), 25, "looks at the work"); }
            var from = Balance.MadeFrom(good); float had = from is { } f0 ? Me.Stock[f0.Kind] : 0, eaten = 0, last = Me.NextMeal; float before = Me.Stock[good] + men.Sum(v => v.Carrying); float used = 0; Run(60, () => { if (Me.NextMeal > last) { used += Me.GoodNeed(good); if (from is { } f1) eaten += Me.MealNeed(f1.Kind); } last = Me.NextMeal; return false; }); float made = Me.Stock[good] + men.Sum(v => v.Carrying) + used - before; Debug.Log($"PLAYTEST {shop.Title}: three people make {made:0.0} {Balance.NameOf(good, Me.Civ)} in a minute"); Assert.Greater(made, good == ResourceKind.Cloth ? 25 : 45);
            if (from is { } f) { Assert.AreEqual(made * f.Each, had - Me.Stock[f.Kind] - eaten, 4, "from the store"); Me.Stock.Consume(f.Kind, 1e6f); Me.Stock.Add(f.Kind, Me.MealNeed(f.Kind) * 2); float now = men.Sum(v => v.Carrying) + Me.Stock[good]; used = 0; Assert.IsFalse(Me.Supplies(good)); Run(12, () => { if (Me.NextMeal > last) used += Me.GoodNeed(good); last = Me.NextMeal; return false; }); Assert.AreEqual(now, men.Sum(v => v.Carrying) + Me.Stock[good] + used, .6f, "leaves two meals"); Me.Stock.Add(f.Kind, 900); Run(20); Assert.Greater(men.Sum(v => v.Carrying) + Me.Stock[good] + used, now + 5, "and goes on"); }
        }

        [UnityTest]
        public IEnumerator OnlyHousesCloseToATavernAreServed()
        {
            yield return Begin(3); Me.Reach(Age.Kingdom); Crew(20, Me.Home.Doorstep); Assert.AreEqual(0, Me.Reached); Assert.AreEqual(0, Me.GoodNeed(ResourceKind.Drink)); Me.Stock.Add(ResourceKind.Drink, 1000); Run(31); Assert.AreEqual(0, Me.Served(ResourceKind.Drink), "no tavern"); Assert.AreEqual(1000, Me.Stock[ResourceKind.Drink]);
            var inn = Put(Me, BuildingKind.Tavern, 24, true); Assert.AreEqual(1, Me.Reached, .001f, "the Hearth is close"); int near = Me.Housing; Building far = null; for (int i = 0; i < 6 && !far; i++) { var h = Put(Me, BuildingKind.House, 58 + i * 6, true); if (Game.Flat(h.transform.position, inn.transform.position) > Balance.TavernRange) far = h; else near = Me.Housing; } Assert.IsNotNull(far); float part = (Me.Housing - 5f) / Me.Housing; Assert.AreEqual(part, Me.Reached, .001f); Run(31); Assert.AreEqual(part, Me.Served(ResourceKind.Drink), .01f); Assert.AreEqual(1000 - Me.People * Balance.PerMeal(ResourceKind.Drink) * part, Me.Stock[ResourceKind.Drink], .1f);
            float reach = Me.TavernReach; Me.Learn(Upgrade.Minstrels); Assert.AreEqual(reach + 15, Me.TavernReach); Assert.IsTrue(Me.Feelings().Any(f => f.Text.Contains("Music")));
        }

        [UnityTest]
        public IEnumerator MoodFollowsItsReasons()
        {
            winters = true; yield return Begin(3); Assert.AreEqual(Balance.PlainMood, Me.Spirits, 1); Crew(18, Me.Home.Doorstep); Beds(40); Me.Reach(Age.Kingdom); Run(31); float plain = Me.Leaning; Assert.Less(plain, Balance.PlainMood, "bread and ale are missed"); float mood = Me.Spirits; Run(10); Assert.AreEqual(Mathf.Max(mood - 5, Me.Leaning), Me.Spirits, .6f, "it moves slowly");
            for (int i = 0; i < 8 && Me.Reached < .95f; i++) Put(Me, BuildingKind.Tavern, 24 + i * 9, true); foreach (var k in Balance.Goods) Me.Stock.Add(k, 5000); Run(32); foreach (var k in Balance.Goods) Assert.Greater(Me.Served(k), .9f, k.ToString()); Assert.Greater(Me.Leaning, 80); Assert.AreEqual(Me.Leaning, Mathf.Clamp(Me.Feelings().Sum(f => f.Points), 0, 100), 1); Assert.IsTrue(Run(120, () => Me.Spirits >= Balance.Joy)); Run(2); Assert.IsTrue(Told("Your people are happy")); Assert.IsTrue(Run(60, () => Me.Spirits >= 80), $"mood {Me.Spirits}"); Assert.Greater(Me.MoodRate, 1.03f); float rate = Me.WorkRate / Me.MoodRate;
            game.TurnTo(Year.Begins(2) + 20); Assert.AreEqual(Me.People * .75f * (1 - Balance.WarmClothes), Me.MealNeed(ResourceKind.Wood), .3f, "warm clothes save firewood"); Assert.IsTrue(Me.Feelings().Any(f => f.Text.Contains("in warm clothes") && f.Points == -4)); game.TurnTo(200);
            foreach (var k in Balance.Goods) Me.Stock.Consume(k, 1e6f); Me.Stock.Consume(ResourceKind.Food, 1e6f); var man = Me.Villagers.First(); float grief = Me.Grief; game.Died(man, null); Run(.2f); Assert.AreEqual(grief + Balance.DeathHurts, Me.Grief, .1f); Assert.IsTrue(Run(150, () => Me.Spirits < Balance.Fine)); Run(1.5f); Assert.IsTrue(Told("unhappy")); Assert.IsTrue(Run(120, () => Me.Spirits < 25)); Assert.Less(Me.MoodRate, .92f); Assert.AreEqual(rate * Me.MoodRate * Balance.NeedyWorkRate, Me.WorkRate, .01f);
        }

        /// <summary>Newcomers land on the beach and walk to the Hearth as long as there are beds. Whoever is unhappy goes the same way, but a few always stay.</summary>
        [UnityTest]
        public IEnumerator PeopleComeAndGo([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Begin(civ == CivKind.Germans ? 2 : 5, civ); Me.Reach(Age.Kingdom); Crew(10, Me.Home.Doorstep); Beds(18); Put(Me, BuildingKind.Tavern, 24, true); foreach (var k in Balance.Goods) Me.Stock.Add(k, 5000); int first = Me.VillagerCount, room = Me.Housing - Me.People; var here = new HashSet<Entity>(Me.Entities); Assert.IsTrue(Run(260, () => Me.VillagerCount > first), $"mood {Me.Spirits}"); var guest = Me.Villagers.First(v => !here.Contains(v)); Assert.Greater(Game.Flat(guest.transform.position, Me.Home.transform.position), 15, "arrives at the shore"); Assert.IsTrue(Told("Newcomers"));
            var at = guest.transform.position; Run(8); Assert.Greater(Game.Flat(guest.transform.position, at), 4, "walks " + guest.Status); Assert.IsTrue(Run(room * 50 + 60, () => Me.People >= Me.Housing)); int full = Me.People; Run(120); Assert.AreEqual(full, Me.People, "not without a bed");
            int losses = Me.Losses; foreach (var k in Balance.Goods) Me.Stock.Consume(k, 1e6f); Assert.IsTrue(Run(900, () => { Me.Stock.Consume(ResourceKind.Food, 1e6f); Me.Stock.Consume(ResourceKind.Water, 1e6f); return Me.VillagerCount <= Balance.Loyal; }), $"{Me.VillagerCount} left, mood {Me.Spirits:0}"); Assert.IsTrue(Told("leaves")); int stay = Me.VillagerCount; for (int i = 0; i < 100; i++) { Me.Stock.Consume(ResourceKind.Food, 1e6f); Run(1); } Assert.AreEqual(stay, Me.VillagerCount, "a few stay"); Assert.AreEqual(losses, Me.Losses, "nobody died");
        }

        [UnityTest]
        public IEnumerator GoodsAndMoodAreSaved()
        {
            yield return Begin(3); Me.Reach(Age.Kingdom); Put(Me, BuildingKind.Tavern, 24, true); var shop = Put(Me, BuildingKind.Bakery, 26, true); var man = Crew(1, shop.Doorstep)[0]; man.Gather(shop.Source); Me.Stock.Add(ResourceKind.Drink, 500); Me.Stock.Add(ResourceKind.Cloth, 70); Run(70); float mood = Me.Spirits; var had = Balance.Goods.Select(k => Me.Stock[k]).ToArray(); var parts = Balance.Goods.Select(k => Me.Served(k)).ToArray(); var place = man.transform.position; var data = game.Save();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Resume(data); Assert.IsTrue(Me.Cares); Assert.AreEqual(mood, Me.Spirits, .01f); for (int i = 0; i < 3; i++) { Assert.AreEqual(had[i], Me.Stock[Balance.Goods[i]], .01f); Assert.AreEqual(parts[i], Me.Served(Balance.Goods[i]), .001f); } Run(25); Assert.Greater(Me.Stock[ResourceKind.Bread] + Me.Villagers.Sum(v => v.Carrying), had[0], "the baker goes on"); Assert.IsTrue(Run(40, () => Me.Villagers.Any(v => Game.Flat(v.transform.position, place) < 1.5f)), "in the same place"); yield return null; Assert.AreEqual(0, Object.FindObjectsByType<Flock>(FindObjectsSortMode.None).Length); Put(Me, BuildingKind.Weaver, 26, true); yield return null; Assert.AreEqual(1, Object.FindObjectsByType<Flock>(FindObjectsSortMode.None).Length);
        }

        /// <summary>Two computers play until the Kingdom Age: they build everything that goods need, keep it going, and nobody leaves them.</summary>
        [UnityTest]
        public IEnumerator ComputersKeepTheirPeopleHappy()
        {
            winters = true; yield return Load(4, true, CivKind.Germans, CivKind.Greeks, Difficulty.Hard); var best = new float[2, 3]; var mood = new float[2]; int n = 0; while (game.Clock < 60 * 21 && game.Winner == null) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; if (game.Clock < 60 * 12) continue; n++; foreach (var p in game.Players) { mood[p.Index] += p.Spirits; foreach (var k in Balance.Goods) best[p.Index, k - ResourceKind.Bread] = Mathf.Max(best[p.Index, k - ResourceKind.Bread], p.Served(k)); } }
            foreach (var p in game.Players) { Debug.Log($"PLAYTEST {p.Name} ({p.Civ.Name}, {p.Age}): {p.People} people, mood {p.Spirits:0}, {mood[p.Index] / n:0} on average, bread {best[p.Index, 0]:P0}, drinks {best[p.Index, 1]:P0}, cloth {best[p.Index, 2]:P0}, shops {string.Join(" ", p.Buildings.Where(b => Balance.ForGoods(b.Kind)).Select(b => b.Kind))}"); Assert.IsTrue(p.HasComplete(BuildingKind.Bakery), p.Name + " bakes"); Assert.Greater(best[p.Index, 0], .6f); if (p.Age >= Age.Stronghold) { Assert.IsTrue(p.HasComplete(BuildingKind.Tavern) || p.HasComplete(BuildingKind.Brewery), p.Name + " brews"); } Assert.Greater(mood[p.Index] / n, 45); }
        }
    }
}
