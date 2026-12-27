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

        /// <summary>One can add peoples, take them out again and make allies of them, and somebody has to be left to fight.</summary>
        [UnityTest]
        public IEnumerator TheMenuTakesUpToFourPeoples()
        {
            var before = MatchSetup.Next; MatchSetup.Next = new MatchSetup { Winters = true, Goods = true }; yield return SceneManager.LoadSceneAsync("Game"); Find(); for (int i = 0; i < 6; i++) yield return null; MatchSetup N() => MatchSetup.Next; VisualElement Row(int i) => Root.Q("people " + i); bool There(VisualElement e) => e != null && e.worldBound.width > 0; Button In(int row, string text) => Row(row).Query<Button>().ToList().Single(b => b.text == text); Button Sail() => Find("Set sail");
            Assert.IsTrue(There(Row(2)) && There(Row(3))); Assert.IsFalse(There(Row(4)), "one after the other"); yield return Click(Middle(In(2, "Germans"))); Assert.AreEqual(CivKind.Germans, N().Rival); yield return Click(Middle(In(2, "With you"))); Assert.AreEqual(0, N().Enemies); yield return null; Assert.IsFalse(Sail().enabledSelf, "nobody to play against"); yield return Click(Middle(In(3, "Greeks"))); Assert.AreEqual(3, N().Peoples); for (int i = 0; i < 3; i++) yield return null; Assert.IsTrue(Sail().enabledSelf); Assert.IsTrue(There(Row(4)));
            yield return Click(Middle(In(4, "Germans"))); for (int i = 0; i < 3; i++) yield return null; Assert.AreEqual(4, N().Peoples); yield return Click(Middle(Find("Stand together"))); Assert.IsTrue(N().Allied(2, 3)); for (int i = 0; i < 3; i++) yield return null; var sheet = Root.Q(className: "sheet").worldBound; Assert.Less(sheet.yMax, Root.worldBound.yMax, "fits the screen"); Assert.Greater(sheet.yMin, 0); yield return Shot("menu-four"); yield return Click(Middle(In(3, "Nobody"))); Assert.AreEqual(3, N().Peoples); Assert.AreEqual(CivKind.Germans, N().CivOf(2)); yield return Click(Middle(In(3, "Greeks"))); for (int i = 0; i < 3; i++) yield return null;
            yield return Click(Middle(Find("Large"))); Assert.AreEqual(MapSize.Large, N().Size); yield return null; Assert.AreEqual("13", Root.Q<Button>("isles Many").text); yield return Click(Middle(Find("Small"))); yield return Click(Middle(Root.Q<Button>("isles Few"))); Assert.AreEqual(MapSize.Small, N().Size); Assert.AreEqual(Isles.Few, N().Isles); yield return null; Assert.AreEqual("4", Root.Q<Button>("isles Few").text);
            yield return Click(Middle(Sail())); for (int i = 0; i < 5; i++) yield return null; Assert.IsTrue(game.Running); Assert.AreEqual(4, game.Map.Islands.Count, "the world that was chosen"); Assert.AreEqual(IslandMap.WidthOf(MapSize.Small), IslandMap.Size); Assert.AreEqual(3, game.Players.Count); Assert.AreEqual(2, game.Computers.Count); Assert.IsTrue(game.Human.Allied(game.Players[1])); Assert.AreEqual(3, Root.Query(className: "people-line").ToList().Count(There)); yield return Shot("four-list"); MatchSetup.Next = before;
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
            yield return Settle(); game.Setup.Goods = game.Setup.Winters = true; var me = game.Human; var man = Worker(me.Home.Doorstep); var panel = Object.FindAnyObjectByType<UIDocument>().panelSettings; var found = new List<(string text, bool fits)>(); foreach (Age age in System.Enum.GetValues(typeof(Age)))
            {
                me.Reach(age); controls.Select(); yield return null; controls.Select(man); foreach (var (w, h) in new[] { (1920, 1080), (1366, 768), (1280, 800) })
                {
                    var sheet = new RenderTexture(w, h, 24); panel.targetTexture = sheet; for (int i = 0; i < 6 || i < 60 && Root.Query<Button>(className: "action").ToList().Count < 10; i++) yield return null; var menu = Root.Q(className: "selection").worldBound; var goals = Root.Q(className: "goals").worldBound; found.Add(($"{age} at {w}x{h}: menu {menu.width:0} x {menu.height:0} of {Root.worldBound.width:0} x {Root.worldBound.height:0} with {Root.Query<Button>(className: "action").ToList().Count} buttons, it starts at {menu.yMin:0}, the goals end at {goals.yMax:0}", menu.yMin > goals.yMax && menu.height > 100)); panel.targetTexture = null; Object.Destroy(sheet);
                }
                yield return Shot("menu-" + age);
            }
            Debug.Log("PLAYTEST menu:\n  " + string.Join("\n  ", found.Select(f => f.text))); foreach (var (text, fits) in found) Assert.IsTrue(fits, text);
        }

        /// <summary>Puts up a finished building somewhere around the Hearth.</summary>
        Building Raise(BuildingKind kind)
        {
            var me = game.Human; var home = me.Home.transform.position; if (Balance.Buildings[kind].Part == WallPart.Piece) for (int i = 0; i < 3000; i++) { var q = game.Map.OnGround(home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (34 + i * .05f)); if (game.WallLine(me, kind, q, q + Vector3.right * 7).All(s => s.Problem == null) && game.PlaceWall(me, kind, q, q + Vector3.right * 7).FirstOrDefault() is { } w) { w.Work(9000); return w; } }
            for (int i = 0; i < 6000; i++) { var q = game.Map.OnGround(home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (26 + i * .04f)); var turn = Quaternion.LookRotation(home - q == Vector3.zero ? Vector3.forward : new Vector3(home.x - q.x, 0, home.z - q.z)); if (Balance.AtShore(kind) && !game.Map.FindShoreSite(kind, q, 14, out q, out turn)) continue; if (game.PlaceBuilding(me, kind, q, turn) is { } b) { b.Work(9000); return b; } }
            return null;
        }

        /// <summary>No button may stick out of the panel, cover another one or lie under the map, whatever is selected and whatever size the window has. Fractions of a pixel once pushed the last button out at odd sizes.</summary>
        [UnityTest]
        public IEnumerator EveryPanelHoldsItsButtons()
        {
            yield return Settle(); game.Setup.Goods = game.Setup.Winters = true; var me = game.Human; var hud = Object.FindAnyObjectByType<Hud>(); var panel = Object.FindAnyObjectByType<UIDocument>().panelSettings; var layout = Root.panel.GetType().GetMethod("ValidateLayout", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); Assert.IsNotNull(layout, "UI Toolkit changed: wait a frame instead");
            var home = me.Home.Doorstep; Entity Man(UnitKind k, float x) { game.Map.Nav.NearestOn(home + Vector3.right * x, home, 60, out var p); return game.SpawnUnit(me, k, game.Map.OnGround(p)); } var town = new List<Building>(); var wrong = new SortedSet<string>(); var tallest = new Dictionary<string, (float high, string what)>(); int looked = 0;
            var people = new List<Entity> { Man(UnitKind.Villager, 0), Man(UnitKind.Hunter, 2), Man(UnitKind.Spearman, 4), Man(UnitKind.Archer, 6), Man(UnitKind.Monk, 8), me.Entities.OfType<Ship>().First() }; foreach (Age age in System.Enum.GetValues(typeof(Age)))
            {
                me.Reach(age); foreach (var k in Balance.Resources) me.Stock.Add(k, 40000); foreach (var kind in Balance.BuildMenu.Concat(Balance.WallMenu).Concat(me.LandmarksFor(age))) if (game.WhyNot(me, kind) == null && town.All(b => b.Kind != kind) && Raise(kind) is { } made) town.Add(made); town.RemoveAll(b => !b.Here()); game.Tick(.1f); // walls of stone take the place of palisades
                var views = town.Append(me.Hearth).Select(b => new Entity[] { b }).Concat(people.Select(p => new[] { p })).Append(new[] { people[0], people[1] }).Append(people.Skip(2).Take(3).ToArray()).Append(people.Take(5).ToArray()).ToList(); foreach (var (w, h) in new[] { (1920, 1080), (1896, 1026), (1366, 768), (1280, 720), (1280, 800), (1600, 900), (1711, 963), (2560, 1440), (3440, 1440) })
                {
                    var sheet = new RenderTexture(w, h, 24); panel.targetTexture = sheet; for (int i = 0; i < 3; i++) yield return null;
                    foreach (var view in views) for (int turn = 0; turn < (view[0] is Villager { IsHunter: false } && view.All(e => e is Villager) ? age == Age.Dominion ? 4 : 5 : 1); turn++)
                    {
                        if (turn == 0) { controls.Select(); controls.Select(view); } else hud.TurnPage(); hud.Trigger(-1); layout.Invoke(Root.panel, null); looked++; var box = Root.Q(className: "selection").worldBound; var buttons = Root.Q(className: "selection").Query<Button>().ToList(); string what = $"{view[0].Title}{(view.Length > 1 ? " and others" : "")}{(turn > 0 ? $", page {turn + 1}" : "")} in {age} at {w}x{h}";
                        bool Over(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > .6f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > .6f; bool In(Rect a, Rect b) => a.xMin > b.xMin - .6f && a.xMax < b.xMax + .6f && a.yMin > b.yMin - .6f && a.yMax < b.yMax + .6f; string Name(VisualElement e) => $"'{(e is Button { name: var n } ? n : (e as Label)?.text)}'";
                        if (buttons.Count == 0 && view[0] != me.Hearth) wrong.Add($"no buttons: {what}"); foreach (var b in buttons) { if (!In(b.worldBound, box)) wrong.Add($"{Name(b)} sticks out: {what}"); foreach (var o in buttons) if (o != b && Over(b.worldBound, o.worldBound)) wrong.Add($"{Name(b)} covers {Name(o)}: {what}"); }
                        foreach (var b in buttons.Where(b => b.ClassListContains("action"))) { var parts = b.Query<VisualElement>().Where(e => e.resolvedStyle.display != DisplayStyle.None && e.worldBound.width > 1 && (e is Label || e.ClassListContains("lacks"))).ToList(); foreach (var e in parts) { if (!In(e.worldBound, b.worldBound)) wrong.Add($"{Name(e)} sticks out of {Name(b)}: {what}"); foreach (var o in parts) if (o != e && !o.Contains(e) && !e.Contains(o) && Over(e.worldBound, o.worldBound)) wrong.Add($"{Name(e)} covers {Name(o)} on {Name(b)}: {what}"); } }
                        foreach (var other in new[] { "map", "hint", "goals", "top" }) if (Root.Q(className: other) is { } o && o.resolvedStyle.display != DisplayStyle.None && Over(box, o.worldBound)) wrong.Add($"the panel covers the {other}: {what}"); if (!In(box, Root.worldBound)) wrong.Add($"the panel leaves the screen: {what}"); if (box.height > tallest.GetValueOrDefault(age.ToString()).high) tallest[age.ToString()] = (box.height, what + $", {box.width:0} wide");
                    }
                    panel.targetTexture = null; Object.Destroy(sheet);
                }
                if (age is Age.Landfall or Age.Kingdom) foreach (var view in views) for (int turn = 0; turn < (view[0] == people[0] && view.Length == 1 ? 5 : 1); turn++) if (view[0] is Building b0 ? b0.Kind is BuildingKind.Hearth or BuildingKind.House or BuildingKind.Barracks or BuildingKind.Farm or BuildingKind.Temple or BuildingKind.Smithy or BuildingKind.Gate or BuildingKind.Castle : true) { if (turn == 0) { controls.Select(); controls.Select(view); } else hud.TurnPage(); hud.Trigger(-1); yield return Shot($"panel-{age}-{view[0].Title.Replace(' ', '-')}{(view.Length > 1 ? view.Length.ToString() : "")}{(turn > 0 ? "-page" + (turn + 1) : "")}", 1896, 1026); } // the window of the player who found this
            }
            Debug.Log($"PLAYTEST panels: {looked} looked at, {town.Count} buildings\n  " + string.Join("\n  ", tallest.Select(t => $"{t.Key}: up to {t.Value.high:0} high, {t.Value.what}"))); Assert.Greater(town.Count, 20); var kinds = wrong.GroupBy(w => w.Split(new[] { ": " }, 2, System.StringSplitOptions.None)[0]).Select(g => $"{g.Key}: {g.First().Split(new[] { ": " }, 2, System.StringSplitOptions.None)[1]}{(g.Count() > 1 ? $" and {g.Count() - 1} more" : "")}").ToList(); Assert.AreEqual(0, wrong.Count, $"{kinds.Count} kinds of problems:\n  " + string.Join("\n  ", kinds.Take(60)));
        }

        [UnityTest]
        public IEnumerator DrawingWallsWithTheMouse()
        {
            yield return Settle(); var me = game.Human; me.Reach(Age.Kingdom); foreach (var k in Balance.Resources) me.Stock.Add(k, 5000); Vector3 at = default; for (int i = 0; i < 2000; i++) { var q = me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (36 + i * .03f); q = Raster.Middle(Raster.At(q)); if (game.WallLine(me, BuildingKind.Palisade, q - Vector3.right * 15, q + Vector3.right * 15).All(s => s.Problem == null) && game.WallLine(me, BuildingKind.Palisade, q + new Vector3(-9, 0, -7), q + new Vector3(9, 0, -7)).All(s => s.Problem == null)) { at = game.Map.OnGround(q); break; } } Assert.AreNotEqual(default(Vector3), at);
            var men = new[] { Worker(at), Worker(at + Vector3.right * 4) }; Run(1); controls.Select(men); yield return Show(at - Vector3.forward * 16, 90); Vector3 a = game.Map.OnGround(at - Vector3.right * 12), b = game.Map.OnGround(at + Vector3.right * 12); controls.StartPlacing(BuildingKind.Wall); Assert.AreEqual(BuildingKind.Wall, controls.Placing);
            yield return Point(At(a)); yield return Point(At(a), MouseButton.Left); yield return Point(At(at), MouseButton.Left); yield return Point(At(b), MouseButton.Left); { var hud = Object.FindAnyObjectByType<Hud>(); Assert.IsFalse(hud.IsPointerOver(At(b)), "free view"); Assert.IsTrue(controls.GroundPoint(At(b), out var g)); StringAssert.Contains("9 pieces, 63 stone", controls.PlacementHint, $"from {a} to {b}, pointer at {g} {At(b)} of {Screen.width}x{Screen.height}"); } yield return Point(At(b)); Assert.AreEqual(9, me.Buildings.Count(x => x.Kind == BuildingKind.Wall), "a drag builds a line: " + controls.PlacementHint); Assert.AreEqual(BuildingKind.Wall, controls.Placing, "one can go on at once"); Assert.IsTrue(men.All(m => m.Site), "both build");
            yield return Click(At(b)); Assert.AreEqual(9, me.Buildings.Count(x => x.Kind == BuildingKind.Wall), "the first click only begins"); yield return Click(At(game.Map.OnGround(b + Vector3.forward * 6))); Assert.AreEqual(11, me.Buildings.Count(x => x.Kind == BuildingKind.Wall), "two clicks do the same: " + controls.PlacementHint); yield return Point(At(at), MouseButton.Right); yield return Point(At(at)); Assert.IsNull(controls.Placing, "right click ends it");
            Run(60); Assert.IsTrue(me.Buildings.Where(x => x.IsWall).All(x => x.Complete), "all of it is built: " + string.Join(", ", men.Select(m => m.Status))); controls.Select(men[0]); controls.StartPlacing(BuildingKind.Gate); yield return Point(At(at)); StringAssert.Contains("into this wall", controls.PlacementHint); yield return Click(At(at)); var gate = me.Buildings.SingleOrDefault(x => x.Kind == BuildingKind.Gate); Assert.IsNotNull(gate, controls.PlacementHint); Assert.IsNull(controls.Placing); Assert.AreEqual(6, me.Buildings.Count(x => x.Kind == BuildingKind.Wall)); Run(60); Assert.IsTrue(gate.Complete);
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
            Settings.Ranges = false; int Circles() => controls.Ranges.Count(r => r.zone == Zone.Water); controls.Select(well); yield return null; yield return null; Assert.AreEqual(1, Circles(), "the area of the well"); controls.Select(men); yield return null; yield return null; Assert.AreEqual(0, Circles()); controls.StartPlacing(BuildingKind.Well); yield return Point(At(house.transform.position + Vector3.forward * 12)); yield return null; Assert.AreEqual(2, Circles(), "the old and the new one"); Assert.IsNotNull(GameObject.Find("Soil"), "good and bad ground"); yield return Shot("fire-ui-3-new-well"); yield return Press(Key.Escape); yield return null; Assert.IsNull(GameObject.Find("Soil"));
            controls.StartPlacing(BuildingKind.House); yield return Point(At(house.transform.position + Vector3.forward * 12)); yield return null; Assert.AreEqual(1, Circles()); yield return Shot("fire-ui-4-new-house"); StringAssert.DoesNotContain("No well nearby", controls.PlacementHint); game.Demolish(well); yield return null; yield return Point(At(house.transform.position + Vector3.forward * 14)); yield return null; Assert.AreEqual(0, Circles()); if (controls.PlacementHint.StartsWith("Click")) StringAssert.Contains("No well nearby", controls.PlacementHint); LogAssert.NoUnexpectedReceived();
        }

        /// <summary>A right click on a temple sends villagers and monks to pray, the buttons call as many as a patron wants, and the sun at the top explains it.</summary>
        [UnityTest]
        public IEnumerator PrayingWithTheMouse()
        {
            yield return Settle(); var me = game.Human; foreach (var p in game.Players) p.Reach(Age.Stronghold); foreach (var k in Balance.Resources) me.Stock.Add(k, 5000); var temple = Raise(BuildingKind.Temple); var tree = game.FindNode(me, ResourceKind.Wood, me.Home.Doorstep, 300); var men = Enumerable.Range(0, 12).Select(i => Worker(me.Home.Doorstep + Vector3.right * (i % 4) + Vector3.forward * (i / 4))).ToList(); foreach (var v in men) v.Gather(tree); Run(1);
            Vector2 Church() => At(temple.transform.position + Vector3.up * 3); Button Do(string name) => Root.Q<Button>("do " + name); string Toasts() => string.Join(" | ", Root.Query<Label>(className: "toast").ToList().Select(l => l.text)); IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            controls.Select(men[0], men[1]); yield return Face(temple, 60); yield return Click(Church(), MouseButton.Right); Assert.IsTrue(men[0].Church == temple && men[1].Church == temple, $"a right click sends them to pray: {men[0].Status}, pointing at {controls.HoverText}"); Run(40); Assert.IsTrue(men[0].IsPraying && men[1].IsPraying); Assert.AreEqual(2, temple.Praying); Assert.AreEqual(1, me.Patrons); StringAssert.Contains("Saint Joseph hears your prayers", Toasts());
            // a damaged temple is repaired first
            temple.Hurt(temple.MaxHealth * .1f, null); controls.Select(men[2]); yield return Click(Church(), MouseButton.Right); Assert.AreSame(temple, men[2].Site, "repairs first: " + men[2].Status); for (int i = 0; i < 90 && !men[2].IsPraying; i++) Run(1); Assert.AreEqual(1, temple.Life, .01f); Assert.IsTrue(men[2].IsPraying, "and then prays: " + men[2].Status);
            // more than there is room for
            controls.Select(men.ToArray()); yield return Click(Church(), MouseButton.Right); Assert.AreEqual(Balance.PrayerPlaces, temple.Praying); StringAssert.Contains("No more than 10 can pray here", Toasts()); Assert.AreEqual(2, men.Count(v => v.Task == VillagerTask.Gathering), "the others go on working");
            // the buttons of the temple
            controls.Select(temple); yield return Frames(20); yield return Click(Middle(Do("Back to work"))); Assert.AreEqual(0, temple.Praying); Run(1); Assert.AreEqual(12, men.Count(v => v.Task == VillagerTask.Gathering), "all of them take up their work again"); Assert.AreEqual(1, me.Patrons, "a patron stays for a while"); yield return Frames(20); yield return Point(Middle(Do("Saint Joseph"))); yield return Frames(20); StringAssert.Contains("Leaving", string.Join(" | ", Do("Saint Joseph").Query<Label>().ToList().Select(l => l.text))); yield return Click(Middle(Do("Saint Joseph"))); int one = Balance.PrayersFor(1, me.People); Assert.AreEqual(one, temple.Praying, "as many as the first patron wants: " + Toasts()); for (int i = 0; i < 60 && me.Prayers() < one; i++) Run(1); Assert.AreEqual(one, me.Prayers()); Assert.AreEqual(1, me.Patrons);
            yield return Frames(20); Assert.IsTrue(Do("Saint Joseph").ClassListContains("lit"), "the patron shines"); Assert.IsFalse(Do("Saint Michael").ClassListContains("lit")); yield return Click(Middle(Do("Saint Michael"))); Assert.AreEqual(Balance.PrayersFor(3, me.People), temple.Praying); yield return Click(Middle(Do("Saint Michael"))); Assert.AreEqual(Balance.PrayersFor(3, me.People), temple.Praying, "enough are on the way");
            // pointing at a patron and at the sun explains everything
            yield return Point(Middle(Do("Saint Elizabeth"))); yield return Frames(20); string Words(VisualElement e) => string.Join(" | ", e.Query<Label>().Where(l => l.worldBound.width > 0).ToList().Select(l => l.text)); StringAssert.Contains("prayers rise up, for a town of", Words(Root.Q(className: "tooltip"))); Assert.IsTrue(Root.Query<Label>().ToList().Any(l => l.text.StartsWith($"{me.Prayers()} people pray here, {temple.Praying - me.Prayers()} on the way: ")), "the panel tells who kneels and who walks"); yield return Shot("prayer-ui-1-temple"); var sun = Root.Q("faith"); Assert.AreEqual(3, sun.Query(className: "grace-step").ToList().Count); yield return Point(Middle(sun.Query<Label>().First())); yield return Frames(6); string told = Words(sun); foreach (var word in new[] { "Faith and prayer", "Saint Joseph", "helps you", "Saint Elizabeth", "they are on their way", "a monk three times" }) StringAssert.Contains(word, told); yield return Shot("prayer-ui-2-faith"); yield return Point(new Vector2(3, 3)); yield return Frames(3); Assert.IsFalse(Words(sun).Contains("a monk three times"), "and closes again"); LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Turns the camera until nothing stands between it and this building, and leaves the mouse on it.</summary>
        IEnumerator Face(Building b, float distance) { for (int i = 0; i < 12; i++) { rig.Look(20 + i * 30, distance); rig.Focus(b.transform.position, true); yield return null; yield return null; for (int k = 0; k < 2; k++) { yield return Point(At(b.transform.position + Vector3.up * (k == 0 ? 2 : .8f))); for (float t = 0; t < .15f; t += Time.unscaledDeltaTime) yield return null; if (controls.HoverText?.Contains(b.Title) == true) yield break; } } Assert.Fail($"{b.Title} is hidden from every side"); }

        /// <summary>The flag on a building site: whoever is born from now on goes there and builds.</summary>
        [UnityTest]
        public IEnumerator TheFlagWithTheMouse()
        {
            yield return Settle(); var me = game.Human; var home = me.Home; foreach (var p in game.Players) p.Reach(Age.Stronghold); foreach (var k in Balance.Resources) me.Stock.Add(k, 5000); Building site = null; for (int i = 0; i < 3000 && !site; i++) { var q = game.Map.OnGround(home.transform.position + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (30 + i * .03f)); if (game.CanPlace(me, BuildingKind.Barracks, q, Quaternion.identity, out _)) site = game.PlaceBuilding(me, BuildingKind.Barracks, q, Quaternion.identity); } site.Work(3); string Toasts() => string.Join(" | ", Root.Query<Label>(className: "toast").ToList().Select(l => l.text)); IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
            controls.Select(home); yield return Face(site, 60); yield return Click(mouse.position.ReadValue(), MouseButton.Right); Assert.AreSame(site, home.RallyTo, "the flag stands on the site"); StringAssert.Contains("New villagers will help to build the Barracks", Toasts()); yield return Frames(4); var flag = GameObject.Find("Flag"); Assert.IsNotNull(flag, "a flag to look at"); Assert.Less(site.Foot.Distance(flag.transform.position), 2.5f); Assert.Less(Game.Flat(flag.transform.position, home.transform.position), Game.Flat(site.transform.position, home.transform.position), "on the side of the Hearth"); Assert.IsNotNull(GameObject.Find("Way to the flag")); yield return Until(() => Root.Query<Label>().ToList().Any(l => l.text.Contains("New villagers help to build the Barracks") && l.worldBound.width > 0), "the panel says it"); yield return Shot("flag-1-site");
            var before = me.Villagers.ToList(); yield return Click(Middle(Root.Q<Button>("do " + me.Info(UnitKind.Villager).Name))); Assert.AreEqual(1, home.Queued); for (int i = 0; i < 60 && home.Queued > 0; i++) Run(1); var born = me.Villagers.Single(v => !before.Contains(v)); Assert.AreSame(site, born.Site, born.Status); for (int i = 0; i < 90 && site.Builders == 0; i++) Run(1); Run(6); yield return Shot("flag-2-builds"); Assert.AreEqual(VillagerTask.Building, born.Task, "and builds: " + born.Status); Assert.Greater(site.Builders, 0);
            yield return Face(home, 70); yield return Click(mouse.position.ReadValue(), MouseButton.Right); Assert.IsNull(home.Flag, "a click on the building itself takes it down"); yield return Frames(3); Assert.IsNull(GameObject.Find("Flag"));
        }

        /// <summary>Circles for everything that is selected, that the mouse rests on or that is just being placed. V shows them all.</summary>
        [UnityTest]
        public IEnumerator RangesWithTheMouse()
        {
            yield return Settle(); var me = game.Human; foreach (var p in game.Players) p.Reach(Age.Dominion); foreach (var k in Balance.Resources) me.Stock.Add(k, 9000); Settings.Reset(); Assert.IsTrue(Settings.Ranges, "always there unless somebody hides them"); Settings.Ranges = false; IEnumerator Rest(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; } string Now() => string.Join(", ", controls.Ranges.Select(r => $"{r.zone} {r.far:0}{(r.strong ? "" : " faint")}").OrderBy(s => s));
            var kinds = new[] { BuildingKind.ArrowTower, BuildingKind.CatapultTower, BuildingKind.ForesterLodge, BuildingKind.Temple, BuildingKind.HunterLodge, BuildingKind.Lookout, BuildingKind.Well, BuildingKind.SiegeWorkshop, BuildingKind.Castle, BuildingKind.House }; var all = kinds.ToDictionary(k => k, Raise); foreach (var (k, b) in all) Assert.IsNotNull(b, k.ToString()); yield return Point(new Vector2(3, 3)); var told = new List<string>();
            foreach (var (k, b) in all) { controls.Select(b); yield return Rest(.1f); told.Add($"{b.Title}: {Now()}"); if (k is BuildingKind.ArrowTower or BuildingKind.CatapultTower or BuildingKind.ForesterLodge or BuildingKind.Temple) { rig.Look(30, 95); rig.Focus(b.transform.position, true); yield return Shot("range-" + k); rig.Focus(game.Map.Starts[0], true); } } string said = string.Join("; ", told);
            foreach (var want in new[] { "Arrow Tower: Arrows 42", "Forester: Trees 27", "Church: Healing 16", "Hunter's Lodge: Hunting 130", "Well: Water ", "House: ;" }) StringAssert.Contains(want, said + ";"); foreach (var part in new[] { "Weapon", "Sight", "Repairs" }) StringAssert.Contains(part, said);
            // the mouse rests on something
            controls.Select(); yield return Rest(.1f); Assert.AreEqual("", Now()); yield return Face(all[BuildingKind.ForesterLodge], 60); yield return Rest(.6f); Assert.AreEqual("Trees 27", Now(), "pointing at it"); yield return Point(new Vector2(3, 3)); yield return Rest(.3f); Assert.AreEqual("", Now());
            // V
            yield return Press(Key.V); yield return Rest(.1f); Assert.IsTrue(Settings.Ranges); Assert.AreEqual(9, controls.Ranges.Count(r => !r.strong), Now()); yield return Face(all[BuildingKind.ForesterLodge], 60); int drawn = RangeRing.Drawn; for (float t = 0; t < .6f; t += Time.unscaledDeltaTime) { yield return null; Assert.AreEqual(9, controls.Ranges.Count, "none of them blinks while the mouse comes to rest: " + Now()); } Assert.AreEqual(1, controls.Ranges.Count(r => r.strong), Now()); Assert.LessOrEqual(RangeRing.Drawn - drawn, 1, "only this one is drawn anew"); yield return Point(new Vector2(3, 3)); rig.Look(30, 170); rig.Focus(me.Home.transform.position, true); yield return Shot("range-all"); yield return Press(Key.V); yield return Rest(.1f); Assert.AreEqual("", Now()); Assert.IsFalse(Settings.Ranges);
            // while a tower is placed, the other towers show where there is a gap
            controls.StartPlacing(BuildingKind.ArrowTower); yield return Point(At(me.Home.transform.position + Vector3.right * 24)); yield return Rest(.1f); Assert.AreEqual(1, controls.Ranges.Count(r => r.strong), Now()); Assert.GreaterOrEqual(controls.Ranges.Count(r => !r.strong && r.zone is Zone.Arrows or Zone.Weapon), 3, Now()); Assert.AreEqual(1, controls.Ranges.Count(r => r.zone == Zone.Water)); yield return Shot("range-placing"); yield return Press(Key.Escape); yield return Rest(.1f); Assert.AreEqual("", Now());
        }

        [UnityTest]
        public IEnumerator ShiftRightClickQueuesOrders()
        {
            yield return Settle(); var me = game.Human; Vector3 at = default; for (int i = 0; i < 900; i++) { var q = me.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (32 + i * .05f); bool ok = true; for (int a = 0; a < 8; a++) ok &= game.Map.Nav.IsWalkable(q + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * 12) && !game.Nodes.Any(n => Game.Flat(n.transform.position, q) < 14); if (ok && game.CanPlace(me, BuildingKind.House, q, out _) && game.CanPlace(me, BuildingKind.House, q + Vector3.right * 15, out _)) { at = game.Map.OnGround(q); break; } }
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
            for (int i = 0; i < 15 && Mathf.Abs(MusicPlayer.Loudness - music.Source.volume) > .01f; i++) yield return Wait(1); Assert.AreEqual(MusicPlayer.Loudness, music.Source.volume, .01f, "loud again once every fanfare is over"); Assert.IsTrue(music.Source.isPlaying); yield return Press(Key.Escape); if (!hud.Blocking) yield return Press(Key.Escape); Assert.IsTrue(hud.Blocking); yield return null; yield return Click(Middle(Find("Settings"))); yield return null; yield return null;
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
