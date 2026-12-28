using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace HearthAndDominion.Tests
{
    /// <summary>What a friend sees is what happens at the host, down to every worker, arrow and tree.</summary>
    public sealed class ReplicaTests : MatchBase
    {
        readonly List<byte[]> frames = new(); int seat;
        static Wire Open(byte[] frame) { var r = new Wire(frame); Assert.AreEqual('F', r.Byte()); return r; }
        void Tell(int seat) { this.seat = seat; frames.Clear(); game.Echo = new MatchEcho(game, seat, w => frames.Add(w.ToArray())); }
        IEnumerator Follow(byte[] match, System.Action<Wire> orders = null)
        {
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Seat = seat; game.Replica = new MatchReplica(orders ?? (_ => { })); game.Resume(match); Assert.IsTrue(game.Running && game.IsReplica); Assert.AreEqual(seat, game.Human.Index);
        }

        int Decor => ((ICollection)typeof(Game).GetField("decor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(game)).Count;
        /// <summary>Everything that both sides must agree on, by name.</summary>
        Dictionary<string, byte[]> Picture()
        {
            var all = new Dictionary<string, byte[]>(); var w = new Wire(4096); var viewer = game.Players[seat]; byte[] Take() { var b = w.ToArray(); w.Clear(); return b; }
            foreach (var p in game.Players.Append(game.Wild)) foreach (var e in p.Entities) if (e) { e.Write(w, viewer); all[$"{e.GetType().Name} {e.Id}"] = Take(); if (e is Unit { Present: true }) { w.Spot(e.transform.position); all[$"Place {e.Id}"] = Take(); } if (e is Building b) { w.Number(b.Source ? b.Source.Workers : 0); w.Number(b.Builders); all[$"Crew {b.Kind} {b.Id}"] = Take(); } }
            foreach (var p in game.Players) { p.Write(w); all["Player " + p.Index] = Take(); w.Number(p.People); w.Number(p.Housing); w.Number(p.Buildings.Count()); w.Number(p.Entities.Count); all["People " + p.Index] = Take(); }
            foreach (var n in game.Nodes) if (!n.Owner) { w.Number(n.Rounded); w.Number(n.Workers); w.Bool(seat == 0 && n.Felled); all["Source " + n.Id] = Take(); } foreach (var r in game.Relics) { r.Write(w); all["Relic " + game.Relics.IndexOf(r)] = Take(); } foreach (var f in game.Flotsam) { w.Number(f.Amount); all["Crate " + f.Id] = Take(); } return all;
        }
        static void Same(Dictionary<string, byte[]> host, Dictionary<string, byte[]> friend, int allowed)
        {
            var missing = host.Keys.Except(friend.Keys).Concat(friend.Keys.Except(host.Keys)).ToList(); Assert.IsEmpty(missing, "only on one side: " + string.Join(", ", missing.Take(20))); var wrong = host.Where(h => !h.Value.SequenceEqual(friend[h.Key])).ToList();
            foreach (var g in wrong.GroupBy(k => k.Key.Split(' ')[0])) Debug.Log($"PLAYTEST differs: {g.Key} x{g.Count()}, {string.Join(" | ", g.Take(3).Select(k => $"{k.Key}: {System.BitConverter.ToString(k.Value)} / {System.BitConverter.ToString(friend[k.Key])}"))}"); Assert.LessOrEqual(wrong.Count, allowed, "of " + host.Count);
        }

        [UnityTest]
        public IEnumerator AFriendSeesTheSameMatch([Values(3, 5)] int seed)
        {
            bool versus = seed == 5; yield return Load(seed, true, Civs[seed % 2], Civs[(seed + 1) % 2], Difficulty.Hard); if (versus) { game.Occupy(1, true); game.Players[1].KnowsMap = true; game.Computers.Add(new ComputerPlayer(game, game.Players[1], Difficulty.Hard)); }
            while (game.Clock < 60 * 13) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; }
            var match = game.Save(); Tell(versus ? 1 : 0); var watch = new Stopwatch(); float from = game.Clock; int people = game.Players.Sum(p => p.Entities.Count);
            for (int round = 0; round < 12; round++) { for (int i = 0; i < 300; i++) { game.Tick(.1f); watch.Start(); game.Echo.Step(.1f, false); watch.Stop(); } yield return null; } for (int i = 0; i < 4; i++) game.Echo.Flush();
            var host = Picture(); float clock = game.Clock; int born = game.Players.Sum(p => p.Entities.Count) - people, lost = game.Players.Sum(p => p.Losses), decor = Decor, plants = game.World.Forest.Count; Debug.Log($"PLAYTEST {clock - from:0} s with {people} people and buildings: {game.Echo.Sent / (clock - from) / 1024:0.0} KB/s at 10 reports a second, {frames.Max(f => f.Length)} bytes at most, {watch.Elapsed.TotalMilliseconds / frames.Count:0.00} ms each; {born:+0;-0} people, {lost} lost, match {match.Length / 1024} KB");

            yield return Follow(match); watch.Restart(); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); watch.Stop(); Assert.IsNull(game.Replica.Trouble); Debug.Log($"PLAYTEST played {game.Replica.Played} reports, {watch.Elapsed.TotalMilliseconds / frames.Count:0.00} ms each"); Assert.AreEqual(clock, game.Clock, .01f);
            Same(host, Picture(), 0); Assert.AreEqual(decor, Decor, "bushes, stones and stumps"); Assert.AreEqual(plants, game.World.Forest.Count, 12, "trees are drawn in another way while somebody chops them"); yield return null; yield return null;
        }
    
        /// <summary>Two friends who are allies, against two computers in league.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesFourPeoples()
        {
            goods = true; more = new[] { CivKind.Germans, CivKind.Greeks }; friends = 1 << 1; leagued = true; yield return Load(4, true, CivKind.Greeks, CivKind.Germans, Difficulty.Hard); game.Occupy(1, true); var her = game.Players[1]; her.KnowsMap = true; game.Computers.Add(new ComputerPlayer(game, her, Difficulty.Hard)); while (game.Clock < 60 * 12) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; }
            var match = game.Save(); Tell(1); for (int round = 0; round < 6; round++) { for (int i = 0; i < 300; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } yield return null; } game.Gift(game.Players[0], her, ResourceKind.Wood); game.Players[2].Hearth.Hurt(1e9f, null); foreach (var b in game.Players[2].Buildings.Where(b => b.Info.Landmark).ToList()) b.Hurt(1e9f, null); for (int i = 0; i < 40; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } yield return null; for (int i = 0; i < 10; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } for (int i = 0; i < 4; i++) game.Echo.Flush(); Assert.IsTrue(game.Players[2].Defeated); Assert.AreEqual(0, game.Players[2].Entities.Count); var host = Picture(); var names = game.Players.Select(p => p.Defeated).ToList(); game.Fog.Fade(10); Debug.Log($"PLAYTEST four peoples: {frames.Average(f => f.Length) * 10 / 1024:0.0} KB/s, {frames.Max(f => f.Length)} bytes at most, match {match.Length / 1024} KB");
            yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); CollectionAssert.AreEqual(names, game.Players.Select(p => p.Defeated)); Assert.AreEqual(4, game.Players.Count); Assert.IsTrue(game.Human.Allied(game.Players[0]) && !game.Human.Allied(game.Players[3])); Run(1); Assert.IsTrue(game.Players[0].Home.Shown, "sees what the ally sees"); yield return null;
        }

        /// <summary>Two peoples who bake, brew and weave, are happy or angry, get newcomers and lose people: the friend sees the same stores, moods and faces.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesGoodsAndMood()
        {
            goods = winters = true; yield return Settled(3, CivKind.Greeks, CivKind.Germans); game.Occupy(1, true); foreach (var p in game.Players) { p.Reach(Age.Kingdom); foreach (var k in new[] { BuildingKind.Bakery, BuildingKind.Brewery, BuildingKind.Weaver, BuildingKind.Tavern, BuildingKind.House, BuildingKind.House }) Put(p, k, 26, true); foreach (var b in p.Buildings.Where(b => b.Source && b.Source.Makes).ToList()) for (int i = 0; i < 3; i++) Make<Villager>(p, UnitKind.Villager, b.Doorstep).Gather(b.Source); } var her = game.Players[1]; foreach (var k in Balance.Goods) her.Stock.Add(k, 2000);
            Run(20); var match = game.Save(); Tell(1); int people = Me.VillagerCount, hers = her.VillagerCount; for (int s = 0; s < 330; s++) { Me.Stock.Consume(ResourceKind.Food, 1e6f); Me.Stock.Consume(ResourceKind.Water, 1e6f); for (int i = 0; i < 10; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } if (s % 40 == 0) yield return null; } for (int i = 0; i < 4; i++) game.Echo.Flush(); Assert.Less(Me.VillagerCount, people, "some left, mood " + Me.Spirits); Assert.Greater(her.VillagerCount, hers, "some came, mood " + her.Spirits); var host = Picture(); var moods = game.Players.Select(p => p.Spirits).ToArray(); var bread = her.Stock[ResourceKind.Bread];
            yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); Assert.AreEqual(moods[1], game.Players[1].Spirits, .6f); Assert.AreEqual(bread, game.Players[1].Stock[ResourceKind.Bread], 1); Assert.Greater(game.Players[1].Leaning, 60, "and the friend sees the reasons"); yield return null;
        }

        /// <summary>Foresters fell and plant: both see the same trees and stumps, and who belongs to which wood.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesTheForesters()
        {
            yield return Settled(3, CivKind.Greeks, CivKind.Germans); game.Occupy(1, true); foreach (var p in game.Players) { p.Reach(Age.Settlement); var lodge = Put(p, BuildingKind.ForesterLodge, 34, true); for (int i = 0; i < 4; i++) Assert.IsTrue(Make<Villager>(p, UnitKind.Villager, lodge.Doorstep).Tend(lodge)); } Run(5); int Stumps() => game.Scenery.Count(d => d.Model == "Stump");
            var match = game.Save(); Tell(1); for (int s = 0; s < 200; s++) { for (int i = 0; i < 10; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } if (s % 40 == 0) yield return null; } for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = Picture(); int stumps = Stumps(), decor = Decor; var grown = game.Players.Select(p => p.Buildings.Single(b => b.Kind == BuildingKind.ForesterLodge).TreesAround).ToArray(); Assert.Greater(game.Nodes.Count(n => n.Growth < 1), 3, "new trees");
            yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); Assert.AreEqual(stumps, Stumps()); Assert.AreEqual(decor, Decor); CollectionAssert.AreEqual(grown, game.Players.Select(p => p.Buildings.Single(b => b.Kind == BuildingKind.ForesterLodge).TreesAround)); Assert.AreEqual(4, game.Players[1].Buildings.Single(b => b.Kind == BuildingKind.ForesterLodge).Tenders); yield return null;
        }

        /// <summary>An animal that dies on the move lies a step further on at the friend's than at the host's. A building beside it takes it away on both sides or on none.</summary>
        [UnityTest]
        public IEnumerator AFriendKeepsTheMeatBesideAHouse([Values(false, true)] bool wall)
        {
            yield return Settled(3, CivKind.Greeks, CivKind.Germans); game.Occupy(1, true); var kind = wall ? BuildingKind.Palisade : BuildingKind.House; var me = game.Players[0]; me.Reach(Age.Stronghold); me.Stock.Add(ResourceKind.Wood, 500); var at = Site(12, 24, 70, me); var turn = Quaternion.identity; Game.Fit(kind, ref at, ref turn); var foot = Game.FootOf(kind, at, turn);
            var deer = game.Wild.Entities.OfType<Animal>().Take(2).ToList(); Vector3 Beside(int side, float far) => game.Map.OnGround(foot.World(side * (foot.X + far), 0)); for (int i = 0; i < 2; i++) deer[i].transform.position = Beside(i * 2 - 1, i == 0 ? 1.2f : 2.8f); var match = game.Save(); Tell(1);
            for (int i = 0; i < 2; i++) { deer[i].transform.position = Beside(i * 2 - 1, i == 0 ? 2.8f : 1.2f); deer[i].Hurt(1e9f, null); } game.Tick(.1f); var meat = deer.Select(d => d.Carcass).ToList(); Assert.IsTrue(meat.All(m => m)); Assert.IsTrue(game.PlaceBuilding(me, kind, at, turn, true)); Assert.Greater(meat[0].Amount, 0, "beside it"); Assert.AreEqual(0, meat[1].Amount, "under it");
            for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = Picture(); yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); yield return null;
        }

        /// <summary>The moment in which a tree is used up: nobody works at it any more, on both sides.</summary>
        [UnityTest]
        public IEnumerator AFriendForgetsAUsedUpBush()
        {
            yield return Settled(3, CivKind.Greeks, CivKind.Germans); game.Occupy(1, true); var me = game.Players[0]; var bush = game.FindNode(me, ResourceKind.Food, me.Home.Doorstep, 200); var v = Make<Villager>(me, UnitKind.Villager, me.Home.Doorstep); Assert.IsTrue(v.Gather(bush)); Run(1);
            var match = game.Save(); Tell(1); bush.Take(1e9f); for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = new Wire(4096); v.Write(host, game.Players[1]); int who = v.Id; yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); var friend = new Wire(4096); game.Find(who).Write(friend, game.Players[1]); CollectionAssert.AreEqual(host.ToArray(), friend.ToArray()); yield return null;
        }

        /// <summary>One goes and another takes the place in the same moment, whoever of the two is told first.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesWhoTakesAPlace([Values(false, true)] bool first)
        {
            yield return Settled(3, CivKind.Greeks, CivKind.Germans); game.Occupy(1, true); var me = game.Players[0]; Villager New() => Make<Villager>(me, UnitKind.Villager, me.Home.Doorstep); var early = first ? New() : null; var bush = game.FindNode(me, ResourceKind.Food, me.Home.Doorstep, 200); var crew = new List<Villager>(); while (bush.HasRoom) { crew.Add(New()); Assert.IsTrue(crew[^1].Gather(bush)); } var next = early ?? New(); Run(1);
            var match = game.Save(); Tell(1); crew[0].Stop(); Assert.IsTrue(next.Gather(bush)); Assert.IsFalse(bush.HasRoom); for (int i = 0; i < 4; i++) game.Echo.Flush(); int place = bush.Id, who = next.Id, all = bush.Workers; yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Assert.AreEqual(all, game.FindSource(place).Workers); Assert.GreaterOrEqual(game.FindSource(place).PlaceOf((Villager)game.Find(who)), 0); yield return null;
        }

        /// <summary>A whole hard winter with two computers: snow, ice, people on it, and the day when it breaks. Both sides walk over the same ice.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesTheWinter()
        {
            winters = true; yield return Load(5, true, CivKind.Greeks, CivKind.Germans, Difficulty.Hard); game.Occupy(1, true); game.Players[1].KnowsMap = true; game.Computers.Add(new ComputerPlayer(game, game.Players[1], Difficulty.Hard)); while (game.Clock < 60 * 8) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; }
            game.TurnTo(Year.Begins(2) - 8); var match = game.Save(); Tell(1); var her = game.Players[1]; void Go(float seconds) { for (float t = 0; t < seconds; t += .1f) { game.Tick(.1f); game.Echo.Step(.1f, false); } } Go(60); yield return null; Assert.IsTrue(game.Map.Nav.Frozen); var out1 = Make<Soldier>(her, UnitKind.Spearman, her.Home.transform.position + her.Home.transform.forward * 60); game.Echo.Born(out1); Assert.Greater(out1.transform.position.y, 0); Go(74); yield return null; string Ice() => $"{game.Year.Season} {game.Year.Winter} {game.Map.Nav.Frozen} {game.Map.Nav.Reach}"; for (int i = 0; i < 4; i++) game.Echo.Flush(); var middle = Picture(); string ice = Ice(); int until = frames.Count; Go(80); for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = Picture(); string after = Ice(); int fields = game.Players[1].Buildings.Count(b => b.Field && b.Field.Rests);
            yield return Follow(match); foreach (var f in frames.Take(until)) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Assert.AreEqual(ice, Ice()); Same(middle, Picture(), 0); foreach (var f in frames.Skip(until)) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Assert.AreEqual(after, Ice()); Same(host, Picture(), 0); Assert.AreEqual(fields, game.Players[1].Buildings.Count(b => b.Field && b.Field.Rests)); yield return null;
        }

        /// <summary>The friend sees who kneels, how much faith comes in and when a patron begins to help, and hears it.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesThePrayers()
        {
            yield return Settled(3); Calm(); game.Occupy(1, true); var her = game.Players[1]; foreach (var p in game.Players) { p.Reach(Age.Stronghold); p.KnowsMap = true; } var temple = Put(her, BuildingKind.Temple, 28, true); var men = Enumerable.Range(0, 7).Select(_ => Make<Villager>(her, UnitKind.Villager, her.Home.Doorstep)).ToList(); foreach (var v in men) v.Gather(game.FindNode(her, ResourceKind.Wood, v.transform.position, 300)); men[6].Pray(temple); Run(2); int id = temple.Id, back = men[0].Id;
            var match = game.Save(); Tell(1); void Go(float seconds) { for (float t = 0; t < seconds; t += .1f) { game.Tick(.1f); game.Echo.Step(.1f, false); } } foreach (var v in men.Take(6)) Assert.IsTrue(v.Pray(temple)); Go(75); Assert.GreaterOrEqual(her.Patrons, 2); foreach (var v in men.Take(3)) Assert.IsTrue(v.Rise()); Go(4); Assert.AreEqual(2, her.Patrons, "the second stays for a while"); Assert.Less(her.Grace, 2); for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = Picture(); string State() { var p = game.Players[1]; var b = p.Buildings.Single(x => x.Id == id); return $"{p.Patrons} {p.Prayers()} {p.Prayers(true)} {p.FaithRate:0.000} {b.Praying} {string.Join(",", b.Congregation.OrderBy(u => u.Id).Select(u => u.Id + Doing(u)))} {p.Of(Stat.Work):0.000}"; } string then = State(); float grace = her.Grace;
            var heard = new List<string>(); void Hear(string name, Vector3? at) => heard.Add(name); yield return Follow(match); for (int i = 0; i < 3; i++) yield return null; Sounds.Played += Hear; try { foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); } finally { Sounds.Played -= Hear; } Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); Assert.AreEqual(then, State()); Assert.AreEqual(grace, game.Human.Grace, .02f); Assert.IsTrue(heard.Contains("patrongreeks"), "a patron is heard: " + string.Join(", ", heard.Distinct())); Assert.IsNull(((Villager)game.Human.Entities.Single(e => e.Id == back)).Church);
        }

        /// <summary>The friend hears the same siege: weapons, falling walls, orders and the crier of the own people.</summary>
        [UnityTest]
        public IEnumerator AFriendHearsTheSameSiege()
        {
            yield return Siege(4); game.Occupy(1, true); var spot = Me.Buildings.First(b => b.Kind == BuildingKind.Wall).transform.position; var match = game.Save(); Tell(1); for (int i = 0; i < 700; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); if (i == 500) game.Died(Me.Buildings.First(b => b.Kind == BuildingKind.Wall && b.Complete), null); } game.Echo.Flush();
            var heard = new Dictionary<string, int>(); void Hear(string name, Vector3? at) => heard[name] = heard.GetValueOrDefault(name) + 1; yield return Follow(match); for (int i = 0; i < 3; i++) yield return null; var rig = Object.FindAnyObjectByType<RtsCamera>(); rig.EdgeScroll = false; rig.Look(30, 80); rig.Focus(spot, true); game.Fog.Revealed = true; yield return null; yield return null; Sounds.Played += Hear;
            try { foreach (var f in frames) { game.Replica.Receive(Open(f)); game.Replica.PlayAll(); yield return null; } for (int i = 0; i < 30; i++) yield return null; } finally { Sounds.Played -= Hear; } Assert.IsNull(game.Replica.Trouble); Debug.Log($"PLAYTEST the friend hears: {string.Join(", ", heard.OrderByDescending(h => h.Value).Select(h => h.Key + " x" + h.Value))}");
            foreach (var n in new[] { "bow", "arrowhit", "fallstone" }) Assert.IsTrue(heard.ContainsKey(n), n); Assert.IsTrue(heard.Keys.Any(k => k is "ram" or "catapult" or "ballista" or "boulder"), "siege weapons"); Assert.IsTrue(heard.Keys.Any(k => k is "sword" or "shield" or "bronze" or "hit" or "scrape"), "blows");
        }

        /// <summary>Walls, gates, ladders, bridges and siege weapons look the same on both sides.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesTheSameSiege()
        {
            yield return Siege(4); game.Occupy(1, true); var match = game.Save(); Tell(1); var kinds = new HashSet<string>(); for (int round = 0; round < 12; round++) { for (int i = 0; i < 50; i++) { game.Tick(.1f); foreach (var s in Me.Soldiers.Concat(Foe.Soldiers)) if (s.Climbs || s.OnTop) kinds.Add(s.Owner.Index + s.Status); game.Echo.Step(.1f, false); } if (round == 3) { var spot = Me.Buildings.First(b => b.Kind == BuildingKind.Wall && b.Complete); game.Demolish(spot); } if (round == 5) { var p = Site(8, 14, 60); game.PlaceWall(Me, BuildingKind.Palisade, p - Vector3.right * 9, p + Vector3.right * 9); } if (round == 7) { foreach (var b in Me.Buildings.Where(b => b.Kind == BuildingKind.Palisade).Take(2)) b.Work(1000); } yield return null; }
            for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = Picture(); var walls = Me.Buildings.Where(b => b.IsWall).ToDictionary(b => b.Id, b => (b.transform.position, b.transform.eulerAngles.y, b.Shape + b.Foot.X)); var heights = Me.Soldiers.Concat(Foe.Soldiers).ToDictionary(s => s.Id, s => s.transform.position.y); Debug.Log($"PLAYTEST seen: {string.Join(", ", kinds)}; {walls.Count} pieces of wall, {Foe.Soldiers.Count()} enemies left");
            yield return Follow(match); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); var there = game.Players[0].Buildings.Where(b => b.IsWall).ToList(); CollectionAssert.AreEquivalent(walls.Keys, there.Select(b => b.Id)); foreach (var b in there) { var (p, y, l) = walls[b.Id]; Assert.Less((p - b.transform.position).magnitude, .02f, b.Title); Assert.AreEqual(l, b.Shape + b.Foot.X); Assert.Less(Mathf.Abs(Mathf.DeltaAngle(y, b.transform.eulerAngles.y)), .1f); }
            foreach (var p in game.Players) foreach (var s in p.Soldiers) Assert.AreEqual(heights[s.Id], s.transform.position.y, .35f, $"height of {s.Title}: {s.Status}"); yield return null; yield return null;
        }

        /// <summary>The friend sees the same fires, the same people with buckets, and gets the alarm for their own town.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesTheSameFires()
        {
            yield return Settled(3); Calm(); game.Occupy(1, true); var burns = new List<int>(); foreach (var p in game.Players) { p.Reach(Age.Stronghold); p.KnowsMap = true; var well = Put(p, BuildingKind.Well, 24, true); foreach (var k in new[] { BuildingKind.House, BuildingKind.House, BuildingKind.Temple }) burns.Add(Put(p, k, 26, true).Id); for (int i = 0; i < 3; i++) Make<Villager>(p, UnitKind.Villager, well.transform.position).Gather(well.Source); Make<Soldier>(p, UnitKind.Spearman, p.Home.Doorstep); }
            Building House(int i) => game.Players.SelectMany(p => p.Buildings).Single(b => b.Id == burns[i]); Run(5); var match = game.Save(); Tell(1); var seen = new HashSet<string>(); for (int i = 0; i < 420; i++) { if (i == 10) foreach (int k in new[] { 0, 3, 5 }) House(k).Ignite(-1); if (i == 40) Assert.IsTrue(Foe.Soldiers.First().Douse(House(5), true)); if (i is 200 or 330) foreach (int k in new[] { 1, 4 }) House(k).Ignite(0); game.Tick(.1f); game.Echo.Step(.1f, false); foreach (var u in Foe.Entities.OfType<Unit>()) if (u.Dousing) seen.Add(Doing(u)); }
            for (int i = 0; i < 4; i++) game.Echo.Flush(); var host = Picture(); var fires = burns.Select((_, i) => (House(i).Fire, House(i).Helpers.Count)).ToList(); Debug.Log($"PLAYTEST fires at the end: {string.Join(", ", fires)}; the friend saw {string.Join(", ", seen)}"); Assert.Greater(fires.Sum(f => f.Fire), 0, "something still burns"); Assert.GreaterOrEqual(seen.Count, 4);
            yield return Follow(match); int alarms = 0, others = 0; game.Alarmed += (_, text, peril) => { if (peril == Peril.Fire && text.Contains("fire")) alarms++; else others++; }; foreach (var f in frames) { game.Replica.Receive(Open(f)); game.Replica.PlayAll(); } Assert.IsNull(game.Replica.Trouble); Same(host, Picture(), 0); Assert.Greater(alarms, 0, "the friend is warned"); Assert.AreEqual(0, others);
            CollectionAssert.AreEqual(fires, burns.Select((_, i) => (House(i).Fire, House(i).Helpers.Count))); for (int i = 0; i < 5; i++) yield return null; foreach (var b in game.Players[1].Buildings) Assert.AreEqual(b.Burning, b.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("RoofFire")), b.Title); Assert.AreEqual(fires.Count(f => f.Fire > 0 && fires.IndexOf(f) > 2), Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Query(className: "firetag").ToList().Count, "a counter over every fire of the own town");
        }

        /// <summary>Reports come late and unevenly, as over a real line. The people must still walk, not jump.</summary>
        [UnityTest]
        public IEnumerator PeopleWalkSmoothly()
        {
            yield return Load(3, true); while (game.Clock < 60 * 9) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; } var match = game.Save(); Tell(0); var due = new List<float>(); float from = game.Clock; var dice = new System.Random(4); float last = 0;
            for (int i = 0; i < 60 * 40; i++) { game.Tick(1 / 60f); game.Echo.Step(1 / 60f, false); while (due.Count < frames.Count) { last = Mathf.Max(last, game.Clock - from + .02f + (float)dice.NextDouble() * .05f + (dice.Next(40) == 0 ? .15f : 0)); due.Add(last); } if (i % 200 == 0) yield return null; }
            yield return Follow(match); int next = 0, steps = 0, jumps = 0, stops = 0, still = 0; float worst = 0; var before = new Dictionary<int, (Vector3 at, float went)>();
            for (int i = 0; i < 60 * 40; i++)
            {
                float now = i / 60f; while (next < due.Count && due[next] <= now) game.Replica.Receive(Open(frames[next++])); game.Replica.Step(1 / 60f); foreach (var p in game.Players.Append(game.Wild)) foreach (var e in p.Entities) if (e is Unit { Present: true, Aboard: null } u)
                {
                    float went = before.TryGetValue(u.Id, out var b) ? Game.Flat(b.at, u.transform.position) : 0; float fair = Mathf.Max(3, u.Info.Speed) * 1.9f / 60; if (i > 60 && before.ContainsKey(u.Id)) { steps++; if (went > fair * 1.6f) { jumps++; worst = Mathf.Max(worst, went); } if (b.went > fair * .3f && went < .001f && u.IsMoving) stops++; if (went == 0) still++; } before[u.Id] = (u.transform.position, went);
                }
                if (i % 200 == 0) yield return null;
            }
            Debug.Log($"PLAYTEST {steps} steps: {jumps} jumps, the worst {worst:0.00} m, {stops} sudden stops, {still} without moving; {game.Replica.Gaps} gaps, {game.Replica.Late * 1000:0} ms late at the end"); Assert.IsNull(game.Replica.Trouble); Assert.Less(jumps, steps / 1000); Assert.Less(stops, steps / 200); Assert.Less(game.Replica.Late, .35f);
        }

        /// <summary>Whatever comes over the line: a report that makes no sense ends in a question to the host, never in a crash.</summary>
        [UnityTest]
        public IEnumerator BrokenReportsDoNoHarm()
        {
            yield return Load(3, true); while (game.Clock < 60 * 6) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; } var match = game.Save(); Tell(0); for (int i = 0; i < 300; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } LogAssert.ignoreFailingMessages = true; var dice = new System.Random(9); int noticed = 0; yield return Follow(match);
            for (int i = 0; i < 400; i++)
            {
                var bad = (byte[])frames[dice.Next(frames.Count)].Clone(); for (int k = dice.Next(1, 5); k > 0; k--) bad[dice.Next(6, bad.Length)] = (byte)dice.Next(256); if (dice.Next(4) == 0) System.Array.Resize(ref bad, dice.Next(6, bad.Length)); var r = new MatchReplica(_ => { }); game.Replica = r; r.Begin(game); r.Receive(Open(bad)); r.Step(.2f); r.Step(.2f); r.Step(.2f); if (r.Trouble != null) noticed++; if (i % 100 == 0) yield return null;
            }
            Debug.Log($"PLAYTEST {noticed} of 400 broken reports were noticed"); Assert.Greater(noticed, 100); yield return null;
        }

        /// <summary>The last fire of the host goes out: the friend has won, and reads so.</summary>
        [UnityTest]
        public IEnumerator AFriendSeesTheEnd()
        {
            yield return Settled(3); game.Occupy(1, true); game.Players[0].Person = "Anna"; game.Players[1].Person = "Ben"; Run(1); var match = game.Save(); Tell(1); Me.Hearth.Hurt(1e6f, game.Players[1].Hearth); for (int i = 0; i < 40; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } Assert.AreSame(game.Players[1], game.Winner);
            yield return Follow(match); yield return null; yield return null; Assert.IsNull(game.Winner); Assert.IsTrue(game.Players[0].Hearth); foreach (var f in frames) game.Replica.Receive(Open(f)); game.Replica.PlayAll(); Assert.IsNull(game.Replica.Trouble); Assert.AreSame(game.Human, game.Winner); Assert.IsTrue(!game.Players[0].Hearth && game.Players[0].Defeated); yield return null; yield return null;
            var labels = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Query<Label>().ToList(); Assert.IsTrue(labels.Any(l => l.text == "Victory")); Assert.IsFalse(labels.Any(l => l.text.StartsWith("Your fires have gone out")));
        }

        /// <summary>Everything a friend can order arrives at the host and is carried out there, but only for their own people.</summary>
        [UnityTest]
        public IEnumerator OrdersOfAFriend()
        {
            yield return Settled(3); game.Occupy(1, true); var her = game.Players[1]; foreach (var p in game.Players) p.Reach(Age.Kingdom); var barracks = Put(her, BuildingKind.Barracks, 28, true); var temple = Put(her, BuildingKind.Temple, 28, true); var smithy = Put(her, BuildingKind.Smithy, 28, true); var dock = Put(her, BuildingKind.Dock, 30, true); her.Stock.Add(ResourceKind.Faith, 500); var door = her.Home.Doorstep;
            var sent = new List<byte[]>(); void Order(System.Action<Orders> what, Player by = null) { sent.Clear(); game.Seat = by == null ? 1 : by.Index; game.Replica = new MatchReplica(w => sent.Add(w.ToArray())); try { what(game.Orders); } finally { game.Replica = null; game.Seat = 0; } Assert.Greater(sent.Count, 0, "something was sent"); foreach (var m in sent) { var r = new Wire(m); Assert.AreEqual('O', r.Byte()); r.Byte(); game.Orders.Obey(her, r); } }
            var man = Make<Villager>(her, UnitKind.Villager, door); var guard = Make<Soldier>(her, UnitKind.Spearman, door); var monk = Make<Monk>(her, UnitKind.Monk, door); var tree = game.FindNode(her, ResourceKind.Wood, door, 300); game.Map.Nav.Nearest(dock.transform.position + dock.transform.forward * 40, true, 60, out var water); var boat = Make<Ship>(her, UnitKind.Transport, water);
            Order(o => o.Give(man, new Errand { Deed = Deed.Gather, Node = tree, At = tree.transform.position, Text = "gather wood" }, false)); Assert.AreEqual(VillagerTask.Gathering, man.Task); Assert.AreEqual(1, tree.Workers); Order(o => o.Give(man, new Errand { Deed = Deed.Walk, At = door, Text = "walk" }, true)); Assert.AreEqual(1, man.Errands.Count);
            Order(o => o.Stop(new List<Unit> { man })); Assert.AreEqual(0, man.Errands.Count); Assert.AreEqual(VillagerTask.Idle, man.Task); Order(o => o.Hold(new List<Soldier> { guard })); Assert.IsTrue(guard.Holds); Order(o => o.Give(guard, new Errand { Deed = Deed.Walk, At = door + her.Home.transform.forward * 12, Text = "walk" }, false)); Assert.IsTrue(guard.IsMoving);
            Order(o => o.Train(barracks, UnitKind.Spearman)); Assert.AreEqual(1, barracks.Queued); Order(o => o.Cancel(barracks)); Assert.AreEqual(0, barracks.Queued); Order(o => o.Make(smithy, Upgrade.Blades1)); Assert.AreEqual(Upgrade.Blades1, smithy.Making); Order(o => o.Rally(barracks, null, door)); Assert.Less(Game.Flat(barracks.RallyPoint.Value, door), .1f);
            float wood = her.Stock[ResourceKind.Wood], gold = her.Stock[ResourceKind.Gold]; Order(o => o.Trade(0)); Assert.IsTrue(her.Stock[ResourceKind.Wood] != wood || her.Stock[ResourceKind.Gold] != gold, "traded"); Order(o => o.Give(monk, new Errand { Deed = Deed.Pray, Who = temple, At = temple.transform.position, Text = "pray" }, false)); Assert.AreSame(temple, monk.Temple); Order(o => o.Give(man, new Errand { Deed = Deed.Gather, Node = tree, At = tree.transform.position, Text = "gather wood" }, false)); Order(o => o.Give(man, new Errand { Deed = Deed.Pray, Who = temple, At = temple.transform.position, Text = "pray" }, false)); Assert.AreSame(temple, man.Church); Order(o => o.Give(man, new Errand { Deed = Deed.Resume, At = door, Text = "back to work" }, false)); Assert.IsNull(man.Church); Assert.AreEqual(VillagerTask.Gathering, man.Task); float faith = her.Stock[ResourceKind.Faith]; Order(o => o.Cast(Blessing.Gift)); Assert.Less(her.Stock[ResourceKind.Faith], faith); Assert.AreEqual(1, her.Blessings);
            Order(o => o.Give(man, new Errand { Deed = Deed.Board, Who = boat, At = boat.transform.position, Text = "go on board" }, false)); Order(o => o.Approach(boat, door)); Assert.IsTrue(Run(90, () => man.Aboard == boat), "comes on board: " + man.Status); boat.Stow(ResourceKind.Gold, 40); Order(o => o.Unload(boat)); Assert.IsTrue(Run(120, () => boat.Hold[ResourceKind.Gold] <= 0), "goods ashore"); Order(o => o.Give(boat, new Errand { Deed = Deed.Land, At = door, Text = "land" }, false)); Assert.IsTrue(Run(120, () => !man.Aboard), "lands");
            // a new house, at a place that is free and one that is not
            Building house = null; for (int i = 0; i < 900 && !house; i++) { var q = game.Map.OnGround(her.Home.transform.position + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (24 + i * .05f)); if (!game.CanPlace(her, BuildingKind.House, q, Quaternion.identity, out _)) continue; Order(o => o.Place(BuildingKind.House, q, Quaternion.identity, false, new List<Villager> { man }, false)); house = her.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.House); } Assert.IsTrue(house && man.Site == house, "builds a house: " + man.Status);
            int count = her.Buildings.Count(); Order(o => o.Place(BuildingKind.House, house.transform.position, Quaternion.identity, false, new List<Villager> { man }, false)); Assert.AreEqual(count, her.Buildings.Count(), "not twice in one place");
            // walls, a gate, archers on top, and tearing it down
            var line = Site(12, 18, 50, her); her.Reach(Age.Dominion); Order(o => o.Wall(BuildingKind.Wall, line - Vector3.right * 12, line + Vector3.right * 12, false, new List<Villager> { man }, false)); var pieces = her.Buildings.Where(b => b.Kind == BuildingKind.Wall).ToList(); Assert.AreEqual(9, pieces.Count); Assert.IsTrue(pieces.Contains(man.Site), "builds: " + man.Status); Order(o => o.Place(BuildingKind.Gate, line, Quaternion.identity, false, new List<Villager> { man }, false)); Assert.AreEqual(1, her.Buildings.Count(b => b.Kind == BuildingKind.Gate)); yield return null; Finish(her.Buildings); var top = her.Buildings.First(b => b.Kind == BuildingKind.Wall); var bow = At<Soldier>(her, UnitKind.Archer, line + Vector3.forward * 6); Order(o => o.Give(bow, new Errand { Deed = Deed.Man, Who = top, At = top.transform.position, Text = "climb the wall" }, false)); Assert.IsTrue(Run(40, () => bow.OnTop), "climbs: " + bow.Status); top = bow.Wall; Order(o => o.Raze(top)); Assert.IsFalse(top.Here(), "torn down"); Run(1); Assert.IsFalse(bow.OnTop, "falls");
            // water for a burning house
            Put(her, BuildingKind.Well, 24, true); var hers = Put(her, BuildingKind.House, 26, true); hers.Ignite(-1); Order(o => o.Give(man, new Errand { Deed = Deed.Douse, Who = hers, At = hers.transform.position, Text = "put out the fire" }, false)); Assert.IsTrue(man.Dousing && man.Summoned, man.Status); while (hers.Burning) hers.Quench();
            // the people of somebody else do not listen
            var mine = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Order(o => o.Give(mine, new Errand { Deed = Deed.Walk, At = door, Text = "walk" }, false), Me); Assert.IsFalse(mine.IsMoving); Order(o => o.Train(Me.Hearth, UnitKind.Villager), Me); Assert.AreEqual(0, Me.Hearth.Queued); var hut = Put(Me, BuildingKind.House, 26, true); Order(o => o.Raze(hut), Me); Assert.IsTrue(hut.Here()); Order(o => o.Give(guard, new Errand { Deed = Deed.Attack, Who = man, At = door, Text = "attack" }, false)); Assert.IsNull(guard.Foe, "nobody attacks their own people"); hut.Ignite(-1); Order(o => o.Give(guard, new Errand { Deed = Deed.Douse, Who = hut, At = door, Text = "put out the fire" }, false)); Assert.IsFalse(guard.Dousing, "and nobody puts out the fires of others");
            // and nonsense is refused
            var dice = new System.Random(2); int refused = 0; var good = sent.ToList(); for (int i = 0; i < 4000; i++) { var bad = i % 2 == 0 ? new byte[dice.Next(3, 60)] : (byte[])good[0].Clone(); if (i % 2 == 0) { dice.NextBytes(bad); bad[2] = (byte)dice.Next(18); } else bad[dice.Next(2, bad.Length)] = (byte)dice.Next(256); try { game.Orders.Obey(her, new Wire(bad, 2, bad.Length - 2)); } catch (System.IO.InvalidDataException) { refused++; } } Debug.Log($"PLAYTEST {refused} of 4000 senseless orders refused"); Run(20); Assert.Less(her.Entities.Count, 200);
        }
    }
}
