using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Everything has its sound, and it is the right one at the right place. Tests are silent: they read what would be played.</summary>
    public sealed class SoundTests : MatchBase
    {
        readonly List<(string name, Vector3? at)> heard = new(); void Hear(string name, Vector3? at) => heard.Add((name, at));
        [SetUp] public void Listen() { heard.Clear(); Sounds.Played += Hear; }
        [TearDown] public void StopListening() => Sounds.Played -= Hear;
        int Count(string name) => heard.Count(h => h.name == name);
        void Expect(params string[] names) { foreach (var n in names) Assert.Greater(Count(n), 0, $"{n} is missing in: {string.Join(", ", heard.GroupBy(h => h.name).Select(g => g.Key + " x" + g.Count()))}"); }
        static readonly string[] Works = { "wood", "stone", "gold", "food", "farm", "water", "fish", "build", "repair" }, News = { "alarm", "wood", "food", "water", "stone", "gold", "faith", "houses", "age", "hunger", "thirst", "victory", "defeat", "wall", "gate", "tower", "landing" };
        RtsCamera Rig => Object.FindAnyObjectByType<RtsCamera>();
        /// <summary>Lets the match run in real pictures, so that people move and tools strike. A busy computer draws few of them, so they count as well.</summary>
        IEnumerator Watch(Vector3 at, float seconds, float distance = 45, float speed = 3) { Rig.EdgeScroll = false; Rig.Look(30, distance); Rig.Focus(at, true); game.enabled = true; Time.timeScale = speed; int pictures = 0; for (float t = 0; t < seconds || pictures < seconds * 12; t += Time.unscaledDeltaTime) { pictures++; yield return null; } Time.timeScale = 1; game.enabled = false; }

        [UnityTest]
        public IEnumerator EverythingHasItsSound()
        {
            yield return Load(3); foreach (var n in Sounds.Ruled) Assert.IsTrue(Sounds.Knows(n), "no file for " + n); foreach (var civ in Civs) foreach (BuildingKind k in System.Enum.GetValues(typeof(BuildingKind))) Assert.IsTrue(Sounds.Knows(Sounds.Of(k, civ)), "no sound for a click on " + k);
            var buildings = Civs.SelectMany(c => System.Enum.GetValues(typeof(BuildingKind)).Cast<BuildingKind>().Select(k => Sounds.Of(k, c))).ToHashSet(); foreach (var n in Sounds.Names) Assert.IsTrue(Sounds.Ruled.Contains(n) || buildings.Contains(n) || n.StartsWith("de-") || n.StartsWith("gr-"), "nobody uses " + n);
            foreach (var tongue in new[] { "de", "gr" }) { foreach (var w in Works) for (int i = 1; i < 6; i++) Assert.IsTrue(Sounds.Knows($"{tongue}-villager{i}-{w}"), $"{tongue} villager {i}: {w}"); foreach (var n in News) Assert.IsTrue(Sounds.Knows($"{tongue}-crier1-{n}"), $"{tongue} crier: {n}"); Assert.IsTrue(Sounds.Knows(tongue + "-cry")); }
            int takes = 0; float seconds = 0; var watch = System.Diagnostics.Stopwatch.StartNew(); foreach (var n in Sounds.Names) for (int i = 0; i < Sounds.Takes(n); i++) { var c = Sounds.Take(n, i); Assert.IsNotNull(c, $"{n} {i + 1}"); Assert.Greater(c.length, .02f, n); Assert.Less(c.length, 14, n); Assert.AreEqual(1, c.channels, n); takes++; seconds += c.length; }
            Debug.Log($"PLAYTEST {Sounds.Names.Count} kinds of sounds in {takes} takes, {seconds / 60:0.0} minutes, read in {watch.ElapsedMilliseconds} ms");
        }

        /// <summary>Everybody answers to a click, a walk and the work, in the language of their own people.</summary>
        [UnityTest]
        public IEnumerator EverybodySpeaksTheLanguageOfTheirPeople([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(3, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); var at = Field(Me); string tongue = civ == CivKind.Germans ? "de-" : "gr-"; var voices = new HashSet<string>(); int n = 0;
            foreach (UnitKind k in System.Enum.GetValues(typeof(UnitKind)))
            {
                Unit u = k is UnitKind.Villager or UnitKind.Hunter ? Make<Villager>(Me, k, at + Vector3.right * n++) : k == UnitKind.Monk ? Make<Monk>(Me, k, at + Vector3.right * n++) : k is UnitKind.Transport or UnitKind.Warship or UnitKind.Hearthbearer ? Make<Ship>(Me, k, Me.Ship.transform.position + Vector3.right * 20) : Make<Soldier>(Me, k, at + Vector3.right * n++);
                if (k == UnitKind.Beast) { Assert.IsNull(Sounds.LineOf(u, "select")); heard.Clear(); Sounds.Greet(new Entity[] { u }); Expect(u.Info.Legs == 0 ? "roar" : "bellow"); continue; }
                foreach (var line in new[] { "select", "poke", "move", "fight", "born" }.Where(l => k != UnitKind.Monk || l != "fight")) { var name = Sounds.LineOf(u, line); Assert.IsNotNull(name, $"{k}: {line}"); StringAssert.StartsWith(tongue, name); } voices.Add(Sounds.LineOf(u, "select")); yield return new WaitForSecondsRealtime(.1f); heard.Clear(); Sounds.Greet(new Entity[] { u }); Assert.AreEqual(1, heard.Count, k.ToString()); StringAssert.StartsWith(tongue, heard[0].name); StringAssert.EndsWith("-select", heard[0].name);
            }
            Assert.GreaterOrEqual(voices.Count, 9, string.Join(", ", voices)); var some = Enumerable.Range(0, 12).Select(i => { var v = Make<Villager>(Me, UnitKind.Villager, at); var line = Sounds.LineOf(v, "select"); Assert.AreEqual(v.Look % 2 == 1, line.Contains("villager4") || line.Contains("villager5"), "women speak with the voice of a woman: " + line); return line; }).Distinct().ToList(); Assert.AreEqual(5, some.Count, "five voices of villagers: " + string.Join(", ", some));
            var guest = Make<Soldier>(Foe, UnitKind.Spearman, at); guest.ChangeOwner(Me); StringAssert.StartsWith(civ == CivKind.Germans ? "gr-" : "de-", Sounds.LineOf(guest, "select"), "somebody who has been won over keeps their language");
            var victim = Make<Villager>(Me, UnitKind.Villager, at); heard.Clear(); for (int i = 0; i < 5; i++) { yield return new WaitForSecondsRealtime(.1f); Sounds.Greet(new Entity[] { victim }); } StringAssert.EndsWith("-poke", heard[^1].name, "loses patience"); Assert.AreEqual(4, heard.Count(h => h.name.EndsWith("-select")));
        }

        /// <summary>One answer for a whole group, about what they have been told.</summary>
        [UnityTest]
        public IEnumerator OneOfThemAnswersForAll()
        {
            yield return Settled(4); var at = Field(Me); var men = Enumerable.Range(0, 5).Select(i => Make<Villager>(Me, UnitKind.Villager, at + Vector3.right * i * 2)).ToList(); var tree = game.Nodes.Where(x => x.Kind == ResourceKind.Wood && game.SameLand(x.Position, at)).OrderBy(x => Game.Flat(x.Position, at)).First();
            yield return Say(() => { foreach (var v in men) game.Orders.Give(v, new Errand { Deed = Deed.Gather, Node = tree, Kind = tree.Kind, At = tree.Position, Text = "cut wood" }, false); }); Answers("-wood"); var house = Put(Me, BuildingKind.House); yield return Say(() => { foreach (var v in men) game.Orders.Give(v, new Errand { Deed = Deed.Work, Who = house, At = at, Text = "build" }, false); }); Answers("-build");
            var foes = Make<Soldier>(Foe, UnitKind.Spearman, at + Vector3.forward * 9); var army = Enumerable.Range(0, 5).Select(i => Make<Soldier>(Me, i < 3 ? UnitKind.Spearman : UnitKind.Archer, at + Vector3.right * i * 2)).ToList(); yield return Say(() => { foreach (var s in army) game.Orders.Give(s, new Errand { Deed = Deed.Attack, Who = foes, At = at, Text = "attack" }, false); foreach (var v in men) game.Orders.Give(v, new Errand { Deed = Deed.Walk, At = at, Text = "walk" }, false); }); Answers("-fight");
            for (int i = 0; i < 6; i++) army.Add(Make<Soldier>(Me, UnitKind.Spearman, at - Vector3.right * i * 2)); yield return Say(() => { foreach (var s in army) game.Orders.Give(s, new Errand { Deed = Deed.Attack, Who = foes, At = at, Text = "attack" }, false); }); Answers("-cry"); // eleven of them shout together
            yield return Say(() => { foreach (var s in army) game.Orders.Give(s, new Errand { Deed = Deed.Attack, Who = foes, At = at, Text = "attack" }, false); }); Answers("-fight"); // but not every time
            IEnumerator Say(System.Action give) { yield return new WaitForSecondsRealtime(.15f); heard.Clear(); give(); yield return null; yield return null; } void Answers(string end) { var said = heard.Where(h => h.name.StartsWith("de-") && h.at == null).ToList(); Assert.AreEqual(1, said.Count, string.Join(", ", heard.Select(h => h.name))); StringAssert.EndsWith(end, said[0].name); }
        }

        /// <summary>A town at work: one hears axes, picks, hammers and buckets, the sea and birds, and what happens in the fog stays silent.</summary>
        [UnityTest]
        public IEnumerator OneHearsATownAtWork()
        {
            yield return Settled(3); var home = Me.Hearth.transform.position; var at = Field(Me, 14, 30); Villager New(int i) => Make<Villager>(Me, UnitKind.Villager, at + Quaternion.Euler(0, i * 40, 0) * Vector3.forward * 4); ResourceNode Spawn(string model, ResourceKind k, int i, float much = 400) => game.AddNode(new NodeSpawn(model, k, game.Map.OnGround(at + Quaternion.Euler(0, i * 55, 0) * Vector3.forward * 11), much));
            var trees = game.Nodes.Where(n => n.Kind == ResourceKind.Wood && game.SameLand(n.Position, at)).OrderBy(n => Game.Flat(n.Position, at)).Take(2).ToList(); for (int i = 0; i < 4; i++) New(i).Gather(trees[i % 2]); var stone = Spawn(game.Nodes.First(n => n.Kind == ResourceKind.Stone && !n.Owner).name, ResourceKind.Stone, 1); for (int i = 4; i < 6; i++) New(i).Gather(stone);
            var well = Put(Me, BuildingKind.Well, 24, true); New(6).Gather(well.Source); var house = Put(Me, BuildingKind.House, 24); for (int i = 7; i < 9; i++) New(i).Build(house); var farm = Me.Age; Me.Reach(Age.Settlement); var field = Put(Me, BuildingKind.Farm, 30, true); New(9).Gather(field.Source); Run(4); heard.Clear(); yield return Watch(at, 14, 90); Report("town"); Expect("chop", "pick", "hammer"); Assert.IsTrue(Count("hoe") + Count("scythe") > 0, "the farm"); Assert.IsTrue(heard.Any(h => h.name.StartsWith("store")), "loads are put down");
            foreach (var (name, p) in heard) if (p is { } q && name is "chop" or "pick" or "hammer" && p is { } r) Assert.IsTrue(game.Fog.IsVisible(r), name + " in the fog");
            heard.Clear(); Sounds.Begin(); yield return Watch(home, 1.5f, 80); Expect("waves", "wind", "fire"); // the Hearth stands at the shore
            heard.Clear(); yield return Watch(Foe.Hearth.transform.position, 1, 60); foreach (var n in new[] { "chop", "pick", "hammer" }) Assert.AreEqual(0, Count(n), n + " can be heard on the other island");
        }
        void Report(string what) => Debug.Log($"PLAYTEST {what}: {string.Join(", ", heard.GroupBy(h => h.name).OrderByDescending(g => g.Count()).Select(g => g.Key + " x" + g.Count()))}");

        /// <summary>Swords, arrows, engines and falling walls.</summary>
        [UnityTest]
        public IEnumerator OneHearsABattle()
        {
            yield return Settled(4, CivKind.Germans, CivKind.Greeks); foreach (var p in game.Players) p.Reach(Age.Dominion); var at = Field(Me, 20, 60); game.Fog.Recalculate(Me, game.Players); var line = Vector3.right; for (int i = 0; i < 6; i++) { Make<Soldier>(Me, i % 3 == 0 ? UnitKind.Rider : UnitKind.Spearman, at + line * (i * 2.4f - 6) - Vector3.forward * 5).Hold(); Make<Soldier>(Foe, i % 3 == 0 ? UnitKind.Champion : UnitKind.Spearman, at + line * (i * 2.4f - 6) + Vector3.forward * 5); if (i < 3) { Make<Soldier>(Me, UnitKind.Archer, at + line * (i * 3 - 3) - Vector3.forward * 11); Make<Soldier>(Foe, UnitKind.Archer, at + line * (i * 3 - 3) + Vector3.forward * 11); } }
            foreach (var s in Me.Soldiers) s.AttackMove(at + Vector3.forward * 5); foreach (var s in Foe.Soldiers) s.AttackMove(at - Vector3.forward * 5); heard.Clear(); yield return Watch(at, 11, 55); Report("battle"); Expect("crossbow", "bow", "arrowhit"); Assert.Greater(Count("sword") + Count("shield") + Count("bronze") + Count("hit") + Count("scrape"), 8); Assert.IsTrue(heard.Any(h => h.name.EndsWith("-die") && h.at != null), "somebody falls"); Assert.IsTrue(heard.Any(h => h.name.StartsWith("de-") && h.at != null) || heard.Any(h => h.name.StartsWith("gr-") && h.at != null));
            foreach (var s in Me.Soldiers.Concat(Foe.Soldiers).ToList()) game.Died(s, null); Run(.2f); var wall = game.PlaceWall(Me, BuildingKind.Wall, at - line * 9, at + line * 9); Assert.IsNotEmpty(wall); Finish(wall); for (int i = 0; i < 2; i++) { At<Soldier>(Foe, UnitKind.Catapult, at + line * (i * 6 - 3) + Vector3.forward * 46).Assault(wall[i]); At<Soldier>(Foe, UnitKind.Ram, at + line * (i * 5 - 3) + Vector3.forward * 22).Assault(wall[i]); At<Soldier>(Foe, UnitKind.Ballista, at + line * (i * 6) + Vector3.forward * 24).Assault(wall[2]); }
            foreach (var w in wall) for (int i = 0; i < 3; i++) game.Blow(Foe.Soldiers.First(s => s.Kind == UnitKind.Ram), w, 60, 0); heard.Clear(); yield return Watch(at, 14, 70, 4); Report("siege"); Expect("catapult", "boulder", "ram", "ballista", "wheels", "alarmgermans"); if (wall.Any(w => !w)) Expect("fallstone"); Assert.IsTrue(heard.Any(h => h.name == "de-crier1-alarm"), "the crier calls to arms");
        }

        /// <summary>However many things happen at once, only a few of a kind can be heard, and never more than there are loudspeakers.</summary>
        [UnityTest]
        public IEnumerator OnlyAFewAtOnce()
        {
            yield return Settled(3); var at = Me.Hearth.transform.position; Rig.Look(30, 60); Rig.Focus(at, true); yield return null; yield return null; heard.Clear(); for (int i = 0; i < 200; i++) Sounds.At("sword", at); Assert.AreEqual(1, Count("sword"), "in the same moment");
            for (int i = 0; i < 40; i++) { Sounds.At("sword", at); Sounds.At("fallstone", at); yield return new WaitForSecondsRealtime(.02f); } Assert.Less(Count("sword"), 20); Assert.LessOrEqual(Count("fallstone"), 3); var all = Sounds.Current.GetComponents<AudioSource>(); Assert.LessOrEqual(all.Length, 45); Assert.LessOrEqual(all.Count(a => a.isPlaying), 32);
            heard.Clear(); Sounds.At("chop", at + Vector3.right * 400); Sounds.At("chop", Foe.Hearth.transform.position); Assert.AreEqual(0, Count("chop"), "too far away, or in the fog"); yield return new WaitForSecondsRealtime(.2f); Sounds.At("chop", at); Assert.AreEqual(1, Count("chop"));
        }

        /// <summary>News: people, buildings, improvements, ages, hunger, the gate, blessings and the end.</summary>
        [UnityTest]
        public IEnumerator TheNewsCanBeHeard()
        {
            yield return Settled(3, CivKind.Greeks, CivKind.Germans); var at = Me.Hearth.Doorstep; yield return Watch(at, .8f, 60); heard.Clear(); Sounds.Begin(); yield return Watch(at, .8f, 60); Assert.AreEqual(0, Count("built") + Count("ready"), "what was there before is no news"); heard.Clear();
            Make<Villager>(Me, UnitKind.Villager, at); yield return Watch(at, .6f); Expect("ready"); Assert.IsTrue(heard.Any(h => h.name.EndsWith("-born"))); Put(Me, BuildingKind.House, 24, true); yield return Watch(at, .6f); Expect("built"); Me.Learn(Upgrade.Boots); yield return Watch(at, .6f); Expect("better"); Me.Reach(Age.Settlement); yield return Watch(at, 4, 45, 1); Expect("agegreeks", "gr-crier1-age"); Foe.Reach(Age.Settlement); yield return Watch(at, .6f); Expect("notice");
            foreach (var k in new[] { ResourceKind.Food, ResourceKind.Water }) Me.Stock.Consume(k, 99999); heard.Clear(); Run(31); yield return Watch(at, 2, 45, 1); Expect("hungry", "gr-crier1-hunger"); heard.Clear(); Me.Reach(Age.Dominion); Put(Me, BuildingKind.Temple, 30, true); Rich(Me); foreach (var b in game.BlessingsOf(Me)) { Assert.IsTrue(game.Cast(Me, b, b is Blessing.Thunder ? at : b is Blessing.Storm ? Me.Hearth.transform.position + Me.Hearth.transform.forward * 60 : null), b.ToString()); Expect(b.ToString().ToLowerInvariant()); }
            var gate = Put(Me, BuildingKind.PalisadeGate, 40, true); var guard = Make<Soldier>(Me, UnitKind.Spearman, gate.transform.position + gate.transform.forward * 4); heard.Clear(); yield return Watch(gate.transform.position, 1, 45, 1); Expect("gateopen"); guard.MoveTo(at); yield return Watch(gate.transform.position, 6, 45, 3); Expect("gateclose");
            heard.Clear(); foreach (var b in Foe.Buildings.ToList()) game.Died(b, null); foreach (var s in Foe.Ships.ToList()) game.Died(s, null); Run(2); yield return Watch(at, 4, 45, 1); Expect("victory", "gr-crier1-victory");
        }

        /// <summary>Winter has sounds of its own: a sign for every season, the storm, steps in the snow, ice that sings, cracks and breaks, and a Hearth that goes out.</summary>
        [UnityTest]
        public IEnumerator TheWinterCanBeHeard()
        {
            winters = true; yield return Settled(3); game.Fog.Revealed = true; Rich(Me); var home = Me.Hearth.transform.position; var nav = game.Map.Nav; yield return Watch(home, .6f, 90); IEnumerator Go(float clock, float seconds, params string[] names) { game.TurnTo(clock); heard.Clear(); yield return Watch(home, seconds, 90); for (int i = 0; i < 20 && names.Any(n => n.Split('|').Sum(Count) == 0); i++) yield return Watch(home, .4f, 90); foreach (var n in names) if (!n.Contains('|')) Expect(n); }
            yield return Go(Year.Begins(1) - Balance.AutumnSeconds - 1, 1, "autumn"); yield return Go(Year.Begins(1) - 1, 1, "winter", "blizzard"); Assert.AreEqual(0, Count("icesong") + Count("greatwinter"));
            var men = Enumerable.Range(0, 6).Select(i => Make<Soldier>(Me, UnitKind.Spearman, Me.Hearth.Doorstep + Vector3.right * i)).ToList(); var far = Field(Me, 40, 90); foreach (var m in men) m.MoveTo(far); yield return Go(Year.Begins(2) + 24, 2.5f, "snowmarch", "icesong|icecrack"); Report("hard winter"); Assert.Greater(Count("icesong") + Count("icecrack"), 0, "the ice grows"); Assert.AreEqual(0, Count("march") + Count("bird") + Count("hen"));
            yield return Go(Year.Begins(2) + 142, 1, "icecrack"); Assert.AreEqual(0, Count("icebreak")); Vector3 deep = default; for (int i = 0; i < 900 && deep == default; i++) { var p = home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (15 + i * .1f); if (nav.IsIce(p) && game.Map.HeightAt(p) < -1.6f) deep = p; } Assert.AreNotEqual(default(Vector3), deep, "ice near the town");
            game.TurnTo(Year.Begins(2) + 178); Make<Soldier>(Me, UnitKind.Spearman, deep); yield return Go(Year.Begins(2) + 178.6f, 1.5f, "icebreak", "spring", "drown"); Report("thaw"); Assert.AreEqual(1, Count("icebreak"));
            yield return Go(Year.Begins(3) - 1, 1, "greatwinter"); Assert.AreEqual(0, Count("winter")); Me.Reach(Age.Dominion); Put(Me, BuildingKind.Temple, 30, true); Rich(Me); heard.Clear(); Assert.IsTrue(game.Cast(Me, Blessing.MartinsSummer, null)); Expect("martinssummer"); Me.Stock.Consume(ResourceKind.Wood, 1e6f); game.TurnTo(Year.Begins(3) + 200); Run(100, () => Me.Of(Stat.Mild) <= 0); yield return Watch(home, .6f, 90); heard.Clear(); Run(31, () => { Me.Stock.Consume(ResourceKind.Wood, 1e6f); return false; }); yield return Watch(home, .6f, 90); Expect("fadingfire");
        }

        /// <summary>One hears what a workshop makes, the sheep of the weaver, guests in a tavern, and a crowd when the mood turns.</summary>
        [UnityTest]
        public IEnumerator WorkshopsAndTheTavernCanBeHeard([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            goods = true; yield return Settled(3, civ, civ); game.Fog.Revealed = true; Rich(Me); Me.Reach(Age.Kingdom); foreach (var k in Balance.Goods) Me.Stock.Add(k, 500);
            foreach (var (kind, sounds) in new[] { (BuildingKind.Bakery, "bake|knead"), (BuildingKind.Brewery, civ == CivKind.Germans ? "stir" : "tread|stir"), (BuildingKind.Weaver, "weave|shear") })
            {
                var shop = Put(Me, kind, 26, true); for (int i = 0; i < 3; i++) Make<Villager>(Me, UnitKind.Villager, shop.Doorstep + Vector3.right * i).Gather(shop.Source); Run(6); heard.Clear(); for (int i = 0; i < 12 && (i < 1 || sounds.Split('|').Sum(Count) == 0 || kind == BuildingKind.Weaver && Count("baa") == 0); i++) yield return Watch(shop.transform.position, 3, 60);
                Report(shop.Title); Assert.Greater(sounds.Split('|').Sum(Count), 0, $"{shop.Title}: {sounds}"); if (kind == BuildingKind.Weaver) Expect("baa");
            }
            var inn = Put(Me, BuildingKind.Tavern, 26, true); Me.Stock.Add(ResourceKind.Drink, 2000); Run(Balance.MealSeconds * 2); heard.Clear(); for (int i = 0; i < 12 && Count("tavern") == 0; i++) yield return Watch(inn.transform.position, 2, 60); Expect("tavern");
        }

        /// <summary>Everybody can set how loud sounds and voices are, and at zero nothing is played at all.</summary>
        [UnityTest]
        public IEnumerator TheSlidersWork()
        {
            yield return Settled(3); var at = Me.Hearth.transform.position; Rig.Look(30, 60); Rig.Focus(at, true); yield return null; yield return null; int Playing(string part) => Sounds.Current.GetComponents<AudioSource>().Count(a => a.isPlaying && a.volume > 0 && a.clip.name.StartsWith(part)); Settings.Sounds = 0; Settings.Voices = 0; Settings.Save(); Sounds.At("chop", at); Sounds.Greet(new Entity[] { Me.Ship }); Assert.AreEqual(0, Playing("chop") + Playing("de-"));
            Settings.Sounds = 1; Settings.Voices = 1; Settings.Save(); yield return new WaitForSecondsRealtime(.3f); Sounds.At("fallstone", at); Sounds.Greet(new Entity[] { Me.Ship }); Assert.AreEqual(1, Playing("fallstone")); Assert.AreEqual(1, Playing("de-sailor1")); Settings.Load(); Assert.AreEqual(1, Settings.Sounds); Settings.Reset(); Assert.AreEqual(.7f, Settings.Sounds); Assert.AreEqual(.8f, Settings.Voices);
            Time.timeScale = 0; yield return null; yield return null; Assert.IsTrue(AudioListener.pause, "the world is silent in a pause"); Sounds.Here("click"); Assert.IsTrue(Sounds.Current.GetComponents<AudioSource>().Any(a => a.isPlaying && a.ignoreListenerPause && a.clip.name.StartsWith("click"))); Time.timeScale = 1; yield return null; yield return null; Assert.IsFalse(AudioListener.pause);
        }
    }

    /// <summary>The same with a real mouse: every click has its sound.</summary>
    public sealed class ClickSoundTests : InputBase
    {
        readonly List<string> heard = new(); void Hear(string name, Vector3? at) => heard.Add(name); [SetUp] public void Listen() { heard.Clear(); Sounds.Played += Hear; } [TearDown] public void StopListening() => Sounds.Played -= Hear;
        void Last(string start, string end = "") { var hit = heard.LastOrDefault(h => h.StartsWith(start) && h.EndsWith(end)); Assert.IsNotNull(hit, $"{start}...{end} is missing in: {string.Join(", ", heard)}"); heard.Clear(); }

        [UnityTest]
        public IEnumerator ClicksAndOrdersCanBeHeard()
        {
            var me = game.Human; var site = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(me.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, me.Ship.transform.position)).First(); Assert.IsTrue(me.Ship.Found(site)); for (int i = 0; i < 2000 && !(me.Hearth && me.Hearth.Complete); i++) game.Tick(.1f); foreach (var k in Balance.Resources) me.Stock.Add(k, 5000);
            var hearth = me.Hearth; yield return Show(hearth.transform.position, 90); heard.Clear(); yield return Click(At(hearth.transform.position + Vector3.up * 4)); Assert.AreEqual(hearth, controls.Selection.FirstOrDefault()); Last("at-hearth"); yield return null; yield return null;
            hearth.TrainVillager(); hearth.TrainVillager(); for (int i = 0; i < 600 && me.VillagerCount < 2; i++) game.Tick(.1f); var man = me.Villagers.First(); game.enabled = false; man.Stop(); yield return Show(man.transform.position, 40); heard.Clear(); yield return Click(At(man.transform.position + Vector3.up * 1.6f)); Assert.AreEqual(man, controls.Selection.FirstOrDefault()); Last("de-villager", "-select");
            var q = man.transform.position + (man.transform.position - hearth.transform.position).normalized * 7; yield return new WaitForSecondsRealtime(.1f); yield return Click(At(game.Map.OnGround(q)), MouseButton.Right); Last("de-villager", ""); yield return Press(Key.H); Last("at-hearth"); yield return Click(Middle(Find("Menu"))); Last("click"); yield return Press(Key.Escape);
            controls.Select(man); yield return new WaitForSecondsRealtime(.3f); me.Stock.Consume(ResourceKind.Wood, 99999); heard.Clear(); yield return Press(Key.Digit1); Last("no"); yield return new WaitForSecondsRealtime(.2f); me.Stock.Add(ResourceKind.Wood, 500); yield return Press(Key.Digit1); Last("click"); Assert.IsNotNull(controls.Placing);
        }
    }
}
