using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The sun at the top: how much faith there is, how many pray, and three steps that fill up while they do. Pointing at it explains all of it.</summary>
    public sealed partial class Hud
    {
        VisualElement faithPanel; Label faithTitle, faithText, faithHow; readonly List<VisualElement> steps = new(); readonly List<(VisualElement row, VisualElement icon, Label name, Label state)> helpers = new();

        void BuildFaith(VisualElement box, VisualElement words)
        {
            faithBox = box; box.name = "faith"; box.AddToClassList("faith"); var bar = Box(words, "grace"); for (int i = 0; i < Balance.Patrons; i++) steps.Add(Box(Box(bar, "grace-step"), "grace-fill"));
            faithPanel = Box(box, "panel faith-panel"); faithTitle = Text(faithPanel, "title", "Faith and prayer"); faithText = Text(faithPanel, "status"); for (int i = 0; i < Balance.Patrons; i++) { var row = Box(faithPanel, "patron-row"); var icon = Picture(row, "icon-faith"); var t = Box(row, "patron-words"); helpers.Add((row, icon, Text(t, "goal"), Text(row, "patron-state"))); Text(t, "status"); }
            faithHow = Text(faithPanel, "status"); Show(faithPanel, false); box.RegisterCallback<PointerEnterEvent>(_ => ShowFaith(true)); box.RegisterCallback<PointerLeaveEvent>(_ => ShowFaith(false));
        }
        public void ShowFaith(bool on) { Show(faithPanel, on); if (on) RefreshFaith(); }

        /// <summary>How many kneel at this temple, and how many are still walking there.</summary>
        static string Praying(Building b) { int here = b.Congregation.Count(u => u && u.IsPraying), coming = b.Praying - here; return $"{(here == 0 ? "Nobody prays" : here == 1 ? "1 person prays" : $"{here} people pray")} here{(coming > 0 ? $", {coming} on the way" : "")}"; }

        void RefreshFaith()
        {
            var me = Game.Human; for (int i = 0; i < steps.Count; i++) { steps[i].style.width = Length.Percent(100 * Mathf.Clamp01(me.Grace - i)); steps[i].parent.EnableInClassList("full", me.Patrons > i); } if (!Visible(faithPanel)) return;
            int now = me.Prayers(), soon = me.Prayers(true), heard = me.PatronsFor(now); string beast = me.Info(UnitKind.Beast).Name; faithText.text = $"{Mathf.FloorToInt(me.Stock[ResourceKind.Faith])} faith, and {me.FaithRate * 60:0} more every minute. It pays for blessings and calls the {beast}. While enough people pray, heaven also helps everyone:";
            for (int i = 0; i < helpers.Count; i++)
            {
                var (row, icon, name, state) = helpers[i]; var p = me.Civ.Patrons[i]; bool on = me.Patrons > i; icon.style.backgroundImage = Icon(p.Icon); name.text = p.Name; ((Label)name.parent[1]).text = p.Text; row.EnableInClassList("on", on); int want = Balance.PrayersFor(i + 1, me.People);
                state.text = on ? heard > i ? "helps you" : $"leaves in {Mathf.CeilToInt((me.Grace - i) * Balance.GraceGoes)} s" : heard > i ? $"hears you in {Mathf.CeilToInt((i + 1 - me.Grace) * Balance.GraceComes)} s" : soon >= want ? "they are on their way" : $"needs {want - soon} more";
            }
            var temple = me.Civ.NameOf(BuildingKind.Temple).ToLowerInvariant(); faithHow.text = $"{(now == 0 ? "No prayers" : now == 1 ? "One prayer" : now + " prayers")} rise up now, from {me.People} people. Send villagers or monks to a {temple} with a right click. A villager counts once, a monk three times.";
        }
    }
}
