using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace HearthAndDominion.Tests
{
    /// <summary>A loaded match is the same match: every field, every order, and everything that follows.</summary>
    public sealed class SaveTests : MatchBase
    {
        IEnumerator Resume(byte[] data)
        {
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; var watch = Stopwatch.StartNew(); game.Resume(data); Debug.Log($"PLAYTEST resumed in {watch.ElapsedMilliseconds} ms"); Assert.IsTrue(game.Running);
        }
        byte[] Save(string what) { game.Fog.Recalculate(Me, game.Players); var watch = Stopwatch.StartNew(); var data = game.Save(); Debug.Log($"PLAYTEST saved {what} in {watch.ElapsedMilliseconds} ms, {data.Length / 1024} KB, {game.Nodes.Count} sources, {game.Players.Sum(p => p.Entities.Count)} people and buildings"); return data; }
        Dictionary<int, (Vector3 at, Quaternion turn, bool shown)> Places() => game.Players.Append(game.Wild).SelectMany(p => p.Entities).ToDictionary(e => e.Id, e => (e.transform.localPosition, e.transform.localRotation, e.Shown)); // those on board have a seat on the rocking deck
        void SamePlaces(Dictionary<int, (Vector3 at, Quaternion turn, bool shown)> before)
        {
            var now = Places(); CollectionAssert.AreEquivalent(before.Keys, now.Keys); foreach (var (id, a) in before) { var b = now[id]; Assert.Less((a.at - b.at).magnitude, .01f, $"place of {id}"); Assert.Less(Quaternion.Angle(a.turn, b.turn), .1f, $"direction of {id}"); }
            var wrong = before.Where(p => p.Value.shown != now[p.Key].shown).Select(p => By<Entity>(p.Key)).ToList(); Assert.LessOrEqual(wrong.Count, before.Count / 60, "seen before and hidden now, or the other way round: " + string.Join(", ", wrong.Select(e => $"{e.Owner.Name} {e.Title} {(e.Shown ? "shown" : "hidden")}")));
        }
        T By<T>(int id) where T : Entity => game.Players.Append(game.Wild).SelectMany(p => p.Entities).OfType<T>().Single(e => e.Id == id);

        /// <summary>The columns of a save by name, to say what exactly differs.</summary>
        static Dictionary<string, byte[]> Columns(byte[] data)
        {
            var r = new BinaryReader(new MemoryStream(data), Encoding.UTF8); var words = new string[r.ReadInt32()]; for (int i = 0; i < words.Length; i++) words[i] = r.ReadString(); var result = new Dictionary<string, byte[]>();
            int Number() { int n = 0, shift = 0; while (true) { byte b = r.ReadByte(); n |= (b & 127) << shift; if (b < 128) return n; shift += 7; } }
            void Table(int k) { for (int left = Number(); left > 0; left--) { string key = words[Number() - 1]; result[$"{k} {key}"] = r.ReadBytes(r.ReadInt32()); } }
            Number(); r.ReadBoolean(); Table(0); int tables = r.ReadInt32(); for (int k = 1; k <= tables; k++) Table(k); result["camera"] = r.ReadBytes((int)(r.BaseStream.Length - r.BaseStream.Position)); return result;
        }
        /// <summary>Places are compared by Places, because turning a thing rounds the last digit; the camera is only there one frame later.</summary>
        static void Same(byte[] a, byte[] b)
        {
            if (a.SequenceEqual(b)) return; var x = Columns(a); var y = Columns(b); var wrong = x.Keys.Union(y.Keys).Where(k => !x.TryGetValue(k, out var p) || !y.TryGetValue(k, out var q) || !p.SequenceEqual(q)).Where(k => !k.Contains("Skeleton.Units") && k != "camera").ToList(); if (wrong.Count > 0) Assert.Fail($"{wrong.Count} of {x.Count} fields differ: {string.Join(", ", wrong.Take(25))}");
        }

        [Test] public void NoFieldIsForgotten() => Assert.IsEmpty(Game.UnsavableFields(), "mark these fields with [Unsaved], or teach SavedType their type");

        [Test]
        public void DiceGoOn() { var a = new Dice(7); for (int i = 0; i < 50; i++) { a.Next(9); a.NextDouble(); } var plain = new System.Random(7); for (int i = 0; i < 50; i++) { plain.Next(9); plain.NextDouble(); } for (int i = 0; i < 20; i++) Assert.AreEqual(plain.Next(1000), a.Next(1000)); }

        static string Sum(Game g) => string.Join(" | ", g.Players.Select(p => $"{p.Age}, {p.People} people, {p.Buildings.Count()} buildings, {p.Soldiers.Count()} troops, {p.Upgrades.Count} improvements"));

        [UnityTest]
        public IEnumerator AWholeMatchGoesOn([Values(3, 5)] int seed)
        {
            yield return Load(seed, true, Civs[seed % 2], Civs[(seed + 1) % 2]); while (game.Clock < 60 * 17) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; }
            Run(.3f); var places = Places(); var data = Save("a match of 17 minutes"); Debug.Log($"PLAYTEST {places.Count(p => p.Value.shown)} shown, of the rival {Foe.Entities.Count(e => e.Shown)}"); float clock = game.Clock; string then = Sum(game); var stock = Balance.Resources.Select(k => Foe.Stock[k]).ToList(); Run(60); string later = Sum(game); var stockLater = Balance.Resources.Select(k => Foe.Stock[k]).ToList(); int people = Foe.People;

            yield return Resume(data); Assert.AreEqual(clock, game.Clock); Assert.AreEqual(then, Sum(game)); for (int i = 0; i < stock.Count; i++) Assert.AreEqual(stock[i], Foe.Stock[Balance.Resources[i]]); Same(data, Save("again")); SamePlaces(places);
            Run(60); Debug.Log($"PLAYTEST one minute later: {later}  ||  loaded: {Sum(game)}  ||  stock {string.Join(" ", stockLater.Select(s => s.ToString("0")))} / {string.Join(" ", Balance.Resources.Select(k => Foe.Stock[k].ToString("0")))}"); Assert.AreEqual(people, Foe.People, 4, "the rival goes on in the same way");
            while (game.Clock < 60 * 25 && game.Winner == null) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; } Debug.Log($"PLAYTEST at 25 minutes: {Sum(game)}, {string.Join("; ", game.Computers.Select(c => c.Mood))}"); foreach (var p in game.Players) if (!p.Defeated && game.Winner == null) Assert.Greater(p.People, 12, "both live on");
        }

        /// <summary>The sea is frozen, an army stands on the ice, a ship is stuck in it, and the farmers cut wood. Everything goes on, also when the ice breaks later.</summary>
        [UnityTest]
        public IEnumerator AWinterGoesOn([Values(2, 3)] int winter)
        {
            winters = true; yield return Settled(3); Calm(); Me.Reach(Age.Stronghold); game.Fog.Revealed = true; var farm = Put(Me, BuildingKind.Farm, 26, true); var men = Enumerable.Range(0, 3).Select(_ => Make<Villager>(Me, UnitKind.Villager, farm.Doorstep)).ToList(); foreach (var v in men) v.Gather(farm.Source); Run(3); game.TurnTo(Year.Begins(winter)); Run(20); game.TurnTo(Year.Begins(winter) + 85); Run(.3f); var nav = game.Map.Nav; Assert.IsTrue(nav.Frozen);
            var away = Me.Ship.transform.position - Me.Home.transform.position; away.y = 0; var troops = Enumerable.Range(0, 5).Select(i => Make<Soldier>(Me, UnitKind.Spearman, Me.Ship.transform.position + away.normalized * (8 + 2 * i))).ToList(); foreach (var t in troops.Take(3)) t.MoveTo(farm.Doorstep); Run(1); Assert.IsTrue(Me.Ship.Stuck); Assert.IsTrue(troops.TrueForAll(t => t.transform.position.y > 0), "they stand on the ice");
            string State() => $"{game.Year.Season} {game.Year.Winter} {game.Year.Ice:0.0} {game.Map.Nav.Frozen} {game.Map.Nav.Reach:0.0} {Me.Ship.Stuck} {string.Join(",", Me.Entities.OfType<Unit>().Select(u => u.Id + Doing(u) + (u is Villager { Plot: { } plot } ? plot.Id : 0)))} {Me.MealNeed(ResourceKind.Wood):0.0} {game.BlessingsOf(Me).Count()}"; string now = State(); var data = Save("a winter"); var places = Places(); Run(20); string later = State(); int farmId = farm.Id;
            yield return Resume(data); Assert.IsTrue(game.Setup.Winters); Same(data, Save("again")); SamePlaces(places); Assert.AreEqual(now, State()); Run(20); Assert.AreEqual(later, State()); if (winter == 3) yield break; var heard = new List<string>(); game.Message += heard.Add; Assert.IsTrue(Run(120, () => !game.Map.Nav.Frozen)); Assert.IsTrue(heard.Any(h => h.Contains("The ice is getting thin")), string.Join(" | ", heard)); Assert.IsTrue(Run(60, () => By<Building>(farmId).Source.Workers == 3), "the farmers come back"); Assert.IsFalse(Me.Ship.Stuck);
        }

        /// <summary>People who kneel, one who is still on the way, a patron who helps and the next one who is just about to.</summary>
        [UnityTest]
        public IEnumerator PrayersGoOn()
        {
            yield return Settled(3); Calm(); Me.Reach(Age.Stronghold); var temple = Put(Me, BuildingKind.Temple, 26, true); var men = Enumerable.Range(0, 9).Select(_ => Make<Villager>(Me, UnitKind.Villager, temple.Doorstep)).ToList(); foreach (var v in men) v.Gather(game.FindNode(Me, ResourceKind.Wood, v.transform.position, 300)); Run(1); foreach (var v in men.Take(6)) Assert.IsTrue(v.Pray(temple)); Assert.IsTrue(Run(150, () => Me.Grace > 1.4f), "grace grows: " + Me.Grace);
            var far = Make<Villager>(Me, UnitKind.Villager, Field(Me, 6, 60)); far.Pray(temple); Run(.3f); Assert.IsFalse(far.IsPraying); string State() => $"{Me.Grace:0.000} {Me.Patrons} {Me.Prayers()} {Me.Prayers(true)} {Me.FaithRate:0.000} {Me.Of(Stat.Work):0.000} {string.Join(",", temple.Congregation.Select(u => u.Id + Doing(u)))}"; string now = State(); int templeId = temple.Id, farId = far.Id, first = men[0].Id; var data = Save("a congregation"); var places = Places(); Run(20); string later = State(); Assert.AreNotEqual(now, later);
            yield return Resume(data); Same(data, Save("again")); SamePlaces(places); temple = By<Building>(templeId); Assert.AreEqual(now, State()); Run(20); Assert.AreEqual(later, State()); Assert.IsTrue(By<Villager>(farId).IsPraying || By<Villager>(farId).IsMoving); var back = By<Villager>(first); Assert.IsTrue(back.Rise()); Run(.5f); Assert.AreEqual(ResourceKind.Wood, back.GatheringKind, "remembers the work: " + back.Status);
        }

        [UnityTest]
        public IEnumerator EveryKindOfWorkGoesOn()
        {
            yield return Settled(3); foreach (var p in game.Players) p.Reach(Age.Kingdom); var controls = Object.FindAnyObjectByType<Controls>(); var rig = Object.FindAnyObjectByType<RtsCamera>(); yield return null;
            var temple = Put(Me, BuildingKind.Temple, 28, true); var barracks = Put(Me, BuildingKind.Barracks, 28, true); var smithy = Put(Me, BuildingKind.Smithy, 28, true); var farm = Put(Me, BuildingKind.Farm, 28, true); var well = Put(Me, BuildingKind.Well, 24, true); var dock = Put(Me, BuildingKind.Dock, 30, true); var hut = Put(Me, BuildingKind.FisherHut, 30, true); var house = Put(Me, BuildingKind.House, 26); var burning = Put(Me, BuildingKind.Storehouse, 26, true); var lodge = Put(Me, BuildingKind.ForesterLodge, 30, true);
            var door = Me.Home.Doorstep; Villager Man() => Make<Villager>(Me, UnitKind.Villager, door); var cutter = Man(); var farmer = Man(); var builder = Man(); var fisher = Man(); var drawer = Man(); var tree = game.FindNode(Me, ResourceKind.Wood, door, 300); cutter.Gather(tree); farmer.Gather(farm.Source); fisher.Gather(hut.Source); drawer.Gather(well.Source); Assert.IsTrue(barracks.Train(UnitKind.Spearman) && barracks.Train(UnitKind.Spearman)); Assert.IsTrue(smithy.Make(Upgrade.Blades1)); barracks.RallyPoint = Field(Me, 10);
            Assert.IsTrue(Run(120, () => tree.Felled), "the tree falls"); builder.Build(house); Run(4); float built = house.Progress; Assert.Greater(built, 0); Assert.IsFalse(house.Complete);
            // orders that wait: gather, then walk
            controls.Select(builder); var second = game.FindNode(Me, ResourceKind.Wood, house.transform.position, 300, tree); controls.Command(null, second, second.transform.position, false, true); var goal = Field(Me, 8, 30); controls.Command(null, null, goal, false, true); Assert.AreEqual(2, builder.Errands.Count);
            // a monk with a relic, someone who was won over, a ship with troops and goods, a hurt building, arrows in the air, a dead deer, a sapling
            var monk = Make<Monk>(Me, UnitKind.Monk, door); game.Relics[0].Drop(monk.transform.position + Vector3.right * 2); monk.Fetch(game.Relics[0]); Assert.IsTrue(Run(5, () => monk.Carrying), "takes the relic");
            var won = Make<Soldier>(Foe, UnitKind.Spearman, Foe.Home.Doorstep); game.Convert(won, Me); Run(.2f); Assert.AreSame(Me, won.Owner); Assert.AreSame(Foe.Info(UnitKind.Spearman), won.Info);
            game.Map.Nav.Nearest(dock.transform.position + dock.transform.forward * 40, true, 60, out var water); var boat = Make<Ship>(Me, UnitKind.Transport, water); var crew = Enumerable.Range(0, 3).Select(_ => Make<Soldier>(Me, UnitKind.Archer, door)).ToList(); foreach (var c in crew) boat.TakeAboard(c); boat.Stow(ResourceKind.Gold, 90); Assert.IsTrue(boat.Land(Foe.Home.Doorstep + Vector3.right * 20), "sets out");
            burning.Hurt(burning.MaxHealth * .5f, won); Me.Bless(new[] { new Perk(Stat.Work, 1.2f) }, 200); var deer = game.Herds.First(h => h.Kind == AnimalKind.Deer).Members[0]; deer.Hurt(9999, null); Run(.2f); var target = Make<Soldier>(Foe, UnitKind.Champion, Foe.Home.Doorstep); int carcasses = game.Nodes.Count(n => n.IsCarcass); Assert.Greater(carcasses, 0);
            barracks.Train(UnitKind.Spearman); var free = Field(Me, 6, 34); var sapling = game.AddNode(new NodeSpawn("Oak", ResourceKind.Wood, free, 50), .3f); game.Shoot(won, target.transform.position + Vector3.right * 30, target, 5, "Arrow"); game.Shoot(won, target.transform.position + Vector3.right * 40, target, 5, "Flame", .5f); game.Tick(.05f); int flying = game.ShotsInAir; Assert.GreaterOrEqual(flying, 2);
            controls.Select(cutter, farmer); rig.Look(70, 60, -18); rig.Focus(farm.transform.position, true); foreach (var i in Enumerable.Range(0, 3)) yield return null;
            int sources = game.Nodes.Count, decks = 0; for (int i = 0; i < 60; i++) if (game.OnDeck(hut.Doorstep + hut.transform.forward * i * .3f, out _)) decks++; float height = game.Map.HeightAt(temple.transform.position), making = smithy.MakeProgress, training = barracks.TrainProgress, treeLeft = tree.Amount, wear = game.World.Paths.At(door); int queued = barracks.Queued, plenty = Me.Villagers.Count(), trees = game.World.Forest.Count; string status = $"{cutter.Status}/{farmer.Status}/{builder.Status}/{fisher.Status}/{drawer.Status}/{monk.Status}/{boat.Status}"; var treeAt = tree.Position; var pivot = rig.Pivot; var seat = crew[1].transform.localPosition; float meal = Me.NextMeal;
            burning.Ignite(-1); int cutterId = cutter.Id, farmerId = farmer.Id, builderId = builder.Id, monkId = monk.Id, boatId = boat.Id, wonId = won.Id, houseId = house.Id, burningId = burning.Id, smithyId = smithy.Id, barracksId = barracks.Id, templeId = temple.Id, farmId = farm.Id, targetId = target.Id, seatId = crew[1].Id, fisherId = fisher.Id, drawerId = drawer.Id;
            var data = Save("a busy town"); var places = Places();

            yield return Resume(data); Same(data, Save("again")); SamePlaces(places); controls = Object.FindAnyObjectByType<Controls>(); rig = Object.FindAnyObjectByType<RtsCamera>(); cutter = By<Villager>(cutterId); farmer = By<Villager>(farmerId); builder = By<Villager>(builderId); fisher = By<Villager>(fisherId); drawer = By<Villager>(drawerId); monk = By<Monk>(monkId); boat = By<Ship>(boatId); won = By<Soldier>(wonId); house = By<Building>(houseId); burning = By<Building>(burningId); smithy = By<Building>(smithyId); barracks = By<Building>(barracksId); temple = By<Building>(templeId); farm = By<Building>(farmId); target = By<Soldier>(targetId); tree = game.Nodes.Single(n => n.Position == treeAt);
            Assert.AreEqual(status, $"{cutter.Status}/{farmer.Status}/{builder.Status}/{fisher.Status}/{drawer.Status}/{monk.Status}/{boat.Status}"); Assert.AreEqual(sources, game.Nodes.Count); Assert.AreEqual(plenty, Me.Villagers.Count()); Assert.AreEqual(trees, game.World.Forest.Count, "the forest is complete"); Assert.AreEqual(height, game.Map.HeightAt(temple.transform.position), "the ground is level again"); Assert.AreEqual(wear, game.World.Paths.At(Me.Home.Doorstep)); Assert.AreEqual(meal, Me.NextMeal); Assert.AreEqual(1.2f, Me.Of(Stat.Work) / game.Foe().Of(Stat.Work), .5f); Assert.IsTrue(Me.Blessed);
            Assert.AreEqual(built, house.Progress, .2f); Assert.IsFalse(house.Complete); Assert.IsTrue(house.Settled, "no stone of a building site falls a second time"); Assert.AreEqual(making, smithy.MakeProgress); Assert.AreEqual(training, barracks.TrainProgress); Assert.AreEqual(queued, barracks.Queued); Assert.IsTrue(tree.Felled); Assert.AreEqual(treeLeft, tree.Amount); Assert.AreEqual(flying, game.ShotsInAir); Assert.AreEqual(carcasses, game.Nodes.Count(n => n.IsCarcass)); Assert.AreEqual(2, builder.Errands.Count);
            var hutAgain = Me.Buildings.Single(b => b.Kind == BuildingKind.FisherHut); int again = 0; for (int i = 0; i < 60; i++) if (game.OnDeck(hutAgain.Doorstep + hutAgain.transform.forward * i * .3f, out _)) again++; Assert.AreEqual(decks, again, "the pier can be walked on"); Assert.IsTrue(monk.Carrying && monk.Carrying.Carrier == monk); Assert.AreSame(Me, won.Owner); Assert.AreSame(Foe.Info(UnitKind.Spearman), won.Info, "keeps the weapons of the old people");
            Assert.AreEqual(3, boat.Passengers.Count); var sitting = By<Soldier>(seatId); Assert.AreSame(boat, sitting.Aboard); Assert.IsFalse(sitting.Present); Assert.IsTrue(sitting.transform.IsChildOf(boat.transform)); Assert.Less((sitting.transform.localPosition - seat).magnitude, .01f); Assert.AreEqual(90, boat.Hold[ResourceKind.Gold]); Assert.AreEqual(.5f, burning.Life, .02f); Assert.AreEqual(Balance.NewFire, burning.Fire); Assert.Greater(burning.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("RoofFire")), 0, "it still burns");
            yield return null; CollectionAssert.AreEquivalent(new Entity[] { cutter, farmer }, controls.Selection); Assert.Less(Game.Flat(pivot, rig.Pivot), .1f); Assert.AreEqual(60, rig.Distance, .1f); Assert.AreEqual(70, rig.Yaw, .1f); Assert.AreEqual(-18, rig.Tilt, .1f);

            // and now all of it is brought to an end
            float health = target.Life, gold = Me.Stock[ResourceKind.Gold]; Run(2.5f); Assert.Less(target.Life, health, "the arrows hit"); Assert.AreEqual(0, game.ShotsInAir); Assert.IsTrue(Run(120, () => temple.Relics.Count > 0), "the relic comes home: " + monk.Status);
            Assert.IsTrue(Run(120, () => house.Complete), "the house is finished"); Assert.IsTrue(Run(60, () => builder.GatheringKind == ResourceKind.Wood), "then the queue goes on: " + builder.Status); Assert.AreEqual(1, builder.Errands.Count); Assert.IsTrue(Run(120, () => Me.Upgrades.Contains(Upgrade.Blades1))); Assert.IsTrue(Run(120, () => Have(Me, UnitKind.Spearman) >= 3), "both spearmen arrive"); Assert.IsTrue(Run(400, () => !tree || tree.Amount <= 0), "the tree is cut up"); Assert.IsTrue(Run(400, () => boat.Passengers.Count == 0), "the troops land: " + boat.Status);
            foreach (var v in new[] { farmer, fisher }) Assert.AreEqual(ResourceKind.Food, v.GatheringKind, v.Status); Assert.AreEqual(ResourceKind.Water, drawer.GatheringKind);
        }

        /// <summary>A burning town: how large every fire is and when it grows, who runs with a bucket, and what is in it.</summary>
        [UnityTest]
        public IEnumerator AFireGoesOn()
        {
            yield return Settled(3); Calm(); foreach (var p in game.Players) p.Reach(Age.Stronghold); int far = 0; float Off(Building b, Building w) => Mathf.Abs(Game.Flat(b.transform.position, w.transform.position) - 40); var well = Put(Me, BuildingKind.Well, 24, true); var houses = Enumerable.Range(0, 4).Select(_ => Put(Me, BuildingKind.House, 26, true)).ToList().OrderBy(h => Game.Flat(h.transform.position, well.transform.position)).ToList(); var temple = Put(Me, BuildingKind.Temple, 30, true); while (Off(temple, well) > 6) { game.Demolish(temple); temple = Put(Me, BuildingKind.Temple, 24 + 3 * ++far, true); }
            for (int i = 0; i < 4; i++) Make<Villager>(Me, UnitKind.Villager, well.transform.position).Gather(well.Source); var guard = Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); guard.Hold(); Run(6); houses[0].Ignite(-1); temple.Ignite(-1); Assert.IsTrue(guard.Douse(temple, true)); Run(5.3f); houses[1].Ignite(Foe.Index); Run(4.2f); foreach (int archer in new[] { 77, 78 }) houses[2].Singe(archer, Foe);
            string State() => string.Join(", ", Me.Buildings.Where(b => b != well).Select(b => $"{b.Title} {b.Fire}/{b.Helpers.Count}/{b.Volley}")) + " | " + string.Join(", ", Me.Entities.OfType<Unit>().Select(Doing)) + $" | {Me.Stock[ResourceKind.Water]:0} L"; string now = State(); Debug.Log($"PLAYTEST distances to the well: {string.Join(", ", Me.Buildings.Select(b => $"{b.Title} {Game.Flat(b.transform.position, well.transform.position):0}"))}"); Assert.Greater(Me.Buildings.Sum(b => b.Helpers.Count), 2, now); Assert.AreEqual(2, houses[2].Volley);
            var data = Save("a burning town"); int wellId = well.Id, guardId = guard.Id; Run(12); string later = State(); Run(60);

            yield return Resume(data); Same(data, Save("again")); int all = Me.Buildings.Count(); well = By<Building>(wellId); guard = By<Soldier>(guardId); Assert.AreEqual(now, State()); foreach (var b in Me.Buildings) Assert.AreEqual(b.Burning, b.GetComponentsInChildren<Transform>().Any(t => t.name.StartsWith("RoofFire")), b.Title); Run(12); Debug.Log($"PLAYTEST fires 12 s later: {later}  ||  loaded: {State()}"); Assert.AreEqual(later.Split('|')[0], State().Split('|')[0], "the same fires a little later");
            Assert.IsTrue(Run(200, () => !Me.Buildings.Any(b => b.Burning)), "all of them are put out: " + State()); Assert.AreEqual(all, Me.Buildings.Count(), "no house is lost"); Run(40); Assert.IsTrue(guard.IsIdle && guard.Holds, guard.Status); Assert.AreEqual(4, Me.Gatherers(ResourceKind.Water), State());
        }

        [UnityTest]
        public IEnumerator ASiegeGoesOn()
        {
            yield return Siege(4); Run(3); var data = Save("a siege"); var places = Places(); string Tell() => string.Join(", ", game.Players.SelectMany(p => p.Soldiers).OrderBy(s => s.Id).Select(s => $"{s.Id} {s.Status} {s.OnTop} {s.PostAt} {(s.Wall ? s.Wall.Id : 0)} {(s.Bound ? s.Bound.Id : 0)} {(s.Docked ? s.Docked.Id : 0)}")); string who = Tell(); int alive() => game.Players.Sum(p => p.Soldiers.Count()); Run(25); int later = alive();
            yield return Resume(data); Same(data, Save("again")); SamePlaces(places); Assert.AreEqual(who, Tell()); Assert.IsTrue(Me.Soldiers.Any(s => s.OnTop) && Foe.Soldiers.Any(s => s.Docked)); foreach (var s in Me.Soldiers.Where(s => s.OnTop)) Assert.Contains(s, s.Wall.Guards.ToList(), "the wall knows its people"); Run(25); Assert.AreEqual(later, alive(), 3, "and goes on in much the same way");
        }

        [UnityTest]
        public IEnumerator TheFirstMinuteAtSea()
        {
            yield return Load(4); var site = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(Me.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, Me.Ship.transform.position)).First(); Assert.IsTrue(Me.Ship.Found(site)); Run(3);
            var data = Save("the start"); var places = Places(); yield return Resume(data); Same(data, Save("again")); SamePlaces(places); Assert.AreSame(Me.Stock, Me.Ship.Hold, "the ship still carries everything"); Assert.IsTrue(Me.Ship.IsFounding); Assert.IsTrue(Run(200, () => Me.Hearth && Me.Hearth.Complete), "founds the Hearth after loading: " + Me.Ship.Status); Assert.IsTrue(Run(60, () => Me.Ship.IsUnloading), "and unloads: " + Me.Ship.Status);
        }

        // ---------- files ----------
        static SavedGame Head(string name) => new() { Name = name, Clock = 754, Human = CivKind.Greeks, Rival = CivKind.Germans, Difficulty = Difficulty.Hard, Age = Age.Stronghold, People = 23, Picture = new byte[] { 1, 2, 3 } };
        static SavedGame Put(string name, byte[] match) { Saves.Write(Head(name), match); Saves.Finish(); Assert.IsTrue(Saves.Finished(out var s, out var problem)); Assert.IsNull(problem); return Saves.All().Single(o => o.Name == s.Name); }
        [SetUp] public void Clean() { foreach (var s in Saves.All()) Saves.Delete(s); while (Saves.Finished(out _, out _)) { } }

        [Test]
        public void FilesKeepWhatTheyGet()
        {
            StringAssert.Contains("test-saves", Saves.Folder, "never the folder of the player"); var match = Enumerable.Range(0, 90000).Select(i => (byte)(i * i % 251)).ToArray(); var s = Put("My town, 5", match); Assert.AreEqual("My town, 5", s.Name); Assert.AreEqual(754, s.Clock); Assert.AreEqual(Age.Stronghold, s.Age); Assert.AreEqual(Difficulty.Hard, s.Difficulty); Assert.AreEqual(23, s.People); Assert.AreEqual(3, s.Picture.Length); Assert.Less((System.DateTime.Now - s.When).TotalMinutes, 2);
            Assert.IsTrue(Saves.Read(s, out var back, out _)); CollectionAssert.AreEqual(match, back); Put("My town, 5", new byte[] { 9 }); Assert.AreEqual(1, Saves.All().Count, "replaced"); Assert.IsTrue(Saves.Read(Saves.All()[0], out back, out _)); Assert.AreEqual(1, back.Length); Assert.AreEqual(1, Directory.GetFiles(Saves.Folder).Length, "no drafts are left");
            Assert.AreEqual("etcpasswd", Saves.Clean("../../etc/passwd")); Assert.AreEqual("", Saves.Clean(" ../ ")); Assert.LessOrEqual(Saves.Clean(new string('x', 99)).Length, 40); Assert.AreEqual("Müllers Dorf", Saves.Clean("Müllers* Dorf?"));
            var names = new List<string>(); for (int i = 0; i < 4; i++) { string n = Saves.NextAutosave(); names.Add(n); Put(n, match); System.Threading.Thread.Sleep(15); } CollectionAssert.AreEqual(new[] { "Autosave 1", "Autosave 2", "Autosave 3", "Autosave 1" }, names); Assert.AreEqual("Autosave 1", Saves.All()[0].Name, "the newest first");
        }

        [Test]
        public void BadFilesAreRefused()
        {
            var good = Put("Good", new byte[5000]); var bytes = File.ReadAllBytes(good.Path); void Write(string name, byte[] data) => File.WriteAllBytes(Path.Combine(Saves.Folder, name + ".save"), data); SavedGame Get(string name) => Saves.All().Single(s => s.Name == name);
            Write("Empty", new byte[0]); Write("Noise", Enumerable.Range(0, 3000).Select(i => (byte)(i * 7)).ToArray()); foreach (var n in new[] { "Empty", "Noise" }) { StringAssert.Contains("damaged", Get(n).Problem); Assert.IsFalse(Saves.Read(Get(n), out _, out _)); }
            var older = (byte[])bytes.Clone(); older[8] = 1; Write("Older", older); StringAssert.Contains("before buildings stood on squares", Get("Older").Problem); File.Delete(Get("Older").Path); var newer = (byte[])bytes.Clone(); newer[8] = 99; Write("Newer", newer); StringAssert.Contains("newer version", Get("Newer").Problem); var later = Get("Newer"); Assert.IsFalse(Saves.Read(later, out _, out var why)); StringAssert.Contains("newer version", why);
            File.Delete(good.Path); Assert.IsFalse(Saves.Read(good, out _, out why)); StringAssert.Contains("gone", why); var flipped = (byte[])bytes.Clone(); flipped[^3] ^= 64; Write("Good", flipped); Assert.IsNull(Get("Good").Problem, "the front is fine"); Assert.IsFalse(Saves.Read(Get("Good"), out var match, out why)); Assert.IsNull(match); StringAssert.Contains("damaged", why); Write("Good", bytes.Take(bytes.Length - 9).ToArray()); Assert.IsFalse(Saves.Read(Get("Good"), out _, out why)); StringAssert.Contains("damaged", why);
            // the folder cannot be made: the player hears about it, and nothing breaks
            string before = Saves.Folder; Saves.Folder = Path.Combine(good.Path, "inside a file"); Saves.Write(Head("Nowhere"), new byte[9]); Saves.Finish(); Assert.IsTrue(Saves.Finished(out _, out var problem)); Assert.IsNotNull(problem); Saves.Folder = before;
        }

        [UnityTest]
        public IEnumerator AMatchFromOtherIslandsIsRefused()
        {
            yield return Load(6); var data = Save("the start"); game.Map.Sample[7] += 3; var other = Save("other land"); yield return SceneManager.LoadSceneAsync("Game"); yield return null; Game.Pending = other; LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Loading failed")); yield return SceneManager.LoadSceneAsync("Game"); for (int i = 0; i < 6; i++) yield return null;
            game = Object.FindAnyObjectByType<Game>(); Assert.IsFalse(game.Running, "back in the start menu"); var hud = Object.FindAnyObjectByType<Hud>(); Assert.IsTrue(hud.Blocking); Assert.IsNull(Game.Pending); Assert.IsNull(Game.LoadProblem, "the menu has shown it"); Game.Pending = data; yield return SceneManager.LoadSceneAsync("Game"); for (int i = 0; i < 3; i++) yield return null; game = Object.FindAnyObjectByType<Game>(); Assert.IsTrue(game.Running); Assert.IsFalse(Object.FindAnyObjectByType<Hud>().Blocking);
        }
    }

    static class Rivals { public static Player Foe(this Game g) => g.Players[1]; }
}
