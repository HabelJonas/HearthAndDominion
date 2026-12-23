using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class Hud : MonoBehaviour
    {
        public Game Game; public Controls Controls; public RtsCamera Rig;

        sealed class ActionItem { public string Name, Text; public Cost Cost; public Func<string> WhyNot, Note; public Action Run; public VisualElement Button, Lacks; public Label Tag; public Age? Need; public bool Done; public string Lacking = ""; }
        readonly List<ActionItem> actions = new(); readonly Dictionary<ResourceKind, (Label amount, Label workers)> resources = new(); readonly Objectives objectives = new();
        VisualElement root, game, mix, cargo, faithBox, portrait, bar, fill, actionRow, tooltip, tipCosts, toasts, box, selection, mapImage, mealFill, meal, floats; Label population, idle, age, title, status, goalTitle, goalText, goalCount, mealTime, mealText, tipTitle, tipText, hover, paused, stats; Texture2D map; Color32[] mapBase, mapPixels; string shown; float timer, mapTimer;

        static Texture2D Icon(string name) => Resources.Load<Texture2D>("Icons/" + name);
        static T Add<T>(VisualElement parent, string classes, T e) where T : VisualElement { foreach (var c in classes.Split(' ')) if (c != "") e.AddToClassList(c); parent.Add(e); return e; }
        static VisualElement Box(VisualElement parent, string classes, bool pick = false) => Add(parent, classes, new VisualElement { pickingMode = pick ? PickingMode.Position : PickingMode.Ignore });
        static Label Text(VisualElement parent, string classes, string text = "") => Add(parent, classes, new Label(text) { pickingMode = PickingMode.Ignore });
        static VisualElement Picture(VisualElement parent, string icon) { var e = Box(parent, "icon"); e.style.backgroundImage = Icon(icon); return e; }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void Start()
        {
            var doc = GetComponent<UIDocument>().rootVisualElement; doc.pickingMode = PickingMode.Ignore; doc.styleSheets.Add(Resources.Load<StyleSheet>("Hud")); root = Box(doc, "root"); game = Box(root, "root"); BuildLayout(); BuildScreens(); BuildSettings(); BuildFriends(); BuildSaves(); RefreshMenus(); Sounds.Begin(); root.RegisterCallback<PointerDownEvent>(Clicked, TrickleDown.TrickleDown); if (!Benchmark.On) { MusicPlayer.Begin(); Application.targetFrameRate = Mathf.Max(120, Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value)); } // more pictures than the screen can show only make heat
            Game.Message += Toast; Game.PopupShown += Popup; Game.Alarmed += Alarm; Game.Ended += ShowEnd; Game.Noting += Note; if (Game.Running) Begin(); else Game.Started += Begin;
            if (Game.LoadProblem != null) { ShowSaves(true, false, Game.LoadProblem); Game.LoadProblem = null; }
        }
        void Note(Outlook o) => o.Goal = objectives.Index;
        /// <summary>Every button clicks. Those that give orders have sounds of their own.</summary>
        static void Clicked(PointerDownEvent p) { for (var v = p.target as VisualElement; v != null && p.button == 0; v = v.parent) if (v is Button b) { if (!b.ClassListContains("action")) Sounds.Here("click"); return; } }
        void OnDestroy() { foreach (var p in photos) Destroy(p); Settings.Changed -= RefreshSettings; if (debug != null) CloseDebug(); if (Game) { Game.Message -= Toast; Game.PopupShown -= Popup; Game.Alarmed -= Alarm; Game.Ended -= ShowEnd; Game.Noting -= Note; Game.Started -= Begin; } if (map) Destroy(map); Time.timeScale = 1; }

        void BuildLayout()
        {
            var top = Box(game, "panel top", true);
            foreach (var k in Balance.Resources) { var r = Box(top, "resource"); Picture(r, "icon-" + k.ToString().ToLowerInvariant()); var c = Box(r, ""); resources[k] = (Text(c, "amount"), Text(c, "workers")); if (k == ResourceKind.Faith) faithBox = r; }
            var pop = Box(top, "resource people", true); popIcon = Picture(pop, "icon-germanvillager"); var pc = Box(pop, ""); population = Text(pc, "amount"); idle = Text(pc, "workers"); pop.RegisterCallback<PointerDownEvent>(_ => Controls.SelectIdleVillager()); meal = Box(top, "meal"); Picture(meal, "icon-meal"); var mc = Box(meal, "meal-info"); mealTime = Text(mc, "meal-time"); mealText = Text(mc, "workers"); mealFill = Box(Box(mc, "bar"), "fill"); BuildAge(top);
            var left = Box(game, "left"); BuildDebug(left); var goals = Box(left, "panel goals", true); Text(goals, "heading", "Next step"); goalTitle = Text(goals, "goal"); goalText = Text(goals, "goal-text"); goalCount = Text(goals, "goal-count");
            selection = Box(game, "panel selection", true); portrait = Box(selection, "portrait"); var info = Box(selection, "info"); title = Text(info, "title"); status = Text(info, "status"); stats = Text(info, "stats"); mix = Box(info, "mix", true); cargo = Box(info, "cargo"); bar = Box(info, "bar"); fill = Box(bar, "fill"); actionRow = Box(selection, "actions", true);
            tooltip = Box(game, "panel tooltip"); tipTitle = Text(tooltip, "title"); tipText = Text(tooltip, "status"); tipCosts = Box(tooltip, "costs"); tipWhy = Text(tooltip, "why"); Show(tooltip, false);
            var mapPanel = Box(game, "panel map", true); mapImage = Box(mapPanel, "map-image", true);
            mapImage.RegisterCallback<PointerDownEvent>(e => MapClick(e.localPosition, e.button)); mapImage.RegisterCallback<PointerMoveEvent>(e => { if ((e.pressedButtons & 1) != 0) MapClick(e.localPosition, 0); });
            Text(game, "panel hint", "Shift + right click: do this next  |  H: Hearth\nFull stop: idle villager  |  T: all troops  |  X: stop\nF: attack on the way  |  G: hold  |  Z: last alarm\nM: music  |  F5: save  |  F9: load  |  Esc: menu");
            floats = Box(game, "root"); floats.SendToBack(); toasts = Box(game, "toasts"); box = Box(game, "box"); Show(box, false); hover = Text(game, "panel hover"); Show(hover, false); paused = Text(game, "panel paused", "Paused"); Show(paused, false);
            var menu = Box(game, "menu"); Add(menu, "small", new Button(TogglePause) { text = "Pause", focusable = false }); Add(menu, "small", new Button(ToggleMenu) { text = "Menu", focusable = false }); top.BringToFront(); Show(game, false);
        }
        VisualElement popIcon; Label ageText, tipWhy;

        void Begin()
        {
            CloseScreens(); Show(game, true); objectives.Reset(Game.Outlook?.Goal ?? 0); shownAge = announced = null; popIcon.style.backgroundImage = Icon(IconOf(UnitKind.Villager, Game.Human)); shown = null;
            int n = FogOfWar.N; if (map) Destroy(map); map = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; mapPixels = new Color32[n * n]; PaintMapBase(); mapImage.style.backgroundImage = map; Refresh(); DrawMap(); Toast(Game.IsReplica && !Game.Setup.Versus ? $"You lead this people together with {Session.Current?.FriendName ?? "your friend"}." : Game.Outlook != null || Game.IsReplica && Game.Human.Founded ? "Welcome back. Your people carry on where you left them." : "The sea is wide. Find an island to call home.");
        }
        static string IconOf(UnitKind k, Player p) => k == UnitKind.Hearthbearer ? "icon-hearthbearer" : $"icon-{p.Civ.Prefix}{k}".ToLowerInvariant();
        static string IconOf(BuildingKind k, Player p) => "icon-" + Building.ModelOf(k, p.Civ, p.Age).ToLowerInvariant();

        void PaintMapBase()
        {
            int n = FogOfWar.N; mapBase = new Color32[n * n];
            for (int i = 0; i < mapBase.Length; i++)
            {
                var p = new Vector3((i % n + .5f) * FogOfWar.Cell - IslandMap.Half, 0, (i / n + .5f) * FogOfWar.Cell - IslandMap.Half); p.y = Game.Map.HeightAt(p); float s = Game.Map.SlopeAt(p.x, p.z);
                mapBase[i] = p.y > 0 ? Game.World.MapColor(p, 1 / Mathf.Sqrt(1 + s * s)) : Color.Lerp(new Color(.36f, .78f, .76f), new Color(.08f, .4f, .58f), -p.y / 7);
            }
        }

        // ---------- public helpers ----------
        public bool IsPointerOver(Vector2 screen) { var panel = root?.panel; return panel != null && panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y))) != null; }
        public void Toast(string text) => Toast(text, 4500);
        /// <summary>Up to three messages at a time. The same one never stands there twice, and a fire is not pushed out by other news.</summary>
        Label Toast(string text, long stays)
        {
            if (toasts == null) return null; foreach (var same in toasts.Query<Label>().Where(l => l.text == text).ToList()) same.RemoveFromHierarchy(); while (toasts.childCount >= 3) toasts.RemoveAt(toasts[0] == fireNews ? 1 : 0);
            var t = Text(toasts, "panel toast", text); t.schedule.Execute(() => t.style.opacity = 0).StartingIn(stays); t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(stays + 600); return t;
        }
        // ---------- floating numbers ----------
        sealed class Float { public Label Label; public Vector3 At; public float Age; }
        readonly List<Float> floating = new(); static readonly Color[] Tints = { new(1, .8f, .55f), new(1, .72f, .62f), new(.6f, .9f, 1), new(.88f, .88f, .92f), new(1, .86f, .35f), new(1, .97f, .7f) };
        void Popup(Vector3 at, string text, ResourceKind kind, bool gain)
        {
            if (floats == null || floating.Count > 40) return; var l = Text(floats, "float", $"{text} {(kind == ResourceKind.Water ? "water" : kind.ToString().ToLowerInvariant())}"); l.style.color = Tints[(int)kind]; l.style.fontSize = gain ? 19 : 22; floating.Add(new Float { Label = l, At = at });
        }
        void MoveFloats()
        {
            var cam = Rig.GetComponent<Camera>();
            for (int i = floating.Count - 1; i >= 0; i--)
            {
                var f = floating[i]; f.Age += Time.deltaTime; if (f.Age > 1.9f) { f.Label.RemoveFromHierarchy(); floating.RemoveAt(i); continue; }
                var s = cam.WorldToScreenPoint(f.At + Vector3.up * f.Age * 2.4f); var p = Panel(new Vector2(s.x, s.y)); f.Label.style.left = p.x; f.Label.style.top = p.y; f.Label.style.opacity = Mathf.Clamp01((1.9f - f.Age) * 2); Show(f.Label, s.z > 0 && p.y > 104 && s.y > 0);
            }
        }

        // ---------- fires ----------
        readonly List<(VisualElement box, Label buckets, Label people)> tags = new();
        /// <summary>Over every burning building of the own people: how many buckets it still needs, and how many people help.</summary>
        void MoveTags()
        {
            int n = 0; var cam = Rig.GetComponent<Camera>(); foreach (var b in Game.Human.Buildings)
            {
                if (!b.Burning || !b.Present) continue; if (n == tags.Count) { var made = Box(floats, "firetag"); Picture(made, "icon-douse"); var needed = Text(made, "firetag-count"); Picture(made, IconOf(UnitKind.Villager, Game.Human)); tags.Add((made, needed, Text(made, "firetag-count"))); }
                var (box, buckets, people) = tags[n++]; buckets.text = b.Fire.ToString(); people.text = b.Helpers.Count.ToString(); people.EnableInClassList("low", b.Helpers.Count == 0); var s = cam.WorldToScreenPoint(b.transform.position + Vector3.up * (b.Height * 1.15f + 3)); var p = Panel(new Vector2(s.x, s.y)); box.style.left = p.x; box.style.top = p.y; Show(box, s.z > 0 && p.y > 104 && s.y > 0 && s.x > 0 && s.x < cam.pixelWidth);
            }
            if (n == 0) fireNews?.RemoveFromHierarchy(); for (int i = n; i < tags.Count; i++) Show(tags[i].box, false);
        }

        Label fireNews;
        /// <summary>Danger: a sound, a mark on the map, and a message that leads there with a click. All fires together have only one message.</summary>
        void Alarm(Vector3 at, string text, Peril peril)
        {
            Sounds.Alarm(at, peril); pings.Add((at, Time.unscaledTime)); if (peril == Peril.Fire) fireNews?.RemoveFromHierarchy(); var t = Toast(text + " Z or a click here shows you where.", peril == Peril.Fire ? 9000 : 5500); if (t == null) return;
            if (peril == Peril.Fire) fireNews = t; t.AddToClassList("alarm"); t.pickingMode = PickingMode.Position; t.RegisterCallback<PointerDownEvent>(_ => Rig.Focus(at));
        }
        readonly List<(Vector3 at, float since)> pings = new();

        public void TogglePause() { if (Blocking) return; if (Shares) { Session.Current.TogglePause(); return; } bool on = Time.timeScale > 0; Time.timeScale = on ? 0 : 1; Show(paused, on); }
        public void Trigger(int i) { RefreshSelection(); if (i < actions.Count) Run(actions[i]); }
        void Run(ActionItem a)
        {
            var me = Game.Human; if (a.Done) Refuse($"Your people already know {a.Name}."); else if (a.Need > me.Age) Refuse($"{a.Name} needs the {Balance.AgeName(a.Need.Value)}. Point at the age at the top to see how to get there."); else if (a.WhyNot() is { } why) Refuse(why + ".");
            else if (!me.Stock.Has(a.Cost)) { var lacks = Balance.Resources.Where(k => me.Stock[k] < a.Cost[k]).Select(k => k.ToString().ToLowerInvariant()).ToList(); Refuse("Not enough " + string.Join(" and ", lacks) + "."); Sounds.Cry(lacks[0]); }
            else
            {
                bool costs = Balance.Resources.Any(k => a.Cost[k] > 0), deal = a.Button.ClassListContains("trade"), prays = a.Button.ClassListContains("blessing"); a.Run(); if (Controls.Placing != null || Controls.Aiming != Aim.None || !costs) Sounds.Here("click"); else if (!prays) Sounds.Here(deal ? "trade" : "queue"); if (Controls.Single<Building>() is { HousingFull: true }) Sounds.Cry("houses", .3f, 20);
            }
            Refresh();
        }
        /// <summary>Something is not possible: says why.</summary>
        public void Refuse(string text) { Toast(text); Sounds.Here("no"); }

        // ---------- refresh ----------
        void Update()
        {
            SettingKeys(); TickSaves(); TickFriends(); if (!Game.Running) return; Measure(); Rig.Free = Blocking;
            if (Controls.DragBox is { } r) { var a = Panel(new Vector2(r.xMin, r.yMax)); var b = Panel(new Vector2(r.xMax, r.yMin)); box.style.left = a.x; box.style.top = a.y; box.style.width = b.x - a.x; box.style.height = b.y - a.y; Show(box, true); } else Show(box, false);
            var hint = Controls.PlacementHint ?? Controls.HoverText; Show(hover, hint != null); if (hint != null && UnityEngine.InputSystem.Mouse.current is { } mouse) { hover.text = hint; var p = Panel(mouse.position.ReadValue()); hover.style.left = p.x + 20; hover.style.top = p.y + 16; }
            MoveFloats(); MoveTags();
            if ((timer -= Time.unscaledDeltaTime) < 0) { timer = .12f; Refresh(); }
            if ((mapTimer -= Time.unscaledDeltaTime) < 0) { mapTimer = .2f; DrawMap(); }
        }
        Vector2 Panel(Vector2 screen) => RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));

        public void Refresh()
        {
            var me = Game.Human; bool lit = me.Home && me.Home.Complete;
            foreach (var k in Balance.Resources)
            {
                var (amount, workers) = resources[k]; amount.text = Mathf.FloorToInt(me.Stock[k]) + Balance.Unit(k); int n = me.Gatherers(k), meals = Player.Eaten(k) && me.People > 0 ? me.MealsLeft(k) : 99; workers.text = !me.Founded && !me.Hearth ? "in the hold" : k == ResourceKind.Faith ? $"{n} praying" : meals < 99 ? $"{n} at work, {meals} meal{(meals == 1 ? "" : "s")}" : $"{n} at work"; amount.EnableInClassList("low", lit && meals < 3);
            }
            Show(faithBox, me.Stock[ResourceKind.Faith] > 0 || me.Buildings.Any(b => b.Info.Prayers)); int people = me.People; Show(meal, people > 0);
            if (people > 0)
            {
                bool food = me.MealsLeft(ResourceKind.Food) < 1, water = me.MealsLeft(ResourceKind.Water) < 1; mealTime.text = $"Next meal in {Mathf.CeilToInt(me.NextMeal)} s"; mealFill.style.width = Length.Percent(100 * (1 - me.NextMeal / Balance.MealSeconds));
                mealText.text = food && water ? "Food and water are missing!" : food ? "Not enough food!" : water ? "Not enough water!" : $"uses {me.MealNeed(ResourceKind.Food):0} food, {me.MealNeed(ResourceKind.Water):0} L water"; mealText.EnableInClassList("low", food || water);
            }
            int resting = me.Villagers.Count(v => v.IsIdle && !v.IsHunter); population.text = $"{people}/{me.Housing}"; idle.text = resting > 0 ? $"{resting} idle" : "people"; idle.EnableInClassList("low", resting > 0); RefreshAge();
            if (objectives.Update(Game) && objectives.Index > 0) Toast(objectives.Current == null ? $"Your realm stands in full bloom. Now bring down {Rival}." : "Well done!");
            if (objectives.Current is { } g) { goalTitle.text = g.Title; goalText.text = g.Text; goalCount.text = $"{objectives.Index} of {objectives.Count} done"; } else { goalTitle.text = "Dominion"; goalText.text = $"Destroy {Rival}'s Hearth and all landmarks to win."; goalCount.text = ""; }
            RefreshSelection();
        }

        static string Signed(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        static string StatsOf(Entity e)
        {
            string s = $"Health {Mathf.CeilToInt(e.Health)}/{e.MaxHealth:0}"; const string dot = " \u00b7 ";
            if (e is Unit u)
            {
                if (u.Info.Attack > 0 && u.Class != UnitClass.Civilian || u.Kind == UnitKind.Hunter && u is Villager) s += $"{dot}Attack {Signed(u.Attack)}{(u.Info is { BonusAgainst: UnitClass.Building, Bonus: > 1 } ? $", {u.Attack * u.Info.Bonus:0} on buildings" : "")}{(u.Reach > 6 ? $"{dot}Range {u.Reach:0}" : "")}";
                return s + (u.IsSoldier || u is Ship ? $"\nArmor {Signed(u.Armor(false))}, against arrows {Signed(u.Armor(true))}" : "");
            }
            if (e is not Building b) return s; if (b.Info.Arm is { } arm) s += $"{dot}{arm.Text}: {arm.Attack:0} every {arm.Seconds:0.#} s\nRange {(arm.Near > 0 ? $"{arm.Near:0} to " : "")}{arm.Range:0}"; else if (b.Arrows > 0) s += $"{dot}{b.Arrows} arrow{(b.Arrows == 1 ? "" : "s")}{(b.Info.Stone ? $"\nRange {Balance.ArrowRange:0}" : "")}";
            return s + (b.IsWall ? $"{(s.Contains('\n') ? dot : "\n")}Armor {Signed(b.Armor(false))}, against arrows {Signed(b.Armor(true))}" : "");
        }

        void RefreshSelection()
        {
            var c = Controls; string key; var list = c.Selection; var me = Game.Human;
            if (list.Count == 0 && !c.SelectedNode) { Show(selection, false); Show(tooltip, false); shown = null; return; }
            Show(selection, true); float progress = -1; string icon, name, text, numbers = ""; bool mine = list.Count > 0 && list[0].Owner == me, many = list.Count > 1;
            if (c.SelectedNode) { var n = c.SelectedNode; icon = "icon-" + n.Kind.ToString().ToLowerInvariant(); name = n.Title; text = n.Growth < 1 ? $"A sapling, {n.Growth * 100:0}% grown" : $"{Mathf.CeilToInt(n.Amount)} {Balance.NameOf(n.Kind)} left"; key = "node"; }
            else if (many) { var first = list[0]; bool same = list.All(e => e.Title == first.Title); icon = first is Unit u ? IconOf(u.Kind, u.Owner) : first is Building b ? IconOf(b.Kind, b.Owner) : "icon-wolf"; name = same ? $"{list.Count} x {first.Title}" : $"{list.Count} selected"; text = same && first is Fighter { Info: var i } ? i.Description : list.All(e => e is Villager) ? "Right click a resource to gather it" : ""; key = "many" + string.Join(",", list.Select(e => e is Unit x ? (int)x.Kind : 50 + (int)((Building)e).Kind).Distinct()) + me.Age + me.Upgrades.Count + (me.LandmarkInWork ? 1 : 0); }
            else switch (list[0])
            {
                case Ship s: icon = IconOf(s.Kind, s.Owner); name = s.Title; text = !mine ? s.Owner.Called + "'s ship" : s.Kind == UnitKind.Hearthbearer && !me.Home && !s.IsFounding ? "Carries everything needed to start a settlement" : s.Status; if (mine) { numbers = StatsOf(s) + $"\nPeople on board: {s.Info.Cargo - s.Room}/{s.Info.Cargo}\nGoods in the hold: {s.Loaded:0}/{s.Info.Hold}"; } key = "ship" + mine + (bool)me.Home + (s.Passengers.Count > 0) + s.Kind; break;
                case Villager v: icon = IconOf(v.Kind, v.Owner); name = v.Title; text = v.Status; numbers = StatsOf(v); key = "villager" + v.Kind + mine + me.Age + (me.LandmarkInWork ? 1 : 0); break;
                case Monk m: icon = IconOf(m.Kind, m.Owner); name = m.Title; text = m.Status; numbers = StatsOf(m); key = "monk" + mine; progress = m.Converting ? m.Conversion : -1; break;
                case Soldier s: icon = IconOf(s.Kind, s.Owner); name = s.Title; text = (mine ? s.Status + (s.ShieldWall > 0 ? $", shield wall +{s.ShieldWall}" : "") + "\n" : "") + s.Info.Description; numbers = StatsOf(s); key = "soldier" + mine; break;
                case Animal a: icon = "icon-" + a.Info.Model.ToLowerInvariant(); name = a.Title; text = a.Animal_ switch { AnimalKind.Deer => $"Runs away. {a.Meat:0} food", AnimalKind.Boar => $"Defends itself. {a.Meat:0} food", _ => "Attacks people who come close" }; numbers = StatsOf(a); key = "animal"; break;
                case Building b:
                    icon = IconOf(b.Kind, b.Owner); name = b.Title; text = b.Info.Description; numbers = StatsOf(b); key = b.Kind.ToString() + mine + b.Complete + me.Age + me.Upgrades.Count + (b.Making != null) + (b.Queued > 0) + (me.Home == b) + (mine && b.Info.Merchants ? string.Join(",", Balance.Trades.Select((_, i) => me.PriceOf(i))) : "");
                    if (!b.Complete) { progress = b.Progress; text = b.Kind == BuildingKind.Hearth ? "Your crew is building" : b.Builders > 0 ? $"Under construction, {b.Builders} at work" : "Needs a villager to build it"; }
                    else if (b.Burning) { int n = b.Helpers.Count; text = !mine ? "On fire!" : $"On fire! {b.Fire} bucket{(b.Fire == 1 ? "" : "s")} of water still needed, {(n == 0 ? "nobody helps yet" : n == 1 ? "1 person helps" : $"{n} people help")}"; }
                    else if (!mine) { }
                    else if (b.Queued > 0) { progress = b.TrainProgress; text = b.HousingFull ? "Build a house to make room" : $"{me.Info(b.Queue[0]).Name} in training, {b.Queued} in queue"; }
                    else if (b.Making is { } u) { progress = b.MakeProgress; text = $"Working on {Balance.Upgrades[u].Name}"; }
                    else if (b.Info.Prayers) text = $"{b.Praying}/{Balance.PrayerPlaces} praying here{(b.Relics.Count > 0 ? $", {b.Relics.Count} relic{(b.Relics.Count == 1 ? "" : "s")}" : "")}"; else if (b.Kind == BuildingKind.ForesterLodge) text = $"{b.TreesAround} trees around. New ones are planted and grow by themselves";
                    else if (b.Info.Walk > 0) text = $"{b.Guards.Count(g => g.Here() && g.OnTop)}/{b.Posts} archers on top. Select archers and right click the wall to send them up"; else if (b.Kind == BuildingKind.Well) text = $"{b.Source.Workers}/{b.Source.Slots} villagers draw water here and put out fires up to {Game.WellArea(me):0} m away.{WaterHere(b.Yield)}"; else if (b.Source) text = $"{b.Source.Workers}/{b.Source.Slots} villagers working here"; else if (b.Kind == BuildingKind.Hearth) text = "Right click a resource to set where new villagers go"; else if (b.Trains.Any()) text = "Right click to set where new troops gather"; break;
                default: return;
            }
            if (mine && !many && list[0] is Unit { Errands: { Count: > 0 } later }) text += $"\nThen: {string.Join(", ", later.Take(3).Select(e => e.Text))}{(later.Count > 3 ? $" and {later.Count - 3} more" : "")}";
            title.text = name; status.text = text; Show(status, text != ""); stats.text = numbers; Show(stats, numbers != ""); portrait.style.backgroundImage = Icon(icon); Show(bar, progress >= 0); if (progress >= 0) fill.style.width = Length.Percent(progress * 100); Show(mix, many); if (many) ShowMix(list); ShowHold(mine && !many ? list[0] as Ship : null);
            if (mine && c.Own<Unit>().Any(u => u.CanDouse) && Game.Fires(me) > 0) key += "fire"; if (key + mine != shown) { shown = key + mine; BuildActions(mine); }
            foreach (var a in actions) Mark(a); if (hovered != null) ShowTip(hovered); if (selection.layout.height > 10) tooltip.style.bottom = selection.layout.height + 22;
        }

        /// <summary>What the ground does to a well.</summary>
        public static string WaterHere(float yield) => yield > 1 ? $" Wet ground: {yield * 100:0}% water." : yield < 1 ? $" Dry ground: only {yield * 100:0}% water." : "";
        string held;
        /// <summary>What lies in the hold of the selected ship.</summary>
        void ShowHold(Ship ship)
        {
            string now = ship ? string.Join(",", Balance.Gathered.Select(k => Mathf.FloorToInt(ship.Hold[k]))) : ""; Show(cargo, ship && ship.Loaded > .5f); if (now == held) return; held = now; cargo.Clear(); if (!ship) return;
            foreach (var k in Balance.Gathered) if (ship.Hold[k] >= 1) { var c = Box(cargo, "cost"); Picture(c, "icon-" + k.ToString().ToLowerInvariant()); Text(c, "", Mathf.FloorToInt(ship.Hold[k]) + Balance.Unit(k)); }
        }

        string mixed;
        void ShowMix(List<Entity> list)
        {
            var sorts = list.OfType<Unit>().GroupBy(u => u.Kind).OrderByDescending(g => g.Count()).Take(7).ToList(); string now = string.Join(",", sorts.Select(g => g.Key + ":" + g.Count() + ":" + Mathf.CeilToInt(g.Average(u => u.Life) * 10))); if (now == mixed) return; mixed = now; mix.Clear();
            foreach (var g in sorts) { var kind = g.Key; var b = Box(mix, "sort", true); Picture(b, IconOf(kind, g.First().Owner)); Text(b, "sort-count", g.Count().ToString()); var life = Box(Box(b, "sort-bar"), "sort-life"); life.style.width = Length.Percent(g.Average(u => u.Life) * 100); b.RegisterCallback<PointerDownEvent>(_ => Controls.Keep(e => e is Unit u && u.Kind == kind)); }
        }

        void BuildActions(bool mine)
        {
            actions.Clear(); actionRow.Clear(); hovered = null; Show(tooltip, false); if (!mine) return; var me = Game.Human; var first = Controls.Selection[0]; var c = Controls;
            if (first is Ship && c.Selection.Count == 1 && !me.Hearth && ((Ship)first).Kind == UnitKind.Hearthbearer) Action("Found Hearth", "Choose a shore. Your ship sails there and the crew builds your harbour.", IconOf(BuildingKind.Hearth, me), Balance.Buildings[BuildingKind.Hearth].Cost, () => me.Hearth ? "You already have a Hearth" : null, () => c.StartPlacing(BuildingKind.Hearth));
            if (first is Building { Complete: true } b && c.Selection.Count == 1)
            {
                void Troops(UnitKind k, Age? need) { var u = me.Info(k); Action(u.Name, u.Description + (u.People > 1 ? $" Takes the place of {u.People} people." : ""), IconOf(k, me), me.CostOf(k), () => b.WhyNot(k), () => Game.Orders.Train(b, k), "", need); }
                void Better(Upgrade u, Age? need, bool done = false) { var i = Balance.Upgrades[u]; Action(i.Name, i.Description, i.Icon, me.CostOf(u), () => b.WhyNot(u), () => Game.Orders.Make(b, u), "better", need, () => me.Buildings.Any(o => o.Making == u) ? "In work" : i.After is { } a && !me.Upgrades.Contains(a) ? "Later" : null, done); }
                bool Early(UnitKind k) => me.Info(k).Age > me.Age && !(k == UnitKind.Monk && b.Info.Landmark); var better = Balance.UpgradesAt(b.Kind).ToList(); var known = better.Where(me.Upgrades.Contains).ToList();
                Group("Train"); foreach (var k in b.Trains) if (!Early(k)) Troops(k, null); if (b.Queued > 0) Action("Cancel", "Takes the last one out of the queue. You get everything back.", "icon-stop", default, () => null, () => Game.Orders.Cancel(b));
                Group("Improvements you can make now"); foreach (var u in better.Except(known).Where(u => Balance.Upgrades[u].Age <= me.Age)) Better(u, null);
                for (var later = me.Age + 1; later <= Age.Dominion; later++) { var need = later; GroupFor(need); foreach (var k in b.Trains) if (Early(k) && me.Info(k).Age == need) Troops(k, need); foreach (var u in better) if (Balance.Upgrades[u].Age == need) Better(u, need); }
                Group("Done"); foreach (var u in known) Better(u, null, true);
                Group(b.Info.Prayers ? "Blessings" : "Merchants");
                if (b.Info.Prayers) foreach (var x in me.Civ.Blessings) { var i = Balance.Blessings[x]; Action(i.Name, i.Description, i.Icon, new Cost(faith: i.Faith), () => Game.WhyNot(me, x), () => { if (i.Aimed) c.StartAiming(Aim.Blessing, x); else Game.Orders.Cast(x); }, "blessing"); }
                if (b.Info.Merchants) for (int i = 0; i < Balance.Trades.Length; i++) { int deal = i; var t = Balance.Trades[i]; Action(t.Name, t.Sell ? $"The merchants pay {me.PriceOf(i):0} gold for {t.Amount:0} {Balance.NameOf(t.Kind)}. The price falls with every deal and recovers after a while." : $"You get {t.Amount:0} {Balance.NameOf(t.Kind)}. The price rises with every deal and recovers after a while.", "icon-" + t.Kind.ToString().ToLowerInvariant(), me.TradeCost(i), () => me.WhyNotTrade(), () => Game.Orders.Trade(deal), "trade"); }
            }
            if (c.SelectedVillagers.Any(v => !v.IsHunter) && c.Selection.All(e => e is Villager))
            {
                void Site(BuildingKind kind, Age? need) { var i = Balance.Buildings[kind]; Action(me.Civ.NameOf(kind), i.Description, IconOf(kind, me), i.Cost, () => Game.WhyNot(me, kind), () => c.StartPlacing(kind), "", need); }
                Group("Build"); foreach (var kind in Balance.BuildMenu) if (Balance.Buildings[kind].Age <= me.Age && !Balance.Military(kind)) Site(kind, null); Group("Army"); foreach (var kind in Balance.BuildMenu) if (Balance.Buildings[kind].Age <= me.Age && Balance.Military(kind)) Site(kind, null); Group("Walls and towers"); foreach (var kind in Balance.WallMenu) if (Balance.Buildings[kind].Age <= me.Age) Site(kind, null); Group($"Next age: choose one", "gold");
                if (me.NextAge != me.Age) foreach (var kind in me.LandmarksFor(me.NextAge)) { var i = Balance.Buildings[kind]; Action(i.Name, $"Landmark: brings you to the {Balance.AgeName(i.Age)}. {i.Description} You can build only one landmark for each age.", IconOf(kind, me), i.Cost, () => Game.WhyNot(me, kind), () => c.StartPlacing(kind), "landmark", null, () => me.LandmarkInWork is { } work ? work.Kind == kind ? "In work" : "Not now" : me.People < i.People ? $"{i.People} people" : null); }
                for (var later = me.Age + 1; later <= Age.Dominion; later++) { GroupFor(later); foreach (var kind in Balance.BuildMenu.Concat(Balance.WallMenu)) if (Balance.Buildings[kind].Age == later) Site(kind, later); }
            }
            Group("Orders"); if (c.Own<Unit>().Any(u => u.CanMan)) Action("Climb the walls", "Archers and hunters go up the closest wall of stone. From there they shoot further and are hard to hit. A right click on one wall does the same.", "icon-man", default, () => me.Buildings.Any(w => w.Complete && w.Info.Walk > 0) ? null : "Build a wall of stone first", c.ManWalls); if (c.Own<Fighter>().Any(f => f.Info.Attack > 0)) Action("Attack", "Click a place: they march there and attack everything on the way. Key F, or Ctrl and right click.", "icon-attack", default, () => null, () => c.StartAiming(Aim.AttackMove));
            if (c.Own<Ship>().Any(s => s.Passengers.Count > 0)) Action("Land", "Choose a place on land. The ship finds the closest shore and everybody goes ashore. A right click on land does the same.", "icon-unload", default, () => null, () => c.StartAiming(Aim.Land));
            if (c.Own<Ship>().Any() && me.Home) Action("Unload", "Sails to the closest Hearth or Dock and carries all goods ashore. A right click on a harbour does the same, and a ship that lies at anchor there unloads by itself.", "icon-cart", default, () => c.Own<Ship>().All(s => s.Loaded < 1) ? "The hold is empty" : null, c.UnloadSelected);
            if (c.Own<Soldier>().Any()) Action("Hold", "They stay where they are and fight only what comes close. Key G.", "icon-hold", default, () => null, c.HoldSelected);
            if (c.Selection.All(e => e is Building { Kind: not BuildingKind.Hearth })) Action("Tear down", "Press twice, and it is gone. Half of what it cost comes back. Key Delete.", "icon-raze", default, () => null, c.RazeSelected);
            if (Game.Fires(me) > 0 && c.Own<Unit>().Any(u => u.CanDouse)) Action("Put out the fire", "They fetch water from the closest well and run to the closest fire. A right click on a burning building does the same.", "icon-douse", default, () => Game.HasWater(me) ? null : "You need a finished well", c.DouseFires);
            if (first is Fighter or Monk) Action("Stop", "Drop everything. Key X.", "icon-stop", default, () => null, c.StopSelected);
        }

        // buttons stand in groups with a heading: what can be done now, what a later age brings, and what is done
        string groupName, groupStyle; VisualElement group; ActionItem hovered;
        void Group(string name, string style = "") { groupName = name; groupStyle = style; group = null; }
        void GroupFor(Age age) => Group($"From the {Balance.AgeName(age)} on ({Balance.Roman(age)})", "early");

        /// <summary>Shows at a glance why a button cannot be used: too early, something else first, or which goods are missing.</summary>
        void Mark(ActionItem a)
        {
            var me = Game.Human; bool early = a.Need > me.Age, no = !a.Done && !early && a.WhyNot() != null, poor = !a.Done && !early && !me.Stock.Has(a.Cost); var e = a.Button; e.EnableInClassList("early", early); e.EnableInClassList("done", a.Done); e.EnableInClassList("off", no); e.EnableInClassList("poor", poor && !no);
            string tag = a.Done ? "Done" : early ? "Age " + Balance.Roman(a.Need.Value) : a.Note?.Invoke() ?? ""; a.Tag.text = tag; Show(a.Tag, tag != "" && !early);
            string lacking = poor ? string.Join(",", Balance.Resources.Where(k => me.Stock[k] < a.Cost[k])) : ""; if (lacking == a.Lacking) return; a.Lacking = lacking; a.Lacks.Clear(); if (poor) foreach (var k in lacking.Split(',')) Picture(a.Lacks, "icon-" + k.ToLowerInvariant());
        }

        void ShowTip(ActionItem a)
        {
            var me = Game.Human; tipTitle.text = a.Name; tipText.text = a.Text; tipCosts.Clear(); if (!a.Done) foreach (var k in Balance.Resources) if (a.Cost[k] > 0) { var c = Box(tipCosts, "cost"); Picture(c, "icon-" + k.ToString().ToLowerInvariant()); bool low = me.Stock[k] < a.Cost[k]; Text(c, low ? "low" : "", (low ? $"{Mathf.FloorToInt(me.Stock[k])} of " : "") + a.Cost[k].ToString("0") + Balance.Unit(k)); }
            var why = a.Done ? null : a.Need > me.Age ? $"Too early: needs the {Balance.AgeName(a.Need.Value)} ({Balance.Roman(a.Need.Value)}). Build a landmark to reach the next age." : a.WhyNot() ?? (me.Stock.Has(a.Cost) ? null : "Not enough " + string.Join(" and ", Balance.Resources.Where(k => me.Stock[k] < a.Cost[k]).Select(k => k.ToString().ToLowerInvariant()))); tipWhy.text = why; Show(tipWhy, why != null); Show(tooltip, true);
        }

        void Action(string name, string text, string icon, Cost cost, Func<string> whyNot, Action run, string style = "", Age? need = null, Func<string> note = null, bool done = false)
        {
            if (group == null) { var g = Box(actionRow, "group"); Text(g, "heading " + groupStyle, groupName); group = Box(g, "group-row"); }
            var a = new ActionItem { Name = name, Text = text, Cost = cost, WhyNot = whyNot, Run = run, Need = need, Note = note, Done = done }; var b = Add(group, "action " + style, new Button(() => Run(a)) { focusable = false }); a.Button = b; int n = actions.Count + 1;
            Picture(b, icon); Text(b, "action-name", name); Text(b, "key", n < 10 ? n.ToString() : n < 19 ? "Shift " + (n - 9) : ""); a.Lacks = Box(b, "lacks"); a.Tag = Text(b, "tag"); actions.Add(a); Mark(a);
            b.RegisterCallback<PointerEnterEvent>(_ => { hovered = a; ShowTip(a); }); b.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == a) hovered = null; Show(tooltip, false); });
        }

        // ---------- minimap ----------
        void MapClick(Vector2 local, int button)
        {
            var size = mapImage.contentRect.size; var p = new Vector3((local.x / size.x - .5f) * IslandMap.Size, 0, (.5f - local.y / size.y) * IslandMap.Size);
            if (button == 0) Rig.Focus(p); else if (button == 1) Controls.Command(null, null, Game.Map.OnGround(p), UnityEngine.InputSystem.Keyboard.current?.ctrlKey.isPressed ?? false, UnityEngine.InputSystem.Keyboard.current?.shiftKey.isPressed ?? false);
        }

        void DrawMap()
        {
            int n = FogOfWar.N; var fog = Game.Fog; var mist = new Color32(27, 44, 58, 255);
            for (int i = 0; i < mapPixels.Length; i++) { var c = mapBase[i]; mapPixels[i] = !fog.CellExplored(i) ? mist : fog.CellVisible(i) ? c : new Color32((byte)(c.r * .58f), (byte)(c.g * .6f), (byte)(c.b * .66f), 255); }
            void Dot(Vector3 p, int r, Color32 c) { int x = (int)((p.x + IslandMap.Half) / FogOfWar.Cell), z = (int)((p.z + IslandMap.Half) / FogOfWar.Cell); for (int j = -r; j <= r; j++) for (int i = -r; i <= r; i++) if (x + i >= 0 && z + j >= 0 && x + i < n && z + j < n) mapPixels[(z + j) * n + x + i] = c; }
            foreach (var f in Game.Flotsam) if (f.Shown) { Dot(f.transform.position, 2, new Color32(30, 24, 12, 255)); Dot(f.transform.position, 1, new Color32(255, 214, 110, 255)); }
            foreach (var g in Game.Relics) if (!g.Carrier && !g.Home && fog.IsExplored(g.transform.position)) { Dot(g.transform.position, 2, new Color32(60, 40, 0, 255)); Dot(g.transform.position, 1, new Color32(255, 240, 170, 255)); }
            foreach (var p in Game.Players) foreach (var e in p.Entities) if (e.Present && (p == Game.Human || e.Shown)) { int r = e is Ship ? 3 : e is Building b ? b.Kind == BuildingKind.Hearth ? 4 : b.Info.Landmark ? 3 : 2 : 1; Dot(e.transform.position, r + 1, new Color32(12, 18, 24, 255)); Dot(e.transform.position, r, Color.Lerp(p.Color, Color.white, .3f)); }
            var eye = Rig.Pivot; float w = Rig.Distance * .55f; var turn = Quaternion.Euler(0, Rig.Yaw, 0); var q = new[] { new Vector3(-w, 0, -w * .6f), new(w, 0, -w * .6f), new(w * 1.4f, 0, w * .9f), new(-w * 1.4f, 0, w * .9f) };
            for (int k = 0; k < 4; k++) { Vector3 a = eye + turn * q[k], b = eye + turn * q[(k + 1) % 4]; for (float t = 0; t < 1; t += .015f) Dot(Vector3.Lerp(a, b, t), 0, new Color32(246, 236, 214, 255)); }
            pings.RemoveAll(p => Time.unscaledTime - p.since > 9); foreach (var (at, since) in pings) if ((Time.unscaledTime - since) % .8f < .5f) for (int a = 0; a < 40; a++) { float s = a * Mathf.PI / 20; Dot(at + new Vector3(Mathf.Cos(s), 0, Mathf.Sin(s)) * 34, 1, new Color32(255, 70, 50, 255)); }
            map.SetPixels32(mapPixels); map.Apply(false);
        }
    }
}
