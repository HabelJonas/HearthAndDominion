using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>The three winters: what they take, what they freeze, and what happens when the ice breaks.</summary>
    public sealed class WinterTests : MatchBase
    {
        readonly List<string> told = new();
        [SetUp] public void LetItSnow() { winters = true; told.Clear(); }
        /// <summary>So many seconds after the begin of a winter.</summary>
        static float In(int winter, float seconds) => Year.Begins(winter) + seconds;
        IEnumerator Begin(int seed, CivKind me = CivKind.Germans, bool rich = true) { yield return Settled(seed, me, CivKind.Greeks, rich); Calm(); game.Message += told.Add; }
        bool Told(string part) => told.Any(t => t.Contains(part));

        [Test]
        public void TheYearFollowsTheClock()
        {
            Assert.AreEqual(Season.Summer, default(Year).Season); Assert.AreEqual(0, default(Year).Winter); foreach (var (at, season, winter) in new[] { (0f, Season.Spring, 1), (200, Season.Summer, 1), (430, Season.Autumn, 1), (541, Season.Winter, 1), (721, Season.Spring, 2), (1000, Season.Summer, 2), (1150, Season.Autumn, 2), (1261, Season.Winter, 2), (1441, Season.Spring, 3), (1700, Season.Summer, 3), (1870, Season.Autumn, 3), (1981, Season.Winter, 3), (9999, Season.Winter, 3) })
            {
                var y = Year.At(at); Assert.AreEqual(season, y.Season, $"at {at}"); Assert.AreEqual(winter, y.Winter, $"at {at}"); Assert.AreEqual(at > 1980, y.Great); Assert.AreEqual(at > 1980, float.IsPositiveInfinity(y.Left));
            }
            Assert.AreEqual(540, Year.Begins(1)); Assert.AreEqual(1260, Year.Begins(2)); Assert.AreEqual(1980, Year.Begins(3)); Assert.AreEqual(120, Year.At(420).Left, .01f, "autumn counts down"); Assert.AreEqual(60, Year.At(1380).Left, .01f, "so does winter");
            var last = Year.At(0); for (float t = .1f; t < 2400; t += .1f)
            {
                var y = Year.At(t); foreach (var (name, was, now) in new[] { ("snow", last.Snow, y.Snow), ("leaves", last.Bare, y.Bare), ("ice", last.Ice / 700, y.Adrift >= 1 || y.Ice <= 0 && last.Adrift > .9f ? last.Ice / 700 : y.Ice / 700), ("thin", last.Thin, y.Thin <= 0 ? last.Thin : y.Thin) }) { Assert.That(now, Is.InRange(0f, 1.001f), $"{name} at {t}"); Assert.Less(Mathf.Abs(now - was), .02f, $"{name} jumps at {t:0.0}"); }
                if (y.Holds) Assert.IsTrue(y.Winter > 1 && y.IsWinter); if (y.Season == Season.Summer) Assert.AreEqual(0, y.Snow + y.Bare + y.Gold + y.Ice); last = y;
            }
            Assert.IsFalse(Year.At(In(1, 170)).Holds, "the first winter leaves the sea open"); Assert.IsTrue(Year.At(In(2, 60)).Holds); Assert.IsTrue(Year.At(In(3, 9000)).Holds); Assert.AreEqual(0, Year.At(In(3, 9000)).Thin, "the great winter does not end");
        }

        [UnityTest]
        public IEnumerator WithoutWintersNothingChanges()
        {
            winters = false; yield return Begin(3); Me.Reach(Age.Dominion); var farm = Put(Me, BuildingKind.Farm, 26, true); var house = Put(Me, BuildingKind.House, 26, true); foreach (float at in new[] { In(1, 60), In(2, 100), In(3, 500) }) { game.TurnTo(at); Run(1); Assert.IsFalse(game.Year.IsWinter); Assert.IsFalse(game.Map.Nav.Frozen); Assert.AreEqual(1, game.Flow(farm)); Assert.AreEqual(0, Me.MealNeed(ResourceKind.Wood)); }
            Assert.AreEqual(3, game.BlessingsOf(Me).Count()); Assert.IsNotNull(house.WhyNot(Upgrade.TiledStoves)); Assert.IsFalse(told.Any(t => t.Contains("winter") || t.Contains("Autumn")), string.Join(" | ", told));
        }

        /// <summary>Farmers cut wood while the field rests, and return to it. Those who build come when they are done, and whoever was sent away in summer stays away.</summary>
        [UnityTest]
        public IEnumerator FieldsRestAndFarmersComeBack()
        {
            yield return Begin(3, rich: false); foreach (var k in Balance.Gathered) Me.Stock.Add(k, 900); Me.Reach(Age.Settlement); var farm = Put(Me, BuildingKind.Farm, 26, true); var men = Enumerable.Range(0, 5).Select(_ => Make<Villager>(Me, UnitKind.Villager, farm.Doorstep)).ToList(); foreach (var v in men.Take(4)) Assert.IsTrue(v.Gather(farm.Source)); Run(12);
            Assert.AreEqual(4, farm.Source.Workers); float summer = farm.Source.Rate; game.TurnTo(In(1, -100)); Run(1); Assert.AreEqual(summer * Balance.HarvestTime, farm.Source.Rate, .001f, "autumn gives more"); Assert.IsTrue(Told("Autumn has come"));
            men[3].MoveTo(farm.Doorstep); game.TurnTo(In(1, -.5f)); Run(30); Assert.IsTrue(Told("The first snow falls") && Told("Your 3 farmers"), string.Join(" | ", told)); Assert.IsTrue(farm.Field.Rests); Assert.IsFalse(farm.Source.HasRoom); Assert.AreEqual(0, farm.Source.Workers); foreach (var v in men.Take(3)) { Assert.AreEqual(ResourceKind.Wood, v.GatheringKind, v.Status); Assert.AreSame(farm, v.Plot); } Assert.IsNull(men[3].Plot, "was sent away before");
            var stone = game.FindNode(Me, ResourceKind.Stone, farm.transform.position, 400); Assert.IsTrue(men[0].Gather(stone)); var house = Put(Me, BuildingKind.House, 26); men[1].Build(house); game.TurnTo(In(1, 179)); Assert.IsTrue(Run(120, () => farm.Source.Workers == 3), $"all three are back: {string.Join(", ", men.Select(v => v.Status))}"); Assert.IsTrue(Told("Your 3 farmers return")); Assert.IsTrue(house.Complete, "the house was finished first"); Assert.IsNull(men[3].GatheringKind);
            game.TurnTo(In(2, 0)); Run(30); Assert.AreEqual(ResourceKind.Stone, men[0].GatheringKind, "the same work as last winter"); Assert.IsFalse(men[4].Gather(farm.Source) && men[4].GatheringKind == ResourceKind.Food); Assert.AreSame(farm, men[4].Plot, "will come in spring"); game.TurnTo(In(3, 0)); Run(200); Assert.IsTrue(farm.Field.Rests, "the great winter stays"); Assert.IsFalse(men.Exists(v => v.GatheringKind == ResourceKind.Food && v.IsWorkingAt(farm.Source)));
        }

        [UnityTest]
        public IEnumerator EveryMealTakesFirewood()
        {
            yield return Begin(3); Me.Reach(Age.Dominion); foreach (int i in Enumerable.Range(0, 6)) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); int people = Me.People; Assert.AreEqual(0, Me.MealNeed(ResourceKind.Wood)); var spear = Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); people++;
            float had = Me.Stock[ResourceKind.Wood]; Run(31); Assert.AreEqual(had, Me.Stock[ResourceKind.Wood], .01f, "none in summer"); game.TurnTo(In(1, 20)); Assert.AreEqual(people * .5f, Me.MealNeed(ResourceKind.Wood), .01f); had = Me.Stock[ResourceKind.Wood]; Run(30); Assert.AreEqual(had - people * .5f, Me.Stock[ResourceKind.Wood], .01f); Assert.IsFalse(Me.Cold);
            game.TurnTo(In(2, 20)); Assert.AreEqual(people * .75f, Me.MealNeed(ResourceKind.Wood), .01f); Me.Learn(Upgrade.TiledStoves); Assert.AreEqual(people * .75f * .7f, Me.MealNeed(ResourceKind.Wood), .01f); Me.Stock.Consume(ResourceKind.Wood, 1e6f); float rate = Me.WorkRate; Run(31); Assert.IsTrue(Me.Cold); Assert.AreEqual(rate * Balance.NeedyWorkRate, Me.WorkRate, .001f); Assert.IsTrue(Told("Not enough firewood at this meal"), string.Join(" | ", told)); Assert.AreEqual(1, spear.Life, .001f, "nobody gets weaker yet");
            game.TurnTo(In(3, 5)); float early = Me.MealNeed(ResourceKind.Wood); game.TurnTo(In(3, 5 + Balance.ColdDoubles)); Assert.AreEqual(early * 2, Me.MealNeed(ResourceKind.Wood), .5f, "it gets harder all the time"); game.TurnTo(In(3, 5 + 3 * Balance.ColdDoubles)); Assert.AreEqual(early * 8, Me.MealNeed(ResourceKind.Wood), 1); Run(31); Assert.AreEqual(1 - Balance.Chill, spear.Life, .001f);
        }

        /// <summary>What the display at the top says about the coming winter is what the winter really takes.</summary>
        [UnityTest]
        public IEnumerator TheForecastIsRight([Values(1, 2, 3)] int winter)
        {
            yield return Begin(3); Me.Reach(Age.Dominion); for (int i = 0; i < 12; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); foreach (var v in Me.Villagers.ToList()) v.Stop(); Run(60, () => Me.NextMeal is > 8 and < 12); game.TurnTo(In(winter, -40)); var kinds = new[] { ResourceKind.Food, ResourceKind.Water, ResourceKind.Wood }; Assert.AreEqual(winter == 3 ? 10 : 6, game.MealsOfWinter(Me)); var said = kinds.Select(k => game.Takes(Me, k)).ToList(); Assert.AreEqual(0, game.Takes(Me, ResourceKind.Gold)); Assert.IsTrue(said.TrueForAll(n => n > 0));
            Run(40.2f); Assert.IsTrue(game.Year.IsWinter); Assert.AreEqual(winter == 3 ? 10 : 6, game.MealsOfWinter(Me)); var had = kinds.Select(k => Me.Stock[k]).ToList(); int meals = 0; float next = Me.NextMeal; Run(winter == 3 ? 300 : 179.4f, () => { if (Me.NextMeal > next) meals++; next = Me.NextMeal; return false; }); Assert.AreEqual(winter == 3 ? 10 : 6, meals); for (int i = 0; i < 3; i++) Assert.AreEqual(said[i], had[i] - Me.Stock[kinds[i]], said[i] * .04f + 1, kinds[i].ToString()); if (winter < 3) Assert.AreEqual(0, game.MealsOfWinter(Me)); yield return null;
        }

        /// <summary>Whoever has no firewood in the great winter loses the fire in the Hearth bit by bit. As soon as there is some again, it can be mended. In the end the last fire goes out, and the match is over.</summary>
        [UnityTest]
        public IEnumerator TheLastFireGoesOut()
        {
            yield return Begin(3); var men = Enumerable.Range(0, 11).Select(_ => Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep)).ToList(); var mark = Put(Me, Me.LandmarksFor(Age.Settlement).First(), 34, true); var house = Put(Me, BuildingKind.House, 26, true); Make<Villager>(Foe, UnitKind.Villager, Foe.Home.Doorstep); foreach (var k in Balance.Gathered) Foe.Stock.Add(k, 1e6f); void NoWood() => Me.Stock.Consume(ResourceKind.Wood, 1e6f);
            game.TurnTo(In(2, 20)); NoWood(); Run(61, () => { NoWood(); return false; }); Assert.IsTrue(Me.Cold); Assert.AreEqual(1, Me.Home.Life, .001f, "not before the great winter"); game.TurnTo(In(3, 100)); float next = Me.NextMeal; int cold = 0; bool Count() { NoWood(); if (Me.NextMeal > next) cold++; next = Me.NextMeal; return cold == 3; } Assert.IsTrue(Run(120, Count)); Assert.AreEqual(1 - 3 * Balance.FireFades, Me.Home.Life, .001f); Assert.AreEqual(1 - 3 * Balance.FireFades, mark.Life, .001f); Assert.AreEqual(1, house.Life, .001f); Assert.AreEqual(1, Foe.Home.Life, .001f, "they have enough"); Assert.IsTrue(Told("your fires burn down"), string.Join(" | ", told)); Assert.IsTrue(Me.Home.Fades);
            men[0].Build(Me.Home); Run(10, () => { NoWood(); return false; }); Assert.LessOrEqual(Me.Home.Life, 1 - 3 * Balance.FireFades + .001f, "nothing to light it with"); Me.Stock.Add(ResourceKind.Wood, 5000); Run(31); Assert.IsFalse(Me.Home.Fades); float low = Me.Home.Life; men[0].Build(Me.Home); Assert.IsTrue(Run(60, () => Me.Home.Life > low + .02f), "mended: " + men[0].Status); Assert.IsNull(game.Winner);
            Assert.IsTrue(Run(500, () => { NoWood(); return game.Winner != null; }), "the last fire goes out"); Assert.AreSame(Foe, game.Winner); Assert.IsFalse(Me.Home); Assert.IsTrue(Told("Your Hearth has almost gone out")); Assert.IsTrue(house.Here());
        }

        /// <summary>In a peaceful match the great winter stays bearable: nobody is forced to end it.</summary>
        [UnityTest]
        public IEnumerator PeacefulWintersStopGrowing() { yield return Begin(3); game.TurnTo(In(3, 10)); float first = game.Firewood; game.Setup.Difficulty = Difficulty.Peaceful; game.TurnTo(In(3, 3000)); Assert.AreEqual(Balance.MostPeaceful, game.Firewood); game.Setup.Difficulty = Difficulty.Normal; Assert.Greater(game.Firewood, first * 100); }

        /// <summary>A crate that has drifted into the ice belongs to whoever gets there first on foot. No ship can take it any more, and none is lost when the ice breaks.</summary>
        [UnityTest]
        public IEnumerator CratesInTheIce()
        {
            yield return Begin(3); game.Fog.Revealed = true; Assert.IsTrue(game.Map.Nav.Nearest(Me.Home.Doorstep, true, 200, out var sea)); foreach (var f in game.Flotsam.ToList()) { game.Flotsam.Remove(f); Object.Destroy(f.gameObject); } var crate = game.AddFlotsam(sea, ResourceKind.Gold, 40); game.TurnTo(In(3, 90)); Run(1); Assert.IsTrue(game.Map.Nav.IsIce(sea)); Assert.AreEqual(1, game.Flotsam.Count, "nobody is close"); var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); float had = Me.Stock[ResourceKind.Gold]; v.MoveTo(sea); Assert.IsTrue(Run(200, () => game.Flotsam.Count == 0), v.Status); Assert.AreEqual(had + 40, Me.Stock[ResourceKind.Gold], .01f); Assert.IsTrue(Told("Your people found 40 gold in the ice"), string.Join(" | ", told)); yield return null; Assert.IsFalse(crate);
        }

        /// <summary>Saint Martin and Persephone bring back the summer for a while.</summary>
        [UnityTest]
        public IEnumerator APrayerKeepsTheWinterAway([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Begin(3, civ); Me.Reach(Age.Stronghold); Put(Me, BuildingKind.Temple, 28, true); var farm = Put(Me, BuildingKind.Farm, 26, true); var well = Put(Me, BuildingKind.Well, 20, true); var v = Make<Villager>(Me, UnitKind.Villager, farm.Doorstep); Make<Villager>(Foe, UnitKind.Villager, Foe.Home.Doorstep); v.Gather(farm.Source); Run(2); var kind = game.BlessingsOf(Me).Single(b => Balance.Blessings[b].Winter); Assert.IsNotNull(game.WhyNot(Me, kind), "not in summer");
            game.TurnTo(In(2, 20)); Run(20); Assert.AreEqual(Balance.FrozenWell, game.Flow(well)); Assert.AreEqual(ResourceKind.Wood, v.GatheringKind); Assert.IsNull(game.WhyNot(Me, kind)); Assert.IsTrue(game.Cast(Me, kind, null)); Run(25); Assert.AreEqual(0, Me.MealNeed(ResourceKind.Wood)); Assert.AreEqual(1, game.Flow(well)); Assert.IsFalse(farm.Field.Rests); Assert.AreEqual(ResourceKind.Food, v.GatheringKind, "back in the field: " + v.Status); Assert.IsNotNull(game.WhyNot(Me, kind), "once is enough"); Assert.Greater(Foe.MealNeed(ResourceKind.Wood), 0, "only for those who prayed");
            Run(75); Assert.AreEqual(ResourceKind.Wood, v.GatheringKind, "winter again: " + v.Status); Assert.IsTrue(farm.Field.Rests);
            Me.Stock.Consume(ResourceKind.Faith, 1e6f); Me.Stock.Add(ResourceKind.Faith, 399); StringAssert.Contains("400", game.WhyNot(Me, kind), "twice as much the second time"); Me.Stock.Add(ResourceKind.Faith, 5); Assert.IsTrue(game.Cast(Me, kind, null)); Assert.Less(Me.Stock[ResourceKind.Faith], 6); Assert.AreEqual(800, game.FaithFor(Me, kind)); Assert.AreEqual(200, game.FaithFor(Foe, game.BlessingsOf(Foe).Single(b => Balance.Blessings[b].Winter))); var other = game.BlessingsOf(Me).First(); Assert.AreEqual(Balance.Blessings[other].Faith, game.FaithFor(Me, other), "all others cost the same as ever");
        }

        [UnityTest]
        public IEnumerator StovesSetHousesOnFire()
        {
            yield return Begin(3); Me.Reach(Age.Dominion); for (int i = 0; i < 8; i++) Put(Me, BuildingKind.House, 26, true); game.TurnTo(In(1, 5)); Assert.IsFalse(Run(170, () => Me.Buildings.Any(b => b.Burning)), "not in a mild winter"); game.TurnTo(In(3, 5)); Assert.IsTrue(Run(1500, () => Me.Buildings.Any(b => b.Burning)), "sooner or later"); Assert.IsTrue(Told("A stove has set a house on fire")); yield return null;
            Me.Learn(Upgrade.TiledStoves); foreach (var b in Me.Buildings.ToList()) while (b.Burning) b.Quench(); told.Clear(); Run(900); Assert.IsFalse(Told("A stove"), "tiled stoves are safe");
        }

        /// <summary>Two lands with nothing but a strait between them that freezes in the second winter.</summary>
        (Vector3 a, Vector3 b) Strait()
        {
            var nav = game.Map.Nav; var c = game.Map.Islands.Select(i => nav.Nearest(new Vector3(i.Center.x, 0, i.Center.y), false, 80, out var p) ? p : default).Where(p => p != default).ToList(); float clock = game.Clock; var apart = new List<(Vector3, Vector3)>(); foreach (var a in c) foreach (var b in c) if (!nav.SameRegion(a, b)) apart.Add((a, b));
            nav.Freeze(nav.Narrows); var hit = apart.Where(p => nav.SameRegion(p.Item1, p.Item2)).OrderBy(p => Game.Flat(p.Item1, p.Item2)).First(); nav.Thaw(); return hit;
        }
        static bool[] Ground(NavGrid nav, string layer) => (bool[])((bool[])Part(nav, layer, "Ground")).Clone(); static int[] Region(NavGrid nav, string layer) => (int[])((int[])Part(nav, layer, "Region")).Clone();
        static object Part(NavGrid nav, string layer, string field) { var l = typeof(NavGrid).GetField(layer, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(nav); return l.GetType().GetField(field).GetValue(l); }

        /// <summary>In the second winter one can walk to the neighbours. When the ice breaks, everything is as it was, except for those who were still on it.</summary>
        [UnityTest]
        public IEnumerator TheIceCarriesAndBreaks([Values(3, 7)] int seed, [Values(false, true)] bool four)
        {
            if (four) more = new[] { CivKind.Germans, CivKind.Greeks }; yield return Begin(seed); game.Fog.Revealed = true; var nav = game.Map.Nav; var (a, b) = Strait(); var state = (Ground(nav, "land"), Region(nav, "land"), Ground(nav, "sea"), Region(nav, "sea")); Assert.IsFalse(game.SameLand(a, b)); game.TurnTo(In(1, 90)); Run(1); Assert.IsFalse(nav.Frozen); game.TurnTo(In(2, 30)); Run(1); Assert.IsFalse(nav.Frozen, "still too thin"); game.TurnTo(In(2, 50)); Run(.2f); Assert.IsTrue(nav.Frozen); Assert.IsTrue(Told("The ice holds")); Assert.IsTrue(game.SameLand(a, b)); Assert.IsFalse(game.SameShore(a, b)); Assert.IsFalse(game.SameLand(a, new Vector3(0, 0, 0)) && nav.Reach > 600);
            var walker = Make<Soldier>(Me, UnitKind.Spearman, a); walker.MoveTo(b); bool wet = false; float low = 9; Assert.IsTrue(Run(240, () => { if (nav.IsIce(walker.transform.position)) { wet = true; low = Mathf.Min(low, walker.transform.position.y); } game.TurnTo(Mathf.Min(game.Clock, In(2, 120))); return Game.Flat(walker.transform.position, b) < 4; }), "walks over: " + walker.Status); Assert.IsTrue(wet, "over the ice"); Assert.Greater(low, 0, "and not through the water");
            // the middle of the strait, far from both shores
            var path = new List<Vector3>(); nav.FindPath(a, b, false, path); Vector3 deep = default, at = a; float far = 0; foreach (var p in path) { for (float t = 0; t <= 1; t += .02f) { var q = Vector3.Lerp(at, p, t); int i = (int)((q.z + IslandMap.Half) / NavGrid.Cell) * nav.Cells + (int)((q.x + IslandMap.Half) / NavGrid.Cell); if (nav.Offshore[i] > far) { far = nav.Offshore[i]; deep = q; } } at = p; } Assert.Greater(far, 25); Assert.Less(game.Map.HeightAt(deep), -1);
            var idle = Make<Soldier>(Me, UnitKind.Archer, deep); Assert.Greater(idle.transform.position.y, 0, "stands on the ice"); var monk = Make<Monk>(Me, UnitKind.Monk, deep + Vector3.forward * 3); var relic = game.Relics[0]; relic.transform.position = game.OnFloor(deep + Vector3.forward * 4); monk.Fetch(relic); Assert.IsTrue(Run(20, () => monk.Carrying == relic), monk.Status);
            game.TurnTo(In(2, 134.5f)); Run(2); Assert.IsTrue(Told("The ice is getting thin")); Run(20); Assert.IsTrue(game.SameShore(idle.transform.position, idle.transform.position) && nav.OnShore(idle.transform.position), "idle people leave the ice by themselves: " + idle.Status); Assert.IsTrue(nav.OnShore(monk.transform.position)); Run(17); var stays = Make<Soldier>(Me, UnitKind.Spearman, deep); var theirs = Make<Villager>(Foe, UnitKind.Villager, deep + Vector3.left * 3); if (four) for (int i = 2; i < 4; i++) Make<Villager>(game.Players[i], UnitKind.Villager, deep + Vector3.back * (i * 3)); monk.Stop(); monk.transform.position = game.OnFloor(deep + Vector3.right * 9); int mine = Me.Losses;
            Assert.IsTrue(Run(30, () => !nav.Frozen), "it breaks"); Run(.5f); Assert.IsFalse(stays.Here(), "gone"); Assert.IsFalse(monk.Here(), "monk"); Assert.IsFalse(theirs.Here(), "theirs"); Assert.IsTrue(idle.Here()); Assert.IsTrue(walker.Here()); Assert.IsTrue(Told("The ice has broken. 2 of your people drowned. " + (four ? "Your enemies lost 3" : "Your rival lost 1") + " in the cold water."), string.Join(" | ", told)); Assert.AreEqual(mine + 2, Me.Losses); Assert.IsNull(relic.Carrier); Assert.IsTrue(nav.OnLand(relic.transform.position), "the relic is washed ashore"); Assert.IsFalse(game.SameLand(a, b), "land again");
            CollectionAssert.AreEqual(state.Item1, Ground(nav, "land")); CollectionAssert.AreEqual(state.Item2, Region(nav, "land")); CollectionAssert.AreEqual(state.Item3, Ground(nav, "sea")); CollectionAssert.AreEqual(state.Item4, Region(nav, "sea"));
        }

        /// <summary>A house is built and torn down while the sea is frozen, and the ice does not suffer from it.</summary>
        [UnityTest]
        public IEnumerator BuildingAtTheFrozenShore()
        {
            yield return Begin(5); Me.Reach(Age.Stronghold); var nav = game.Map.Nav; game.TurnTo(In(3, 80)); Run(.2f); Assert.IsTrue(nav.Frozen); int Ice() => Ground(nav, "land").Count(g => g); int before = Ice(); var hut = Put(Me, BuildingKind.FisherHut, 24, true); var house = Put(Me, BuildingKind.House, 24, true); Assert.IsTrue(nav.IsIce(hut.transform.position + hut.transform.forward * 25) || nav.OnShore(hut.transform.position + hut.transform.forward * 25)); Assert.Greater(Ice(), before * .99f); Assert.IsFalse(game.CanPlace(Me, BuildingKind.Dock, hut.transform.position + hut.transform.right * 40, hut.transform.rotation, out var why)); Debug.Log("PLAYTEST dock: " + why);
            Assert.AreEqual(Balance.FrozenNets, game.Flow(hut)); var fisher = Make<Villager>(Me, UnitKind.Villager, hut.Doorstep); Assert.IsTrue(fisher.Gather(hut.Source)); float food = Me.Stock[ResourceKind.Food]; Assert.IsTrue(Run(90, () => fisher.Carrying > 3), "fishes through the ice: " + fisher.Status); game.Raze(house); Assert.IsTrue(nav.SameShore(hut.Doorstep, Me.Home.Doorstep)); yield return null;
        }

        /// <summary>Ships in the ice stay where they are. Their people climb down, others climb up, and enemies come on foot.</summary>
        [UnityTest]
        public IEnumerator ShipsAreStuck()
        {
            yield return Begin(1); Me.Reach(Age.Stronghold); game.Fog.Revealed = true; var nav = game.Map.Nav; var dock = Put(Me, BuildingKind.Dock, 24, true); Assert.IsTrue(dock.Train(UnitKind.Transport)); Assert.IsTrue(Run(120, () => Have(Me, UnitKind.Transport) == 1)); var ship = Me.Ships.First(s => s.Kind == UnitKind.Transport); var men = Enumerable.Range(0, 4).Select(_ => Make<Soldier>(Me, UnitKind.Spearman, dock.Doorstep)).ToList(); foreach (var m in men) { m.StepAboard(ship, ship.Deck, Vector3.zero); ship.Passengers.Add(m); }
            game.TurnTo(In(2, 60)); Run(.3f); Assert.IsTrue(ship.Stuck); var at = ship.transform.position; ship.MoveTo(Vector3.zero); Run(10); Assert.Less(Game.Flat(at, ship.transform.position), .5f, "does not move"); Assert.AreEqual("Stuck in the ice", ship.Status); Assert.IsNotNull(dock.WhyNot(UnitKind.Warship)); Assert.AreEqual("The harbour is frozen. No merchant gets through", Me.WhyNotTrade()); Assert.IsTrue(ship.Land(game.OnFloor(at + ship.transform.right * 20))); Assert.IsTrue(Run(30, () => ship.Passengers.Count == 0), ship.Status); Run(4); Assert.IsTrue(men.TrueForAll(m => m.Present && m.transform.position.y > 0), "they stand on the ice");
            foreach (var m in men) Assert.IsTrue(m.Board(ship)); Assert.IsTrue(Run(60, () => ship.Passengers.Count == 4), string.Join(", ", men.Select(m => m.Status))); var raider = Make<Soldier>(Foe, UnitKind.Champion, at + ship.transform.right * 12); Assert.IsTrue(game.CanFight(raider, ship), "swords reach a ship in the ice"); raider.Assault(ship); float life = ship.Life; Assert.IsTrue(Run(40, () => ship.Life < life), raider.Status); raider.Hurt(1e6f, null); Run(.3f);
            game.TurnTo(In(2, 179.5f)); Run(3); Assert.IsFalse(ship.Stuck); Assert.IsNull(dock.WhyNot(UnitKind.Warship)); ship.MoveTo(Vector3.zero); Run(12); Assert.Greater(Game.Flat(at, ship.transform.position), 12, "free again: " + ship.Status); Assert.AreEqual(4, ship.Passengers.Count);
        }

        /// <summary>The frozen sea has more than three hundred thousand places to stand on. Whoever is in a closed yard, or wants to get into one, must not search all of them: the game would stop for a moment every time.</summary>
        [UnityTest]
        public IEnumerator ClosedYardsAreFoundOutQuickly()
        {
            yield return Begin(4); Me.Reach(Age.Kingdom); game.TurnTo(In(3, 90)); Run(.2f); var nav = game.Map.Nav; var there = Foe.Home.Doorstep; var yard = Site(16, 28, 80); Ring(Me, BuildingKind.Wall, yard, 16); var corner = Site(6, 14, 60); Ring(Me, BuildingKind.Palisade, corner, 3); var way = new List<Vector3>();
            long Looks(string what, Vector3 from, Vector3 to, bool arrives) { long before = nav.Looked; Assert.IsTrue(nav.FindPath(from, to, false, way, null, .8f, Me.Index), what); Assert.AreEqual(arrives, nav.Arrives, what); long n = nav.Looked - before; Debug.Log($"PLAYTEST {what}: looked at {n} places, {Game.Flat(from, to):0} m"); return n; }
            Assert.Less(Looks("out of a closed yard", yard, there, false), 6000); Assert.Less(Game.Flat(way[^1], yard), 24, "as far as the wall"); Assert.Less(Looks("once more", yard, there, false), 600, "a dead end is remembered");
            Assert.Less(Looks("out of a tiny corner", corner, there, true), 60000); Assert.IsTrue(nav.Squeezes);
            for (int i = 0; i < 6; i++) { Assert.Less(Looks("into a closed yard", i == 0 ? there : yard + Quaternion.Euler(0, i * 71, 0) * Vector3.forward * 60, yard, false), i == 0 ? 60000 : 25000); Assert.That(Game.Flat(way[^1], yard), Is.InRange(14f, 32f), "as far as the wall from outside"); }
        }

        /// <summary>In the great winter an army walks from home to the rival, and nobody who looks for work by themselves gets the same idea.</summary>
        [UnityTest]
        public IEnumerator TheGreatWinterJoinsAllIslands([Values(3, 5)] int seed)
        {
            yield return Begin(seed); game.Fog.Revealed = true; Assert.IsFalse(game.SameLand(Me.Home.Doorstep, Foe.Home.Doorstep)); game.TurnTo(In(3, 80)); Run(.2f); Assert.IsTrue(Told("armies can walk anywhere")); Assert.IsTrue(game.SameLand(Me.Home.Doorstep, Foe.Home.Doorstep)); Assert.IsFalse(game.SameShore(Me.Home.Doorstep, Foe.Home.Doorstep)); Assert.IsTrue(game.Map.Starts.All(s => game.Map.Nav.IsIce(s)), "ice on the high seas");
            var men = Enumerable.Range(0, 6).Select(_ => Make<Soldier>(Me, UnitKind.Rider, Me.Home.Doorstep)).ToList(); foreach (var m in men) m.Assault(Foe.Home); var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); foreach (var k in Balance.Gathered) { var n = game.FindNode(Me, k, v.transform.position, 2000); if (n) Assert.IsTrue(game.SameShore(n.Position, v.transform.position), "own island: " + k); } float life = Foe.Home.Life;
            Assert.IsTrue(Run(400, () => Foe.Home.Life < life), "they get there: " + string.Join(", ", men.Select(m => m.Status))); Debug.Log($"PLAYTEST seed {seed}: {Game.Flat(Me.Home.transform.position, Foe.Home.transform.position):0} m in {game.Clock - In(3, 80):0} s"); yield return null;
        }
    }
}
