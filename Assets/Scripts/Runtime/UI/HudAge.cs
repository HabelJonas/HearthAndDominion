using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The age at the top. Pointing at it shows what the next age needs and lets you build a landmark right there.</summary>
    public sealed partial class Hud
    {
        VisualElement ageBox, agePanel, needs, marks; Label ageNext, ageHow, ageOpens; Age? shownAge, announced; readonly List<(Label text, VisualElement row, ResourceKind? kind)> needRows = new();

        void BuildAge(VisualElement top)
        {
            ageBox = Box(top, "age", true); ageBox.name = "age"; Picture(ageBox, "icon-age"); var words = Box(ageBox, "age-words"); age = Text(words, "title"); ageText = Text(words, "workers");
            agePanel = Box(ageBox, "panel age-panel", true); ageNext = Text(agePanel, "title"); ageHow = Text(agePanel, "status"); needs = Box(agePanel, "needs"); marks = Box(agePanel, "marks"); ageOpens = Text(agePanel, "status"); Show(agePanel, false);
            ageBox.RegisterCallback<PointerEnterEvent>(_ => ShowAge(true)); ageBox.RegisterCallback<PointerLeaveEvent>(_ => ShowAge(false));
        }
        public void ShowAge(bool on) { Show(agePanel, on); if (on) RefreshAge(); }

        /// <summary>What is still missing for a landmark: "3 more people", "40 stone".</summary>
        static List<string> Missing(Player p, BuildingKind mark)
        {
            var info = Balance.Buildings[mark]; var list = new List<string>(); if (p.People < info.People) list.Add($"{info.People - p.People} more people");
            foreach (var k in Balance.Resources) if (p.Stock[k] < info.Cost[k]) list.Add($"{Mathf.CeilToInt(info.Cost[k] - p.Stock[k])} {k.ToString().ToLowerInvariant()}"); return list;
        }

        void RefreshAge()
        {
            var me = Game.Human; age.text = Balance.AgeName(me.Age); bool last = me.NextAge == me.Age; var work = me.LandmarkInWork; bool lit = me.Home && me.Home.Complete; var first = last ? default : me.LandmarksFor(me.NextAge).First(); var missing = last ? new List<string>() : Missing(me, first); string next = Balance.Roman(me.NextAge); bool ready = lit && !last && !work && missing.Count == 0;
            ageText.text = work ? $"Age {Balance.Roman(work.Info.Age)}: {work.Title} {work.Progress * 100:0}%" : last ? "V of V, the last age" : !lit ? $"I of V, {me.Civ.Name}" : ready ? $"Ready for age {next}. Point here" : $"For age {next}: {missing.FirstOrDefault()}{(missing.Count > 1 ? " ..." : "")}"; ageBox.EnableInClassList("ready", ready);
            if (ready && announced != me.NextAge) { announced = me.NextAge; Toast($"The {Balance.AgeName(me.NextAge)} is within reach. Point at the age at the top and choose a landmark."); }
            if (!Visible(agePanel)) return; if (shownAge != me.Age) { shownAge = me.Age; BuildNeeds(me, last); }
            if (last) { ageNext.text = "Dominion Age (V of V)"; ageHow.text = $"You have reached the last age. Destroy {Rival}'s Hearth and all landmarks to win."; return; }
            ageNext.text = $"Next: {Balance.AgeName(me.NextAge)} ({next} of V)";
            ageHow.text = work ? $"{work.Title} is {work.Progress * 100:0}% done, with {work.Builders} villager{(work.Builders == 1 ? "" : "s")} at work. {(work.Builders == 0 ? "Select villagers and right click it to go on." : "More villagers build faster.")}" : !lit ? "First found your Hearth. Then one landmark brings you to the next age." : ready ? "Everything is there. Click one of the two landmarks, then choose a flat place near your Hearth." : "Build one landmark to get there. It needs:";
            foreach (var (text, row, kind) in needRows)
            {
                float have = kind is { } k ? me.Stock[k] : me.People, want = kind is { } r ? Balance.Buildings[first].Cost[r] : Balance.Buildings[first].People; bool met = have >= want; row.EnableInClassList("met", met || work); string unit = kind is { } q ? Balance.Unit(q) : "";
                text.text = $"{Mathf.FloorToInt(have)} of {want:0}{unit} {(kind is { } n ? n.ToString().ToLowerInvariant() : "people")}{(met || work ? "" : kind != null ? $"   {Mathf.CeilToInt(want - have)} missing" : me.People >= me.Housing ? $"   {want - have:0} missing, build a house first" : $"   {want - have:0} missing, create villagers")}";
            }
            foreach (var m in marks.Children()) { m.EnableInClassList("off", !ready); m.EnableInClassList("chosen", work && work.Title == m.name); }
        }

        void BuildNeeds(Player me, bool last)
        {
            needs.Clear(); marks.Clear(); needRows.Clear(); Show(needs, !last); Show(marks, !last); Show(ageOpens, !last); if (last) return; var next = me.NextAge; var info = Balance.Buildings[me.LandmarksFor(next).First()];
            Need(null, IconOf(UnitKind.Villager, me)); foreach (var k in Balance.Resources) if (info.Cost[k] > 0) Need(k, "icon-" + k.ToString().ToLowerInvariant());
            foreach (var kind in me.LandmarksFor(next))
            {
                var i = Balance.Buildings[kind]; var b = Add(marks, "mark", new Button(() => Choose(kind)) { focusable = false, name = i.Name }); Picture(b, IconOf(kind, me)); Text(b, "goal", i.Name); Text(b, "mark-text", i.Description);
            }
            var built = Balance.BuildMenu.Where(k => Balance.Buildings[k].Age == next && Game.Offers(k)).Select(k => me.Civ.NameOf(k)).ToList(); int better = Balance.Upgrades.Count(u => u.Value.Age == next && Game.Offers(u.Key)); var troops = System.Enum.GetValues(typeof(UnitKind)).Cast<UnitKind>().Where(k => k != UnitKind.Hearthbearer && me.Info(k).Age == next && me.Info(k).Class != UnitClass.Civilian).Select(k => me.Info(k).Name);
            ageOpens.text = $"The {Balance.AgeName(next)} opens up: {string.Join(", ", built.Concat(troops).Distinct())}{(built.Count > 0 || troops.Any() ? " and " : "")}{better} improvements. All work gets faster.{(next == Age.Stronghold ? " Archers set buildings on fire." : "")}{(!Game.Setup.Goods ? "" : next switch { Age.Settlement => " From then on bread makes your people happy.", Age.Stronghold => $" From then on they want {Balance.NameOf(ResourceKind.Drink, me.Civ)} as well.", Age.Kingdom => " From then on they want good clothes as well.", _ => "" })}";
            void Need(ResourceKind? kind, string icon) { var row = Box(needs, "need"); Picture(row, icon); needRows.Add((Text(row, "need-text"), row, kind)); }
        }

        void Choose(BuildingKind kind)
        {
            var me = Game.Human; if (Game.WhyNot(me, kind) is { } why) { Toast(why + "."); return; } var missing = Missing(me, kind); if (missing.Count > 0) { Toast("Still missing: " + string.Join(", ", missing) + "."); return; }
            Controls.StartPlacing(kind); if (Controls.Placing != null) Show(agePanel, false);
        }
    }
}
