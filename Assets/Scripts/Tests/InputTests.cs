using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Mouse = UnityEngine.InputSystem.Mouse;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace HearthAndDominion.Tests
{
    /// <summary>Plays the opening with a virtual mouse and keyboard, the way a person does.</summary>
    public sealed class InputTests : InputBase
    {
        protected override bool StartsAtOnce => TestContext.CurrentContext.Test.MethodName != nameof(MenuStartsAMatch);

        [UnityTest]
        public IEnumerator OpeningWithMouseAndKeyboard()
        {
            var me = game.Human; var start = me.Ship.transform.position; var site = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(start, s.Anchorage)).OrderBy(s => Vector3.Distance(s.Anchorage, start)).First();
            yield return Show(site.Anchorage); yield return Click(At(site.Anchorage), MouseButton.Right); Assert.IsTrue(me.Ship.IsMoving, "right click sails the ship"); Assert.Less(Game.Flat(me.Ship.Destination, site.Anchorage), 12, "to the clicked place");
            Run(90); yield return Show(site.Position); yield return Press(Key.Digit1); Assert.AreEqual(BuildingKind.Hearth, controls.Placing, "1 starts placing the Hearth");
            yield return Point(At(site.Position)); yield return Click(At(site.Position)); Assert.IsNull(controls.Placing, "placing is done: " + controls.PlacementHint); Assert.IsTrue(me.Ship.IsFounding || me.Hearth, "the ship founds the Hearth"); Run(60); Assert.IsTrue(me.Hearth && me.Hearth.Complete, "the Hearth stands");

            yield return Show(me.Hearth.transform.position); yield return Click(At(me.Hearth.transform.position + Vector3.up * 3)); Assert.AreSame(me.Hearth, controls.Selection.SingleOrDefault(), "a click selects the Hearth");
            for (int i = 0; i < 3; i++) yield return Press(Key.Digit1); Assert.AreEqual(3, me.Hearth.Queued + me.VillagerCount, "1 creates villagers"); Run(30); Assert.AreEqual(3, me.VillagerCount);
            foreach (var v in me.Villagers) v.MoveTo(me.Hearth.Doorstep - me.Hearth.transform.forward * 9 + me.Hearth.transform.right * 4 * me.Villagers.ToList().IndexOf(v)); Run(8);
            var mid = me.Villagers.ElementAt(1).transform.position; yield return Show(mid, 60); var points = me.Villagers.Select(v => At(v.transform.position + Vector3.up)).ToList(); var min = points.Aggregate(Vector2.Min) - Vector2.one * 14; var max = points.Aggregate(Vector2.Max) + Vector2.one * 14;
            yield return Point(min); yield return Point(min, MouseButton.Left); yield return Point(max, MouseButton.Left); yield return Point(max); Assert.AreEqual(3, controls.SelectedVillagers.Count(), "a box selects the villagers");
            var tree = game.FindNode(me, ResourceKind.Wood, mid, 300); Assert.IsNotNull(tree); yield return Show(tree.transform.position, 50); yield return Click(At(tree.transform.position + Vector3.up * 3), MouseButton.Right); Assert.Greater(me.Gatherers(ResourceKind.Wood), 0, $"right click on a tree gathers wood, but they are: {string.Join(", ", me.Villagers.Select(v => v.Status))}, hovering {controls.HoverText}");

            Vector3? spot = null; for (int i = 0; i < 400 && spot == null; i++) { var q = game.Map.OnGround(me.Hearth.transform.position + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (24 + i * .1f)); if (game.CanPlace(me, BuildingKind.House, q, out _)) spot = q; }
            yield return Show(spot.Value); yield return Press(Key.Digit1); Assert.AreEqual(BuildingKind.House, controls.Placing, "1 starts placing a house"); yield return Click(At(spot.Value)); Assert.IsTrue(me.Buildings.Any(b => b.Kind == BuildingKind.House), "a click places it: " + controls.PlacementHint); Run(60); Assert.AreEqual(10, me.Housing, "villagers build it");

            float before = Vector3.Distance(cam.transform.position, rig.Pivot); InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(Screen.width / 2f, Screen.height / 2f), scroll = new Vector2(0, -120) }); for (int i = 0; i < 20; i++) yield return null; Assert.AreNotEqual(before, Vector3.Distance(cam.transform.position, rig.Pivot), "the wheel zooms");
        }

        [UnityTest]
        public IEnumerator SavesAndLoadsWithKeysAndMenus()
        {
            foreach (var s in Saves.All()) Saves.Delete(s); var hud = Object.FindAnyObjectByType<Hud>(); game.enabled = false; yield return Press(Key.F9); Assert.IsFalse(hud.Blocking, "without a quick save F9 only says so");
            // F5 and F9
            var ship = game.Human.Ship; var sea = Enumerable.Range(0, 24).Select(i => ship.transform.position + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * 170).First(p => game.Map.Nav.IsSailable(p) && game.Map.Nav.SameRegion(p, ship.transform.position)); ship.SailTo(sea); Run(8); var here = ship.transform.position; float clock = game.Clock; yield return Press(Key.F5); yield return Written(Saves.QuickName); Assert.Greater(Saves.All()[0].Picture.Length, 1500, "with a picture"); Run(8); Assert.Greater(Game.Flat(ship.transform.position, here), 5); yield return Press(Key.F9); yield return Loaded();
            ship = game.Human.Ship; Assert.Less(game.Clock, clock + 3, "the clock is back"); Assert.Less(Game.Flat(ship.transform.position, here), 12, "the ship is back"); hud = Object.FindAnyObjectByType<Hud>(); Assert.IsFalse(hud.Blocking); Assert.AreSame(ship, controls.Selection.Single(), "and still selected"); Assert.AreEqual(1, Time.timeScale); game.enabled = false;

            // the menu: save under a name of one's own
            yield return Press(Key.Escape); if (!hud.Blocking) yield return Press(Key.Escape); Assert.IsTrue(hud.Blocking); for (int i = 0; i < 4; i++) yield return null; yield return Click(Middle(Find("Save game"))); for (int i = 0; i < 6; i++) yield return null; var field = Root.Q<TextField>("save name"); Assert.Greater(field.worldBound.width, 100, "the list is open"); StringAssert.Contains(game.Human.Civ.Name, field.value, "suggests a name");
            var pivot = rig.Pivot; bool music = Settings.Music; yield return Click(Middle(field)); Assert.IsTrue(field.focusController.focusedElement is VisualElement focused && (focused == field || field.Contains(focused)), "one can type"); yield return Press(Key.M); yield return Press(Key.W); Assert.AreEqual(music, Settings.Music, "letters stay in the name"); Assert.AreEqual(pivot, rig.Pivot, "and do not move the camera");
            field.value = "First/ village"; yield return null; Assert.IsNotNull(Find("Save")); yield return Click(Middle(Root.Q("save go"))); yield return Written("First village"); Assert.IsTrue(hud.Blocking, "back in the pause menu"); Assert.IsNotNull(Find("Save game")); Assert.IsTrue(Root.Query<Label>().ToList().Exists(l => l.text == "Game saved: First village"));
            yield return Click(Middle(Find("Save game"))); for (int i = 0; i < 6; i++) yield return null; yield return Click(Middle(Root.Q("saved First village"))); Assert.AreEqual("First village", Root.Q<TextField>("save name").value, "a click takes the name"); Assert.IsNotNull(Find("Replace"), "and says that it replaces"); yield return Press(Key.Escape); Assert.IsNotNull(Find("Save game"), "Escape goes back");

            // delete asks twice, then load the other one from the list
            yield return Click(Middle(Find("Load game"))); for (int i = 0; i < 6; i++) yield return null; yield return Click(Middle(Root.Q("saved First village"))); yield return Click(Middle(Root.Q("save delete"))); Assert.AreEqual(2, Saves.All().Count, "asks first"); yield return Click(Middle(Root.Q("save delete"))); Assert.AreEqual(Saves.QuickName, Saves.All().Single().Name); for (int i = 0; i < 4; i++) yield return null;
            yield return Click(Middle(Root.Q("saved " + Saves.QuickName))); yield return Click(Middle(Root.Q("save go"))); yield return Loaded(); Assert.Less(game.Clock, clock + 3); Assert.IsFalse(Object.FindAnyObjectByType<Hud>().Blocking);

            // from the start menu
            yield return SceneManager.LoadSceneAsync("Game"); Find(); for (int i = 0; i < 6; i++) yield return null; Assert.IsFalse(game.Running); yield return Click(Middle(Find("Load game"))); for (int i = 0; i < 6; i++) yield return null; Assert.IsNotNull(Root.Q("saved " + Saves.QuickName)); yield return Press(Key.Escape); Assert.IsNotNull(Find("Continue"), "Escape goes back to the start menu"); yield return Click(Middle(Find("Continue"))); yield return Loaded(); Assert.Less(Game.Flat(game.Human.Ship.transform.position, here), 12);
        }

        [UnityTest]
        public IEnumerator HudButtonsWork()
        {
            for (int i = 0; i < 5; i++) yield return null; var hud = Object.FindAnyObjectByType<Hud>(); var found = Root.Query<Button>(className: "action").First(); Assert.IsNotNull(found); Assert.IsTrue(hud.IsPointerOver(Middle(found)), "the HUD blocks clicks on the world"); Assert.IsFalse(hud.IsPointerOver(new Vector2(Screen.width * .5f, Screen.height * .5f)), "the middle of the screen is free");
            yield return Click(Middle(found)); Assert.AreEqual(BuildingKind.Hearth, controls.Placing, "the Found Hearth button works"); yield return Press(Key.Escape); Assert.IsNull(controls.Placing); Assert.AreEqual(1, controls.Selection.Count, "Escape takes back one thing at a time");
            yield return Click(Middle(Find("Pause"))); Assert.AreEqual(0, Time.timeScale, "Pause works"); yield return Press(Key.P); Assert.AreEqual(1, Time.timeScale);
            yield return Press(Key.Escape); Assert.AreEqual(0, controls.Selection.Count); yield return Press(Key.Escape); Assert.IsTrue(hud.Blocking, "Escape opens the menu"); Assert.AreEqual(0, Time.timeScale); yield return Press(Key.Escape); Assert.IsFalse(hud.Blocking, "and closes it"); Assert.AreEqual(1, Time.timeScale);
            yield return Click(Middle(Find("Menu"))); for (int i = 0; i < 4; i++) yield return null; var old = game; yield return Click(Middle(Find("New game"))); for (int i = 0; i < 10; i++) yield return null; Find(); Assert.AreNotSame(old, game); Assert.IsFalse(game.Running, "a new game starts in the menu"); Assert.AreEqual(1, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator MenuStartsAMatch()
        {
            for (int i = 0; i < 5; i++) yield return null; var hud = Object.FindAnyObjectByType<Hud>(); Assert.IsFalse(game.Running); Assert.IsTrue(hud.Blocking); Assert.IsFalse(rig.PointerLocked, "the pointer is free in the menu"); var cards = Root.Query<Button>(className: "card").ToList(); Assert.AreEqual(2, cards.Count);
            yield return Click(Middle(cards[1])); Assert.AreEqual(CivKind.Greeks, MatchSetup.Next.Human); yield return Click(Middle(Find("Hard"))); Assert.AreEqual(Difficulty.Hard, MatchSetup.Next.Difficulty); yield return Click(Middle(Find("Set sail"))); for (int i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(game.Running); Assert.AreEqual(CivKind.Greeks, game.Human.Civ.Kind); Assert.AreEqual(Difficulty.Hard, game.Setup.Difficulty); Assert.IsFalse(hud.Blocking); MatchSetup.Next = new MatchSetup();
        }

        IEnumerator Settle()
        {
            var me = game.Human; var site = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(me.Ship.transform.position, s.Anchorage)).OrderBy(s => Vector3.Distance(s.Anchorage, me.Ship.transform.position)).First(); me.KnowsMap = true; me.Ship.Found(site); Run(150); Assert.IsTrue(me.Home); foreach (var h in game.Herds) h.Members.Clear(); foreach (var e in game.Wild.Entities) Object.Destroy(e.gameObject); game.Wild.Entities.Clear(); yield return null;
        }
        Villager Worker(Vector3 near) { game.Map.Nav.NearestOn(near, game.Human.Home.Doorstep, 60, out var p); return (Villager)game.SpawnUnit(game.Human, UnitKind.Villager, game.Map.OnGround(p)); }

        /// <summary>The list of buildings grows with every age, but it has to leave the world in sight.</summary>
        [UnityTest]
        public IEnumerator TheBuildMenuFitsTheScreen()
        {
            yield return Settle(); var me = game.Human; var man = Worker(me.Home.Doorstep); var panel = Object.FindAnyObjectByType<UIDocument>().panelSettings; var found = new List<(string text, bool fits)>(); foreach (Age age in System.Enum.GetValues(typeof(Age)))
            {
                me.Reach(age); controls.Select(); yield return null; controls.Select(man); foreach (var (w, h) in new[] { (1920, 1080), (1366, 768), (1280, 800) })
                {
                    var sheet = new RenderTexture(w, h, 24); panel.targetTexture = sheet; for (int i = 0; i < 6 || i < 60 && Root.Query<Button>(className: "action").ToList().Count < 10; i++) yield return null; var menu = Root.Q(className: "selection").worldBound; var goals = Root.Q(className: "goals").worldBound; found.Add(($"{age} at {w}x{h}: menu {menu.width:0} x {menu.height:0} of {Root.worldBound.width:0} x {Root.worldBound.height:0} with {Root.Query<Button>(className: "action").ToList().Count} buttons, it starts at {menu.yMin:0}, the goals end at {goals.yMax:0}", menu.yMin > goals.yMax && menu.height > 100)); panel.targetTexture = null; Object.Destroy(sheet);
                }
                yield return Shot("menu-" + age);
            }
            Debug.Log("PLAYTEST menu:\n  " + string.Join("\n  ", found.Select(f => f.text))); foreach (var (text, fits) in found) Assert.IsTrue(fits, text);
        }

        [UnityTest]
        public IEnumerator DrawingWallsWithTheMouse()
        {
            yield return Settle(); var me = game.Human; me.Reach(Age.Kingdom); foreach (var k in Balance.Resources) me.Stock.Add(k, 5000); Vector3 at = default; for (int i = 0; i < 2000; i++) { var q = me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (36 + i * .03f); if (game.WallLine(me, BuildingKind.Palisade, q - Vector3.right * 15, q + Vector3.right * 15).All(s => s.Problem == null) && game.WallLine(me, BuildingKind.Palisade, q + new Vector3(-9, 0, -7), q + new Vector3(9, 0, -7)).All(s => s.Problem == null)) { at = game.Map.OnGround(q); break; } } Assert.AreNotEqual(default(Vector3), at);
            var men = new[] { Worker(at), Worker(at + Vector3.right * 4) }; Run(1); controls.Select(men); yield return Show(at - Vector3.forward * 16, 90); Vector3 a = game.Map.OnGround(at - Vector3.right * 12), b = game.Map.OnGround(at + Vector3.right * 12); controls.StartPlacing(BuildingKind.Wall); Assert.AreEqual(BuildingKind.Wall, controls.Placing);
            yield return Point(At(a)); yield return Point(At(a), MouseButton.Left); yield return Point(At(at), MouseButton.Left); yield return Point(At(b), MouseButton.Left); { var hud = Object.FindAnyObjectByType<Hud>(); Assert.IsFalse(hud.IsPointerOver(At(b)), "free view"); Assert.IsTrue(controls.GroundPoint(At(b), out var g)); StringAssert.Contains("4 pieces, 56 stone", controls.PlacementHint, $"from {a} to {b}, pointer at {g} {At(b)} of {Screen.width}x{Screen.height}"); } yield return Point(At(b)); Assert.AreEqual(4, me.Buildings.Count(x => x.Kind == BuildingKind.Wall), "a drag builds a line: " + controls.PlacementHint); Assert.AreEqual(BuildingKind.Wall, controls.Placing, "one can go on at once"); Assert.IsTrue(men.All(m => m.Site), "both build");
            yield return Click(At(b)); Assert.AreEqual(4, me.Buildings.Count(x => x.Kind == BuildingKind.Wall), "the first click only begins"); yield return Click(At(game.Map.OnGround(b + Vector3.forward * 6))); Assert.AreEqual(5, me.Buildings.Count(x => x.Kind == BuildingKind.Wall), "two clicks do the same: " + controls.PlacementHint); yield return Point(At(at), MouseButton.Right); yield return Point(At(at)); Assert.IsNull(controls.Placing, "right click ends it");
            Run(60); Assert.IsTrue(me.Buildings.Where(x => x.IsWall).All(x => x.Complete), "all of it is built: " + string.Join(", ", men.Select(m => m.Status))); controls.Select(men[0]); controls.StartPlacing(BuildingKind.Gate); yield return Point(At(at)); StringAssert.Contains("into this wall", controls.PlacementHint); yield return Click(At(at)); var gate = me.Buildings.SingleOrDefault(x => x.Kind == BuildingKind.Gate); Assert.IsNotNull(gate, controls.PlacementHint); Assert.IsNull(controls.Placing); Assert.AreEqual(3, me.Buildings.Count(x => x.Kind == BuildingKind.Wall)); Run(60); Assert.IsTrue(gate.Complete);
            var bow = (Soldier)game.SpawnUnit(me, UnitKind.Archer, game.Map.OnGround(at - Vector3.forward * 7)); var wall = me.Buildings.First(x => x.Kind == BuildingKind.Wall); controls.Select(bow); yield return Show(at - Vector3.forward * 16, 90); yield return Click(At(wall.transform.position + Vector3.up * 2.5f), MouseButton.Right); Assert.IsNotNull(bow.Bound, "right click on a wall sends archers up: " + bow.Status); Run(25); Assert.IsTrue(bow.OnTop); yield return Click(At(game.Map.OnGround(at - Vector3.forward * 9)), MouseButton.Right); Run(15); Assert.IsFalse(bow.OnTop, "and a click on the ground brings them down");
            controls.Select(wall); yield return Press(Key.Delete); Assert.IsTrue(wall.Here(), "asks first"); yield return Press(Key.Delete); Assert.IsFalse(wall.Here(), "and tears it down"); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PuttingOutAFireWithTheMouse()
        {
            yield return Settle(); var me = game.Human; var hud = Object.FindAnyObjectByType<Hud>(); foreach (var p in game.Players) p.Reach(Age.Stronghold); foreach (var k in Balance.Resources) me.Stock.Add(k, 5000); Building New(BuildingKind kind, float near) { for (int i = 0; i < 2000; i++) { var q = game.Map.OnGround(me.Home.transform.position + Quaternion.Euler(0, 200 + (i % 19 - 9) * 7, 0) * Vector3.forward * (near + i * .02f)); if (game.CanPlace(me, kind, q, Quaternion.identity, out _)) { var b = game.PlaceBuilding(me, kind, q, Quaternion.identity); b.Work(5000); return b; } } return null; } // on the side of the camera
            var house = New(BuildingKind.House, 26); var men = new[] { Worker(me.Home.Doorstep), Worker(me.Home.Doorstep + Vector3.right * 3) }; Run(1); house.Ignite(-1); yield return null; yield return null; var alarm = Root.Query<Label>(className: "alarm").First(); Assert.IsNotNull(alarm); StringAssert.Contains("on fire", alarm.text); var tag = Root.Query(className: "firetag").First(); Assert.IsNotNull(tag, "a counter over the fire"); Assert.AreEqual("3", tag.Query<Label>().First().text); Assert.AreEqual("0", tag.Query<Label>().Last().text);
            yield return Shot("fire-ui-1-alarm"); // a click on the message leads there
            rig.Focus(me.Home.transform.position + Vector3.right * 90, true); yield return null; yield return Click(Middle(alarm)); for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) yield return null; Assert.Less(Game.Flat(rig.Pivot, house.transform.position), 4, "a click on the message leads to the fire");
            for (int i = 0; i < 4; i++) hud.Toast("News " + i); hud.Toast("News 3"); var shown = Root.Query<Label>(className: "toast").ToList().Select(l => l.text).ToList(); Assert.AreEqual(3, shown.Count); StringAssert.Contains("on fire", shown[0], "other news does not push out the fire"); Assert.AreEqual(1, shown.Count(t => t == "News 3"), "the same message stands there only once");
            // without a well nobody can help, and the button says why
            controls.Select(men); yield return Show(house.transform.position, 60); yield return Click(At(house.transform.position + Vector3.up * 2), MouseButton.Right); Assert.IsFalse(men.Any(m => m.Dousing)); Assert.IsTrue(Root.Query<Label>().ToList().Any(l => l.text.Contains("need a finished well")), $"says what is missing: {string.Join(" | ", Root.Query<Label>(className: "toast").ToList().Select(l => l.text))}; {string.Join(", ", men.Select(m => m.Status))}, pointing at {controls.HoverText}, over the HUD {hud.IsPointerOver(At(house.transform.position + Vector3.up * 2))}");
            var well = New(BuildingKind.Well, 24); yield return Click(At(house.transform.position + Vector3.up * 2), MouseButton.Right); Assert.IsTrue(men.All(m => m.Dousing && m.Blaze == house), "a right click on the fire sends them: " + string.Join(", ", men.Select(m => m.Status))); for (int i = 0; i < 3; i++) yield return null; Assert.AreEqual("2", tag.Query<Label>().Last().text); foreach (var m in men) m.Stop();
            // the button does the same
            for (int i = 0; i < 20; i++) yield return null; int before = house.Helpers.Count; Assert.AreEqual(0, before); var douse = Root.Query<Label>().Where(l => l.text == "Put out the fire" && l.worldBound.width > 0).First()?.parent; Assert.IsNotNull(douse, "the button is there"); yield return Point(Middle(douse)); yield return Shot("fire-ui-2-button"); yield return Click(Middle(douse)); Assert.IsTrue(men.All(m => m.Dousing), "and works: " + string.Join(", ", men.Select(m => m.Status)));
            // a selected well and a new one show how far they reach, and where the ground is good
            int Circles() => Object.FindObjectsByType<LineRenderer>().Count(l => l.gameObject.activeInHierarchy && l.name == "Well Area"); controls.Select(well); yield return null; yield return null; Assert.AreEqual(1, Circles(), "the area of the well"); controls.Select(men); yield return null; yield return null; Assert.AreEqual(0, Circles()); controls.StartPlacing(BuildingKind.Well); yield return Point(At(house.transform.position + Vector3.forward * 12)); yield return null; Assert.AreEqual(2, Circles(), "the old and the new one"); Assert.IsNotNull(GameObject.Find("Soil"), "good and bad ground"); yield return Shot("fire-ui-3-new-well"); yield return Press(Key.Escape); yield return null; Assert.IsNull(GameObject.Find("Soil"));
            controls.StartPlacing(BuildingKind.House); yield return Point(At(house.transform.position + Vector3.forward * 12)); yield return null; Assert.AreEqual(1, Circles()); yield return Shot("fire-ui-4-new-house"); StringAssert.DoesNotContain("No well nearby", controls.PlacementHint); game.Demolish(well); yield return null; yield return Point(At(house.transform.position + Vector3.forward * 14)); yield return null; Assert.AreEqual(0, Circles()); if (controls.PlacementHint.StartsWith("Click")) StringAssert.Contains("No well nearby", controls.PlacementHint); LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ShiftRightClickQueuesOrders()
        {
            yield return Settle(); var me = game.Human; Vector3 at = default; for (int i = 0; i < 900; i++) { var q = me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (32 + i * .05f); bool ok = true; for (int a = 0; a < 8; a++) ok &= game.Map.Nav.IsWalkable(q + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * 12) && !game.Nodes.Any(n => Game.Flat(n.transform.position, q) < 14); if (ok) { at = game.Map.OnGround(q); break; } }
            Assert.AreNotEqual(default(Vector3), at); var v = Worker(at); Run(1); controls.Select(v); yield return Show(at, 60); Vector3 one = game.Map.OnGround(at + Vector3.right * 9), two = game.Map.OnGround(at + Vector3.forward * 9);
            yield return Click(At(one), MouseButton.Right); Assert.IsTrue(v.IsMoving); Assert.AreEqual(0, v.Errands.Count); InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift)); yield return null; yield return Click(At(two), MouseButton.Right); Assert.AreEqual(1, v.Errands.Count, "Shift adds an order"); Assert.Less(Game.Flat(v.Destination, one), 3, "the first one goes on");
            for (float t = 0; t < .3f; t += Time.unscaledDeltaTime) yield return null; Assert.Greater(Object.FindObjectsByType<LineRenderer>().Count(l => l.gameObject.activeInHierarchy), 0, "the way is drawn"); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; Run(3); Run(8); Assert.Less(Game.Flat(v.transform.position, two), 3, "then the second place");
            // building with Shift adds the houses to the queue
            var stock = me.Stock[ResourceKind.Wood]; me.Stock.Add(ResourceKind.Wood, 500); yield return Show(at, 70); yield return Press(Key.Digit1); Assert.AreEqual(BuildingKind.House, controls.Placing); InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift)); yield return null;
            yield return Point(At(at)); yield return Click(At(at)); yield return Point(At(at + Vector3.right * 15)); yield return Click(At(at + Vector3.right * 15)); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Press(Key.Escape); var houses = me.Buildings.Where(b => b.Kind == BuildingKind.House).ToList(); Assert.AreEqual(2, houses.Count, "Shift places several: " + controls.PlacementHint); Run(120); Assert.IsTrue(houses.All(h => h.Complete), "one after the other: " + v.Status);
        }

        [UnityTest]
        public IEnumerator SettingsChangeTheMusic()
        {
            yield return null; var hud = Object.FindAnyObjectByType<Hud>(); var music = MusicPlayer.Current; Assert.IsNotNull(music, "music plays"); Assert.IsTrue(music.Source.loop); Assert.AreEqual("Medieval_Harp", music.Source.clip.name); Assert.Greater(music.Source.clip.length, 85); IEnumerator Wait(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
            yield return Wait(2); Assert.AreEqual(MusicPlayer.Loudness, music.Source.volume, .01f); Assert.IsTrue(music.Source.isPlaying); yield return Press(Key.Escape); if (!hud.Blocking) yield return Press(Key.Escape); Assert.IsTrue(hud.Blocking); yield return null; yield return Click(Middle(Find("Settings"))); yield return null; yield return null;
            var track = Root.Q("volume"); Assert.Greater(track.worldBound.width, 50); var left = Middle(track); float wide = track.worldBound.width / Root.panel.visualTree.worldBound.width * Screen.width; yield return Click(left + Vector2.left * wide * .25f); Assert.AreEqual(.25f, Settings.Volume, .06f, "a click on the bar sets the volume"); yield return Click(Middle(Root.Q("volume more"))); Assert.AreEqual(.3f, Settings.Volume, .06f);
            yield return Click(Middle(Root.Q("Music off"))); Assert.IsFalse(Settings.Music); yield return Wait(1); Assert.IsFalse(music.Source.isPlaying, "off"); yield return Click(Middle(Root.Q("Music on"))); yield return Wait(1.2f); Assert.IsTrue(music.Source.isPlaying, "and on again"); Assert.AreEqual(Settings.Volume * Settings.Volume, music.Source.volume, .02f);
            Settings.Volume = 0; Settings.Load(); Assert.AreEqual(.3f, Settings.Volume, .06f, "choices are kept"); yield return Press(Key.Escape); Assert.IsTrue(hud.Blocking, "Escape goes back to the menu"); yield return Press(Key.Escape); Assert.IsFalse(hud.Blocking); yield return Press(Key.M); Assert.IsFalse(Settings.Music, "M turns it off"); yield return Press(Key.M); Settings.Reset();
        }

        [UnityTest]
        public IEnumerator F3ShowsTheTechnicalFigures()
        {
            yield return Settle(); Settings.Reset(); var debug = Root.Q(className: "debug"); for (float t = 0; t < 1; t += Time.unscaledDeltaTime) yield return null; string words = string.Join(" ", debug.Query<Label>().ToList().Select(l => l.text)); Debug.Log("PLAYTEST figures: " + words.Replace('\n', ' '));
            Assert.AreEqual(DisplayStyle.Flex, debug.resolvedStyle.display, "shown from the start"); foreach (string w in new[] { "FPS", "CPU / GPU", "Game rules", "Path searches", "Trees, plants", "Memory", "Island map" }) StringAssert.Contains(w, words); foreach (var l in debug.Query<Label>().ToList()) Assert.LessOrEqual(l.worldBound.xMax, debug.worldBound.xMax, "fits: " + l.text); var goals = Root.Q(className: "goals"); Assert.GreaterOrEqual(goals.worldBound.yMin, debug.worldBound.yMax, "nothing is covered");
            yield return Press(Key.F3); yield return null; Assert.IsFalse(Settings.Debug); Assert.AreEqual(DisplayStyle.None, debug.resolvedStyle.display, "F3 hides them"); yield return Press(Key.F3); yield return null; Assert.IsTrue(Settings.Debug); Assert.AreEqual(DisplayStyle.Flex, debug.resolvedStyle.display, "and shows them again"); Settings.Reset();
        }

        [UnityTest]
        public IEnumerator TheAgeShowsWhatIsMissing()
        {
            yield return Settle(); var me = game.Human; controls.Select(); for (int i = 0; i < 12; i++) yield return null; string Words() => string.Join(" | ", Root.Q("age").Query<Label>().Where(l => l.resolvedStyle.display != DisplayStyle.None).ToList().Select(l => l.text)); var spot = Root.Q("age"); var name = spot.Query<Label>().First();
            yield return Point(Middle(name)); yield return null; yield return null; var marks = spot.Query<Button>(className: "mark").ToList(); Assert.AreEqual(2, marks.Count); Assert.Greater(marks[0].worldBound.width, 100, "the panel is open"); StringAssert.Contains("Next: Settlement Age", Words()); StringAssert.Contains("0 of 10 people", Words()); StringAssert.Contains("missing", Words()); Debug.Log("PLAYTEST age: " + Words());
            yield return Click(Middle(marks[0]));
            Assert.IsNull(controls.Placing, "not yet"); foreach (var k in Balance.Gathered) me.Stock.Add(k, 500); for (int i = 0; i < 10; i++) Worker(me.Home.Doorstep); for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) yield return null; Debug.Log("PLAYTEST age: " + Words()); StringAssert.Contains("Ready for age II", Words());
            yield return Point(Middle(name)); yield return Click(Middle(marks[0])); Assert.AreEqual(me.LandmarksFor(Age.Settlement).First(), controls.Placing, "a click on the landmark starts placing it"); var home = me.Home.transform.position; Vector3? free = null; for (int i = 0; i < 600 && free == null; i++) { var q = game.Map.OnGround(home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (28 + i * .08f)); if (game.CanPlace(me, controls.Placing.Value, q, Quaternion.LookRotation(Vector3.Scale(home - q, new Vector3(1, 0, 1))), out _)) free = q; }
            yield return Show(free.Value, 80); yield return Point(At(free.Value)); yield return Click(At(free.Value)); Assert.IsNotNull(me.LandmarkInWork, "it is placed: " + controls.PlacementHint); Run(3); Assert.GreaterOrEqual(me.LandmarkInWork.Builders, 1, "villagers come on their own"); Run(200); Assert.AreEqual(Age.Settlement, me.Age, "and the next age begins");
        }

        [UnityTest]
        public IEnumerator TroopsFollowMouseAndKeys()
        {
            var me = game.Human; var site = game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(me.Ship.transform.position, s.Anchorage)).OrderBy(s => Vector3.Distance(s.Anchorage, me.Ship.transform.position)).First(); me.KnowsMap = true; me.Ship.Found(site); Run(150); Assert.IsTrue(me.Home); foreach (var h in game.Herds) h.Members.Clear(); foreach (var e in game.Wild.Entities) Object.Destroy(e.gameObject); game.Wild.Entities.Clear();
            Vector3 at = default; for (int i = 0; i < 900; i++) { var q = me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (35 + i * .05f); bool ok = true; for (int a = 0; a < 8; a++) ok &= game.Map.Nav.IsWalkable(q + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * 12); if (ok) { at = game.Map.OnGround(q); break; } }
            for (int i = 0; i < 6; i++) game.SpawnUnit(me, i < 4 ? UnitKind.Spearman : UnitKind.Archer, game.Map.OnGround(at + Vector3.right * (i * 2 - 5))); Run(1); yield return Show(at, 60); yield return Press(Key.T); Assert.AreEqual(6, controls.Selection.Count, "T selects all troops");
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftCtrl, Key.Digit1)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; yield return Press(Key.Escape); Assert.AreEqual(0, controls.Selection.Count); InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftAlt, Key.Digit1)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; Assert.AreEqual(6, controls.Selection.Count, "a group comes back");
            var goal = game.Map.OnGround(at + Vector3.forward * 9); yield return Press(Key.F); Assert.AreEqual(Aim.AttackMove, controls.Aiming); yield return Click(At(goal)); Assert.AreEqual(Aim.None, controls.Aiming); Assert.IsTrue(me.Soldiers.All(s => s.IsMoving), "they march"); Run(10); Assert.Less(me.Soldiers.Max(s => Game.Flat(s.transform.position, goal)), 10); yield return Press(Key.G); Assert.IsTrue(me.Soldiers.All(s => s.Holds), "G holds");
            var one = me.Soldiers.First(); yield return Click(At(one.transform.position + Vector3.up)); Assert.AreEqual(1, controls.Selection.Count); yield return Click(At(one.transform.position + Vector3.up)); Assert.AreEqual(4, controls.Selection.Count, "a double click selects all of one kind");
        }
    }
}
