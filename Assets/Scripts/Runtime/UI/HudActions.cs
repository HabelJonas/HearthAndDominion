using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The buttons of the selection panel. They stand in groups with a heading: big ones for what can be done, small ones for what comes later or is done. Every row is an element of its own. Nothing here may break lines by itself: every button is rounded to whole pixels, so at odd window sizes a row was wider than its parts together and the last button fell out of the panel.</summary>
    public sealed partial class Hud
    {
        const float Big = 97, Small = 64, Room = 1262, Gap = 12; string groupName, groupStyle; bool small; VisualElement group; ActionItem hovered; int page;
        void Group(string name, string style = "", bool tiny = false) { groupName = name; groupStyle = style; small = tiny; group = null; }

        /// <summary>The buildings a villager can put up, always in the same order, so that every one keeps its place and its key through all ages.</summary>
        static IEnumerable<BuildingKind> OnPage(int page) => page switch { 0 => Balance.BuildMenu.Where(k => !Balance.Military(k) && !Balance.ForGoods(k) && k != BuildingKind.Lookout), Crafts => Balance.BuildMenu.Where(Balance.ForGoods), 2 => Balance.BuildMenu.Where(Balance.Military), _ => Balance.WallMenu.Prepend(BuildingKind.Lookout) };
        const int Crafts = 1, NextPage = 4; static readonly string[] pageNames = { "Village", "Goods", "Army", "Defence", "Next age" };
        /// <summary>No goods in matches without them, and nothing to choose after the last age.</summary>
        bool HasPage(int i) => i == Crafts ? Game.Setup.Goods : i != NextPage || Game.Human.NextAge != Game.Human.Age;
        /// <summary>The next page of the build menu, key Tab.</summary>
        public void TurnPage() { if (!Builds) return; int to = page; do to = (to + 1) % pageNames.Length; while (!HasPage(to)); Turn(to); }
        void Turn(int to) { page = to; BuildActions(true); Sounds.Here("click"); }
        bool Builds => Controls.SelectedVillagers.Any(v => !v.IsHunter) && Controls.Selection.All(e => e is Villager);

        void BuildActions(bool mine)
        {
            actions.Clear(); actionRow.Clear(); tabs.Clear(); hovered = null; Show(tooltip, false); if (!mine || !Builds) page = 0; if (!mine) return; var me = Game.Human; var first = Controls.Selection[0]; var c = Controls; Group("Orders");
            if (first is Ship && c.Selection.Count == 1 && !me.Hearth && ((Ship)first).Kind == UnitKind.Hearthbearer) Action("Found Hearth", "Choose a shore. Your ship sails there and the crew builds your harbour.", IconOf(BuildingKind.Hearth, me), Balance.Buildings[BuildingKind.Hearth].Cost, () => me.Hearth ? "You already have a Hearth" : null, () => c.StartPlacing(BuildingKind.Hearth));
            if (first is Building { Complete: true } b && c.Selection.Count == 1) ForBuilding(b, me, c); if (Builds) ForBuilders(me, c); ForOrders(first, me, c); Arrange();
        }

        void ForBuilding(Building b, Player me, Controls c)
        {
            void Troops(UnitKind k, Age? need) { var u = me.Info(k); Action(u.Name, u.Description + (u.People > 1 ? $" Takes the place of {u.People} people." : ""), IconOf(k, me), me.CostOf(k), () => b.WhyNot(k), () => Game.Orders.Train(b, k), "", need); }
            void Better(Upgrade u, Age? need, bool done = false) { var i = Balance.Upgrades[u]; Action(i.Name, i.Description, i.Icon, me.CostOf(u), () => b.WhyNot(u), () => Game.Orders.Make(b, u), "better", need, () => me.Buildings.Any(o => o.Making == u) ? "In work" : i.After is { } a && !me.Upgrades.Contains(a) ? "Later" : null, done); }
            bool Early(UnitKind k) => me.Info(k).Age > me.Age && !(k == UnitKind.Monk && b.Info.Landmark); var better = Balance.UpgradesAt(b.Kind).Where(Game.Offers).ToList(); var known = better.Where(me.Upgrades.Contains).ToList();
            if (b.Info.Prayers)
            {
                Group("Prayer"); for (int i = 1; i <= Balance.Patrons; i++) { int n = i; var p = me.Civ.Patrons[i - 1]; Action(p.Name, p.Text, p.Icon, default, () => null, () => c.CallToPrayer(b, n), "patron", null, () => PatronNote(n), live: () => PatronText(n)).Lit = () => me.Patrons >= n; }
                Action("Back to work", "All villagers who pray here go back to what they did before. Monks stay.", "icon-backtowork", default, () => b.Congregation.Any(u => u is Villager) ? null : "No villager prays here", () => c.EndPrayer(b));
                Group("Blessings"); foreach (var x in Game.BlessingsOf(me)) { var i = Balance.Blessings[x]; Action(i.Name, i.Description, i.Icon, new Cost(faith: Game.FaithFor(me, x)), () => Game.WhyNot(me, x), () => { if (i.Aimed) c.StartAiming(Aim.Blessing, x); else Game.Orders.Cast(x); }, "blessing"); }
            }
            Group("Train"); foreach (var k in b.Trains) if (!Early(k)) Troops(k, null); if (b.Queued > 0) Action("Cancel", "Takes the last one out of the queue. You get everything back.", "icon-stop", default, () => null, () => Game.Orders.Cancel(b));
            Group("Improvements"); foreach (var u in better.Except(known).Where(u => Balance.Upgrades[u].Age <= me.Age)) Better(u, null);
            Group("Merchants"); if (b.Info.Merchants) for (int i = 0; i < Balance.Trades.Length; i++) { int deal = i; var t = Balance.Trades[i]; Action(t.Name, t.Sell ? $"The merchants pay {me.PriceOf(i):0} gold for {t.Amount:0} {Balance.NameOf(t.Kind)}. The price falls with every deal and recovers after a while." : $"You get {t.Amount:0} {Balance.NameOf(t.Kind)}. The price rises with every deal and recovers after a while.", "icon-" + t.Kind.ToString().ToLowerInvariant(), me.TradeCost(i), () => me.WhyNotTrade(), () => Game.Orders.Trade(deal), "trade"); }
            Group("Later", "early", true); for (var later = me.Age + 1; later <= Age.Dominion; later++) { var need = later; foreach (var k in b.Trains) if (Early(k) && me.Info(k).Age == need) Troops(k, need); foreach (var u in better) if (Balance.Upgrades[u].Age == need) Better(u, need); }
            Group("Done", "", true); foreach (var u in known) Better(u, null, true);
        }

        /// <summary>What stands on the picture of a patron: does he help, is he on the way, or how many prayers are missing?</summary>
        string PatronNote(int n) { var me = Game.Human; if (me.Patrons >= n) return me.PatronsFor(me.Prayers()) >= n ? "Helps" : "Leaving"; int missing = Balance.PrayersFor(n, me.People) - me.Prayers(true); return missing <= 0 ? "Soon" : $"{missing} more"; }
        string PatronText(int n)
        {
            var me = Game.Human; var p = me.Civ.Patrons[n - 1]; int want = Balance.PrayersFor(n, me.People), now = me.Prayers(), coming = me.Prayers(true); return $"{p.Text}\n\n{p.Name} helps as long as {want} prayers rise up, for a town of {me.People} people. Now there are {now}{(coming > now ? $", and {coming - now} more on the way" : "")}. A villager counts once, a monk three times.{(want > coming ? "\n\nA click calls the closest villagers. They remember their work." : "")}";
        }

        void ForBuilders(Player me, Controls c)
        {
            if (!HasPage(page)) page = 0; bool Ready(BuildingKind k) => Game.WhyNot(me, k) == null && me.Stock.Has(Balance.Buildings[k].Cost);
            for (int i = 0; i < pageNames.Length; i++)
            {
                if (!HasPage(i)) continue; int to = i; var need = i == NextPage ? me.Age : OnPage(i).Min(k => Balance.Buildings[k].Age); var tab = Add(tabs, "tab", new Button(() => Turn(to)) { text = need > me.Age ? $"{pageNames[i]}  <color=#c98a5e><size=75%>{Balance.Roman(need)}</size></color>" : pageNames[i], focusable = false, name = "page " + pageNames[i] }); tab.EnableInClassList("on", page == i); tab.EnableInClassList("early", need > me.Age);
                if (i == NextPage && me.LandmarksFor(me.NextAge).Any(Ready)) tab.AddToClassList("ready");
            }
            Text(tabs, "tab-hint", "Tab key: next page"); Group("");
            if (page != NextPage) foreach (var kind in OnPage(page)) { var i = Balance.Buildings[kind]; var k = kind; Action(me.Civ.NameOf(k), me.Civ.TextOf(k), IconOf(k, me), i.Cost, () => Game.WhyNot(me, k), () => c.StartPlacing(k), "", i.Age > me.Age ? i.Age : null); }
            else foreach (var kind in me.LandmarksFor(me.NextAge)) { var i = Balance.Buildings[kind]; var k = kind; Action(i.Name, $"Landmark: brings you to the {Balance.AgeName(i.Age)}. {i.Description} You can build only one landmark for each age.", IconOf(k, me), i.Cost, () => Game.WhyNot(me, k), () => c.StartPlacing(k), "landmark", null, () => me.LandmarkInWork is { } work ? work.Kind == k ? "In work" : "Not now" : me.People < i.People ? $"{i.People} people" : null, false, null, i.Description); }
        }

        void ForOrders(Entity first, Player me, Controls c)
        {
            Group(Builds ? "" : "Orders"); if (c.Own<Unit>().Any(u => u.CanMan)) Action("Climb the walls", "Archers and hunters go up the closest wall of stone. From there they shoot further and are hard to hit. A right click on one wall does the same.", "icon-man", default, () => me.Buildings.Any(w => w.Complete && w.Info.Walk > 0) ? null : "Build a wall of stone first", c.ManWalls); if (c.Own<Fighter>().Any(f => f.Info.Attack > 0)) Action("Attack", "Click a place: they march there and attack everything on the way. Key F, or Ctrl and right click.", "icon-attack", default, () => null, () => c.StartAiming(Aim.AttackMove), key: "F");
            if (c.Own<Ship>().Any(s => s.Passengers.Count > 0)) Action("Land", "Choose a place on land. The ship finds the closest shore and everybody goes ashore. A right click on land does the same.", "icon-unload", default, () => null, () => c.StartAiming(Aim.Land));
            if (c.Own<Ship>().Any() && me.Home) Action("Unload", "Sails to the closest Hearth or Dock and carries all goods ashore. A right click on a harbour does the same, and a ship that lies at anchor there unloads by itself.", "icon-cart", default, () => c.Own<Ship>().All(s => s.Loaded < 1) ? "The hold is empty" : null, c.UnloadSelected);
            if (c.Own<Soldier>().Any()) Action("Hold", "They stay where they are and fight only what comes close. Key G.", "icon-hold", default, () => null, c.HoldSelected, key: "G");
            if (Game.Fires(me) > 0 && c.Own<Unit>().Any(u => u.CanDouse)) Action("Put out the fire", "They fetch water from the closest well and run to the closest fire. A right click on a burning building does the same.", "icon-douse", default, () => Game.HasWater(me) ? null : "You need a finished well", c.DouseFires);
            if (first is Fighter or Monk) Action("Stop", "Drop everything. Key X.", "icon-stop", default, () => null, c.StopSelected, key: "X");
            if (c.Selection.All(e => e is Building { Kind: not BuildingKind.Hearth })) Action("Tear down", "Press twice, and it is gone. Half of what it cost comes back. Key Delete.", "icon-raze", default, () => null, c.RazeSelected, key: "Del");
        }

        /// <summary>One button. key: it has a key of its own and needs no number. words: a wide card that says what it brings.</summary>
        ActionItem Action(string name, string text, string icon, Cost cost, Func<string> whyNot, Action run, string style = "", Age? need = null, Func<string> note = null, bool done = false, string key = null, string words = null, Func<string> live = null)
        {
            if (group == null) { var g = Box(actionRow, small ? "group small-ones" : "group"); if (groupName != "") Text(g, "heading " + groupStyle, groupName); group = Box(g, ""); }
            var a = new ActionItem { Name = name, Text = text, Cost = cost, WhyNot = whyNot, Run = run, Need = need, Note = note, Done = done, Live = live, Counted = !small && key == null }; var b = Add(group, "action " + style + (words != null ? " card-tile" : ""), new Button(() => Run(a)) { focusable = false, name = "do " + name }); a.Button = b; int n = a.Counted ? actions.Count(x => x.Counted) + 1 : 0;
            Picture(b, icon); if (words != null) { var w = Box(b, "card-words"); Text(w, "goal", name); Text(w, "mark-text", words); } else if (!small) Text(b, "action-name", name); a.Lacks = Box(b, "lacks"); a.Tag = Text(b, "tag"); string label = key ?? (n is > 0 and < 11 ? (n % 10).ToString() : n is > 10 and < 21 ? "Shift " + (n - 10) % 10 : ""); if (label != "") Text(b, "key", label); actions.Add(a); Mark(a);
            b.RegisterCallback<PointerEnterEvent>(_ => { hovered = a; ShowTip(a); }); b.RegisterCallback<PointerLeaveEvent>(_ => { if (hovered == a) hovered = null; Show(tooltip, false); }); return a;
        }

        /// <summary>Puts the buttons into rows and the groups beside each other as long as there is room. Small buttons stand two high, which is exactly as tall as a big one. When one line is not enough, all lines get about the same length.</summary>
        void Arrange()
        {
            var groups = new List<(VisualElement box, float wide)>(); foreach (var g in actionRow.Children())
            {
                var all = g[g.childCount - 1]; var buttons = all.Children().ToList(); bool tiny = g.ClassListContains("small-ones"), cards = buttons[0].ClassListContains("card-tile"); float one = tiny ? Small : cards ? 446 : Big; int across = Mathf.Min(Mathf.FloorToInt(Room / one), tiny ? (buttons.Count + 1) / 2 : buttons.Count);
                for (int i = 0; i < buttons.Count; i += across) { var row = Box(all, "buttons-row"); for (int k = i; k < Mathf.Min(i + across, buttons.Count); k++) row.Add(buttons[k]); }
                groups.Add((g, Mathf.Max(across * one, g.childCount > 1 ? ((Label)g[0]).text.Length * 7.6f : 0)));
            }
            int Lines(float room, bool fill = false) { int n = 0; float used = 0; VisualElement line = null; foreach (var (box, wide) in groups) { if (n == 0 || used + wide > room) { n++; used = 0; if (fill) line = Box(actionRow, "line"); } used += wide + Gap; line?.Add(box); } return n; }
            float limit = Room; int most = Lines(Room); while (most > 1 && limit > 300 && Lines(limit - 20) == most) limit -= 20; Lines(limit, true);
        }

        /// <summary>Shows at a glance why a button cannot be used: too early, something else first, or which goods are missing.</summary>
        void Mark(ActionItem a)
        {
            var me = Game.Human; bool early = a.Need > me.Age, no = !a.Done && !early && a.WhyNot() != null, poor = !a.Done && !early && !me.Stock.Has(a.Cost); var e = a.Button; e.EnableInClassList("early", early); e.EnableInClassList("done", a.Done); e.EnableInClassList("off", no); e.EnableInClassList("poor", poor && !no); if (a.Lit != null) e.EnableInClassList("lit", a.Lit());
            string tag = a.Done ? "" : early ? (a.Counted ? "Age " : "") + Balance.Roman(a.Need.Value) : a.Note?.Invoke() ?? ""; a.Tag.text = tag; Show(a.Tag, tag != "");
            string lacking = poor && (tag == "" || a.Button.ClassListContains("card-tile")) ? string.Join(",", Balance.Resources.Where(k => me.Stock[k] < a.Cost[k])) : ""; if (lacking == a.Lacking) return; a.Lacking = lacking; a.Lacks.Clear(); if (lacking != "") foreach (var k in lacking.Split(',')) Picture(a.Lacks, "icon-" + k.ToLowerInvariant());
        }

        void ShowTip(ActionItem a)
        {
            var me = Game.Human; tipTitle.text = a.Name; tipText.text = a.Live?.Invoke() ?? a.Text; tipCosts.Clear(); if (!a.Done) foreach (var k in Balance.Resources) if (a.Cost[k] > 0) { var c = Box(tipCosts, "cost"); Picture(c, "icon-" + k.ToString().ToLowerInvariant()); bool low = me.Stock[k] < a.Cost[k]; Text(c, low ? "low" : "", (low ? $"{Mathf.FloorToInt(me.Stock[k])} of " : "") + a.Cost[k].ToString("0") + Balance.Unit(k)); }
            var why = a.Done ? null : a.Need > me.Age ? $"Too early: needs the {Balance.AgeName(a.Need.Value)} ({Balance.Roman(a.Need.Value)}). Build a landmark to reach the next age." : a.WhyNot() ?? (me.Stock.Has(a.Cost) ? null : "Not enough " + string.Join(" and ", Balance.Resources.Where(k => me.Stock[k] < a.Cost[k]).Select(k => k.ToString().ToLowerInvariant()))); tipWhy.text = why; Show(tipWhy, why != null); Show(tooltip, true);
        }
    }
}
