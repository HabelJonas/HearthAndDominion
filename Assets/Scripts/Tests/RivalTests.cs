using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace HearthAndDominion.Tests
{
    /// <summary>Up to four peoples in one match, alone or as allies.</summary>
    public sealed class RivalTests : MatchBase
    {
        static readonly CivKind[] Two = { CivKind.Germans, CivKind.Greeks };
        Player Third => game.Players[2]; Player Fourth => game.Players[3];

        [Test]
        public void EveryoneStartsFarApart([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            Leave(); var two = new IslandMap(seed); var four = new IslandMap(seed, 4); Assert.AreEqual(two.Starts[0], four.Starts[0]); Assert.AreEqual(two.Starts[1], four.Starts[1], "the old maps stay as they are"); Assert.AreEqual(two.HeightAt(new Vector3(120, 0, -240)), four.HeightAt(new Vector3(120, 0, -240)));
            for (int i = 0; i < 4; i++) { Assert.Less(four.HeightAt(four.Starts[i]), 0, "at sea"); Assert.IsTrue(four.Nav.Connected(four.Starts[i], four.Starts[0], true)); for (int k = 0; k < i; k++) Assert.Greater(Vector3.Distance(four.Starts[i], four.Starts[k]), 300, $"{k} and {i}"); }
            Assert.GreaterOrEqual(four.Islands.Count(i => four.HearthSites(i).Count > 0), 4, "an island for everybody");
        }

        [Test]
        public void PeoplesCanBeChosen()
        {
            var n = new MatchSetup(); Assert.AreEqual(2, n.Peoples); Assert.AreEqual(1, n.Enemies); Assert.IsFalse(n.Allied(0, 1)); n.Put(2, CivKind.Greeks); n.Put(3, CivKind.Germans); Assert.AreEqual(4, n.Peoples); Assert.AreEqual(3, n.Enemies); Assert.IsFalse(n.Allied(2, 3)); n.Leagued = true; Assert.IsTrue(n.Allied(2, 3) && n.Allied(1, 2)); n.Join(3, true); Assert.IsTrue(n.Allied(0, 3)); Assert.IsFalse(n.Allied(1, 3)); Assert.AreEqual(2, n.Enemies);
            n.Put(2, null); Assert.AreEqual(3, n.Peoples); Assert.AreEqual(CivKind.Germans, n.CivOf(2), "the last one moves up"); Assert.IsTrue(n.Allied(0, 2), "and stays an ally"); Assert.AreEqual(1, n.Enemies); n.Put(2, null); Assert.AreEqual(2, n.Peoples); Assert.AreEqual(0, n.Friends); n.Put(2, CivKind.Greeks); Assert.IsFalse(n.Allied(0, 2), "a new one is an enemy first");
            n.Put(3, CivKind.Greeks); n.Join(1, true); n.Versus = true; var w = new Wire(); n.Write(w); var back = MatchSetup.Read(new Wire(w.ToArray())); Assert.AreEqual(4, back.Peoples); Assert.IsTrue(back.Versus && back.Leagued && back.Allied(0, 1) && !back.Allied(0, 2)); Assert.AreEqual(CivKind.Greeks, back.CivOf(3)); var copy = n.Copy(); copy.Put(3, null); Assert.AreEqual(4, n.Peoples, "a copy is a copy");
        }

        /// <summary>You and the third people stand together against the second and the fourth, who fight each other as well.</summary>
        IEnumerator Friends(int seed) { more = Two; friends = 1 << 2; yield return Settled(seed); Calm(); foreach (var p in game.Players) p.Reach(Age.Kingdom); }

        [UnityTest]
        public IEnumerator AlliesStandTogether()
        {
            yield return Friends(3); Assert.IsTrue(Me.Allied(Third) && Third.Allied(Me) && !Me.Allied(Foe) && !Foe.Allied(Fourth) && !Me.Allied(game.Wild)); Run(.5f); Assert.IsTrue(game.Fog.IsVisible(Third.Home.transform.position), "allies show each other what they see"); Assert.IsFalse(game.Fog.IsVisible(Foe.Home.transform.position)); Assert.IsTrue(Third.Home.Shown);
            var at = Field(Me, 14, 45); var mine = Enumerable.Range(0, 3).Select(i => At<Soldier>(Me, UnitKind.Spearman, at + new Vector3(i * 2, 0, 0))).ToList(); var theirs = Enumerable.Range(0, 3).Select(i => At<Soldier>(Third, UnitKind.Archer, at + new Vector3(i * 2, 0, 4))).ToList(); mine[0].AttackMove(theirs[0].transform.position); mine[1].Assault(theirs[1]); mine[2].Give(new Errand { Deed = Deed.Attack, Who = theirs[2], At = theirs[2].transform.position, Text = "" }, false); var tower = Put(Me, BuildingKind.Lookout, 24, true); tower.Make(Upgrade.ArrowSlits); Run(30);
            Assert.IsTrue(mine.Concat(theirs).All(s => s.Here() && s.Life > .999f), "nobody hurts an ally: " + string.Join(", ", mine.Concat(theirs).Select(s => $"{s.Life:0.00} {s.Status}"))); Assert.IsFalse(game.CanFight(mine[0], theirs[0])); var guest = At<Soldier>(Third, UnitKind.Spearman, tower.transform.position + tower.transform.forward * 9); Run(12); Assert.AreEqual(1, guest.Life, "towers do not shoot at allies");
            var monk = At<Monk>(Me, UnitKind.Monk, at + new Vector3(0, 0, 8)); Assert.IsFalse(monk.Convert(theirs[0])); theirs[0].Hurt(theirs[0].MaxHealth * .5f, null); float hurt = theirs[0].Life; Assert.IsTrue(Run(30, () => theirs[0].Life > hurt + .2f), "monks look after allies as well: " + monk.Status);
            // both help against a common enemy, and two enemies do not spare each other
            var raider = At<Soldier>(Foe, UnitKind.Champion, at + new Vector3(3, 0, 12)); float whole = raider.Health; Assert.IsTrue(Run(40, () => !raider.Here()), $"both fall upon the enemy, {raider.Health:0} of {whole:0} left"); var far = Field(Foe, 12, 45); var one = At<Soldier>(Foe, UnitKind.Spearman, far); var two = At<Soldier>(Fourth, UnitKind.Spearman, far + new Vector3(4, 0, 0)); Assert.IsTrue(Run(60, () => !one.Here() || !two.Here()), "enemies who are not in league fight each other");
        }

        [UnityTest]
        public IEnumerator GatesOpenForAllies()
        {
            yield return Friends(3); var at = Site(15, 30, 60); var ring = Ring(Me, BuildingKind.Palisade, at, 15); var gate = game.PlaceGate(Me, BuildingKind.PalisadeGate, at + new Vector3(15, 0, 2), Quaternion.identity); Finish(new[] { gate }); var way = new List<Vector3>(); var nav = game.Map.Nav; var outside = at + new Vector3(28, 0, 0);
            bool Gets(Player p) => nav.FindPath(outside, at, false, way, null, .8f, p.Index) && nav.Arrives; Assert.IsTrue(Gets(Me)); Assert.IsTrue(Gets(Third), "the gate opens for allies"); Assert.IsFalse(Gets(Foe)); Assert.IsFalse(Gets(Fourth)); var guest = At<Soldier>(Third, UnitKind.Spearman, outside); guest.MoveTo(at); Assert.IsTrue(Run(40, () => Game.Flat(guest.transform.position, at) < 6), guest.Status); var enemy = At<Soldier>(Foe, UnitKind.Spearman, outside); Assert.AreEqual(1, gate.Life); game.Died(enemy, null); Run(1);
        }

        /// <summary>A beaten people disappears, and the war goes on until everyone who is left stands together, or no person is left in it.</summary>
        [UnityTest]
        public IEnumerator TheMatchGoesOnUntilOneSideIsLeft([Values("alone", "with an ally", "beaten alone", "beaten with an ally")] string how)
        {
            bool ally = how.EndsWith("an ally"), lose = how.StartsWith("beaten"); if (ally) yield return Friends(5); else { more = Two; yield return Settled(5); Calm(); } var hud = Object.FindAnyObjectByType<Hud>(); IEnumerator Fall(Player p) { p.Hearth.Hurt(1e9f, null); Run(3); yield return null; Assert.IsTrue(p.Defeated, p.Name); }
            if (!lose)
            {
                Make<Soldier>(Foe, UnitKind.Spearman, Foe.Home.Doorstep); Put(Foe, BuildingKind.House, 24, true); yield return Fall(Foe); Assert.IsNull(game.Winner, "two are left"); Assert.AreEqual(0, Foe.Entities.Count, "nothing of them is left"); Assert.IsFalse(hud.Blocking); Run(30); if (!ally) { yield return Fall(Third); Assert.IsNull(game.Winner); }
                yield return Fall(Fourth); Assert.AreSame(Me, game.Winner); Assert.IsTrue(game.Won); Assert.IsTrue(hud.Blocking, "the end screen shows"); Assert.IsTrue(Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Query<Label>().ToList().Exists(l => l.text == "Victory"));
            }
            else if (!ally) { yield return Fall(Me); Assert.IsNotNull(game.Winner, "nobody plays any more"); Assert.IsFalse(game.Won); Assert.IsTrue(hud.Blocking); }
            else { yield return Fall(Me); Assert.IsNull(game.Winner, "the ally fights on"); Assert.IsFalse(hud.Blocking); Run(20); yield return null; yield return Fall(Third); Assert.IsNotNull(game.Winner); Assert.IsFalse(game.Won); Assert.IsTrue(hud.Blocking); }
            Run(5); yield return null;
        }

        [UnityTest]
        public IEnumerator AlliesCanShareGoods()
        {
            yield return Friends(3); var news = new List<string>(); game.Message += news.Add; float mine = Me.Stock[ResourceKind.Wood], hers = Third.Stock[ResourceKind.Wood]; game.Orders.Gift(Third, ResourceKind.Wood); Assert.AreEqual(mine - 100, Me.Stock[ResourceKind.Wood], .01f); Assert.AreEqual(hers + 100, Third.Stock[ResourceKind.Wood], .01f); Assert.IsTrue(news.Exists(n => n.Contains("100 wood")), string.Join(" | ", news));
            float foes = Foe.Stock[ResourceKind.Gold]; Assert.IsFalse(game.Gift(Me, Foe, ResourceKind.Gold)); Assert.IsFalse(game.Gift(Me, Me, ResourceKind.Gold)); Assert.IsFalse(game.Gift(Me, Third, ResourceKind.Faith)); Me.Stock.Consume(ResourceKind.Gold, 1e6f); Assert.IsFalse(game.Gift(Me, Third, ResourceKind.Gold)); Assert.AreEqual(foes, Foe.Stock[ResourceKind.Gold]);
            // the order of a friend is checked in the same way
            void Obey(Player from, int to, ResourceKind k) { var w = new Wire(); w.Byte(15); w.Byte(to); w.Byte((int)k); game.Orders.Obey(from, new Wire(w.ToArray())); } float gold = Third.Stock[ResourceKind.Gold]; Obey(Third, 0, ResourceKind.Gold); Assert.AreEqual(100, Me.Stock[ResourceKind.Gold], .01f); Obey(Third, 1, ResourceKind.Gold); Obey(Third, 9, ResourceKind.Gold); Assert.AreEqual(gold - 100, Third.Stock[ResourceKind.Gold], .01f); game.Message -= news.Add;
            // the list on the left
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement; Object.FindAnyObjectByType<Hud>().Refresh(); yield return null; var lines = root.Query(className: "people-line").ToList(); Assert.AreEqual(4, lines.Count); Assert.AreEqual(4, lines[2].Query<Button>().ToList().Count(b => b.worldBound.width > 0), "gifts for the ally"); Assert.AreEqual(0, lines[1].Query<Button>().ToList().Count); Assert.IsTrue(lines[2].Query<Label>().ToList().Exists(l => l.text.StartsWith("Ally")));
        }

        /// <summary>Everybody's people, stores and troops are written down, and what was written is still there after loading.</summary>
        [UnityTest]
        public IEnumerator TheMatchIsWrittenDown()
        {
            yield return Friends(5); var before = Me.Past.Folk.Count; Assert.Greater(before, 0); for (int i = 0; i < 6; i++) Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); Run(Chronicle.Every * 2 + 1); var past = Me.Past; Assert.That(past.Folk.Count, Is.InRange(before + 2, before + 3)); Assert.AreEqual(past.Folk.Count, past.Stores.Count); Assert.AreEqual(past.Folk.Count, past.Troops.Count); Assert.AreEqual(6, past.Troops[^1]); Assert.AreEqual(Me.People, past.Folk[^1]); Assert.Greater(past.Stores[^1], 0); Assert.AreEqual(6, past.At(past.Troops, game.Clock), .01f);
            Me.Reach(Age.Dominion); Run(2); Assert.AreEqual((int)Me.Age + 1, past.Ages.Count); Assert.AreEqual(game.Clock, past.Ages[^1], 2.1f); int entries = Fourth.Past.Folk.Count; Fourth.Hearth.Hurt(1e9f, null); Run(3); Assert.IsTrue(Fourth.Defeated); Assert.AreEqual(game.Clock, Fourth.Past.Fell, 3); Assert.AreEqual(0, Fourth.Past.Folk[^1]); Run(40); Assert.AreEqual(0, Fourth.Past.At(Fourth.Past.Folk, game.Clock)); Assert.LessOrEqual(Fourth.Past.Folk.Count, entries + 2);
            var folk = past.Folk.ToList(); var data = game.Save(); yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Resume(data); yield return null; CollectionAssert.AreEqual(folk, Me.Past.Folk); Run(20); Assert.Greater(Me.Past.Folk.Count, folk.Count);
        }

        /// <summary>The founding ship may still lie before the shore when the last fire goes out. It cannot light another one in the moment before the end.</summary>
        [UnityTest]
        public IEnumerator TheLastFireStaysOut()
        {
            more = Two; yield return Settled(5); Calm(); Assert.IsTrue(game.Map.TryHearthSite(Fourth.Home.transform.position, out var site)); Fourth.Stock.Add(ResourceKind.Wood, 2000); Fourth.Stock.Add(ResourceKind.Stone, 2000); Run(2); Assert.IsTrue(Fourth.Founded); Fourth.Hearth.Hurt(1e9f, null); Assert.IsFalse(Fourth.Home); Assert.IsNull(game.FoundHearth(Fourth, site)); Run(2); Assert.IsTrue(Fourth.Defeated);
        }

        /// <summary>The rival levels no ground on the slope before its own Hearth, so its people find home on these steep shores too, and nothing is torn down to let them out.</summary>
        [UnityTest]
        public IEnumerator TheDoorstepStaysOpen([Values(4, 5)] int seed)
        {
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; var s = new MatchSetup { Broad = seed == 4, Seed = seed, Human = CivKind.Greeks, Rival = CivKind.Germans, Size = MapSize.Large, Isles = seed == 4 ? Isles.Many : Isles.Few, Goods = true, Winters = true, ComputerControlsHuman = true, Difficulty = Difficulty.Hard }; s.Put(2, CivKind.Germans); s.Put(3, CivKind.Greeks); game.Begin(s);
            var way = new List<Vector3>(); while (game.Clock < 240) { Run(30); yield return null; } foreach (var p in game.Players) { Assert.IsTrue(p.Home, p.Name); Assert.IsTrue(p.Villagers.Where(v => v.Present && game.SameShore(v.transform.position, p.Home.Doorstep)).All(v => game.Map.Nav.FindPath(v.transform.position, p.Home.Doorstep, false, way, null, .8f, p.Index) && game.Map.Nav.Arrives), p.Name + " gets home"); } Assert.AreEqual(0, game.Computers.Sum(c => c.Rescues), "openings");
        }

        /// <summary>A match from before there could be more than two peoples does not know anything about others.</summary>
        [UnityTest]
        public IEnumerator OldMatchesHaveTwoPeoples()
        {
            yield return Settled(5); game.Setup.More = null; var data = game.Save(); yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Resume(data); yield return null; Assert.AreEqual(2, game.Players.Count); Assert.IsFalse(Me.Allied(Foe)); Assert.AreEqual(2, game.Setup.Copy().Peoples); Run(5);
        }

        [UnityTest]
        public IEnumerator FourPeoplesAreSaved()
        {
            goods = winters = true; yield return Friends(5); var hut = Put(Fourth, BuildingKind.House, 24, true); Make<Soldier>(Third, UnitKind.Spearman, Third.Home.Doorstep); Run(5); string State() => string.Join(" | ", game.Players.Append(game.Wild).Select(p => $"{p.Index} {p.Name} {p.Civ?.Name} {p.Color} {p.Defeated} {string.Join(",", p.Entities.Select(e => e.Id).OrderBy(i => i))} {string.Join("", game.Players.Select(o => p.Allied(o) ? 1 : 0))}")) + $" {game.Computers.Count}"; string before = State(); int id = hut.Id; var data = game.Save();
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Resume(data); yield return null; Assert.AreEqual(before, State()); Assert.AreSame(Fourth, game.Find(id).Owner); Run(5); Assert.IsFalse(game.CanFight(Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep), Third.Soldiers.First()));
        }
    }

    /// <summary>Four computers against each other, and two against two.</summary>
    public sealed class RivalLongTests : MatchBase
    {
        [UnityTest, Timeout(170000)]
        public IEnumerator FourComputersFightItOut([Values(1, 2)] int seed, [Values(false, true)] bool pairs)
        {
            goods = winters = true; more = seed == 1 ? new[] { CivKind.Germans, CivKind.Greeks } : new[] { CivKind.Greeks, CivKind.Greeks }; if (pairs) { friends = 1 << 2; leagued = true; } yield return Load(seed, true, CivKind.Greeks, CivKind.Germans, Difficulty.Hard); Assert.AreEqual(4, game.Computers.Count); game.Fog.Revealed = true; var watch = System.Diagnostics.Stopwatch.StartNew(); float slowest = 0; string slowAt = ""; var fell = new List<string>(); var ages = new List<string>[] { new(), new(), new(), new() }; var last = new[] { -1, -1, -1, -1 };
            for (int step = 0; step < 360 && game.Winner == null && watch.Elapsed.TotalSeconds < 140; step++)
            {
                float began = (float)watch.Elapsed.TotalSeconds; Run(10); float took = (float)watch.Elapsed.TotalSeconds - began; if (took > slowest) { slowest = took; slowAt = $"{took * 100:0} ms for every second at min {game.Clock / 60:0.0} with {game.Players.Sum(p => p.Entities.Count)} people and buildings"; }
                foreach (var p in game.Players) { int now = p.Home && p.Home.Complete ? (int)p.Age : -1; if (now > last[p.Index]) { last[p.Index] = now; ages[p.Index].Add($"{Balance.Roman((Age)now)} {game.Clock / 60:0}"); } if (p.Defeated && !fell.Exists(f => f.StartsWith(p.Name + " "))) fell.Add($"{p.Name} at {game.Clock / 60:0}"); }
                if (step % 60 == 59) foreach (var p in game.Players) if (!p.Defeated) Debug.Log($"PLAYTEST four {seed} {pairs} min {game.Clock / 60:00} {p.Name}: {p.Age}, {p.VillagerCount} workers {p.Villagers.Count(v => v.IsIdle)} idle, {p.Soldiers.Count()} troops {p.Soldiers.Count(s => s.Present && p.Home && !game.SameLand(s.transform.position, p.Home.Doorstep))} abroad, {p.Ships.Count()} ships, {p.Buildings.Count()} buildings, mood {p.Spirits:0}, lost {p.Losses} beat {p.Defeats}, {game.Computers.First(c => c.Me == p).Landings} landings, {game.Computers.First(c => c.Me == p).Mood}"); yield return null;
            }
            Debug.Log($"PLAYTEST four {seed} {pairs} END {game.Clock / 60:0} min in {watch.Elapsed.TotalSeconds:0} s, winner {(game.Winner == null ? "none" : game.Winner.Name)}, fell: {string.Join(", ", fell)} | {string.Join(" | ", ages.Select((a, i) => game.Players[i].Name + " " + string.Join(", ", a)))} | landings {string.Join("/", game.Computers.Select(c => c.Landings))} | slowest: {slowAt}");
            Assert.AreEqual(4, game.Players.Where(p => p.Founded).Select(p => p.Index).Distinct().Count(), "everybody finds a home"); foreach (var p in game.Players) Assert.GreaterOrEqual(last[p.Index], p.Defeated ? 0 : 2, p.Name + " grows"); Assert.Greater(game.Computers.Sum(c => c.Landings), 1, "they attack each other");
        }
    }
}
