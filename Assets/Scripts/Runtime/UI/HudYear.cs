using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The time of the year at the top: how long it is until it snows, or until spring. Pointing at it shows what the winter does, and whether there is enough in store for it.</summary>
    public sealed partial class Hud
    {
        VisualElement yearBox, yearPanel, yearIcon, yearFill, yearNeeds; Label yearName, yearText, yearTitle, yearHow, yearFor, yearMore; string yearShown; readonly List<(ResourceKind kind, VisualElement row, Label text)> yearRows = new();
        static readonly string[] Ordinal = { "", "first", "second", "third" };

        void BuildYear(VisualElement top)
        {
            yearBox = Box(top, "year", true); yearBox.name = "year"; yearIcon = Picture(yearBox, "icon-spring"); var words = Box(yearBox, "year-words"); yearName = Text(words, "meal-time"); yearText = Text(words, "workers"); yearFill = Box(Box(words, "bar"), "fill");
            yearPanel = Box(yearBox, "panel age-panel year-panel", true); yearTitle = Text(yearPanel, "title"); yearHow = Text(yearPanel, "status"); yearFor = Text(yearPanel, "heading"); yearNeeds = Box(yearPanel, "needs"); yearMore = Text(yearPanel, "status"); Show(yearPanel, false);
            foreach (var k in new[] { ResourceKind.Food, ResourceKind.Water, ResourceKind.Wood }) { var row = Box(yearNeeds, "need"); Picture(row, "icon-" + k.ToString().ToLowerInvariant()); yearRows.Add((k, row, Text(row, "need-text"))); }
            yearBox.RegisterCallback<PointerEnterEvent>(_ => ShowYear(true)); yearBox.RegisterCallback<PointerLeaveEvent>(_ => ShowYear(false)); Show(yearBox, false);
        }
        public void ShowYear(bool on) { Show(yearPanel, on); if (on) RefreshYear(); }
        static string Minutes(float seconds) { int s = Mathf.Max(0, Mathf.CeilToInt(seconds)); return $"{s / 60}:{s % 60:00}"; }

        void RefreshYear()
        {
            bool on = Game.Setup.Winters; Show(yearBox, on); if (!on) return; var y = Game.Year; var me = Game.Human; bool ends = y.Thin > 0 && y.Adrift <= 0 && y.Winter > 1; float warm = Balance.YearSeconds - Balance.WinterSeconds, colder = Balance.ColdDoubles - y.Passed % Balance.ColdDoubles; bool grows = Game.Firewood >= Balance.Firewood(y) - .001f;
            string icon = y.Great ? "icon-greatwinter" : "icon-" + y.Season.ToString().ToLowerInvariant(); if (icon != yearShown) { yearShown = icon; yearIcon.style.backgroundImage = Icon(icon); }
            yearName.text = y.Great ? "The great winter" : y.IsWinter ? $"The {Ordinal[y.Winter]} winter" : y.Season.ToString(); yearText.text = y.Great ? grows ? $"twice as cold in {Minutes(colder)}" : "it will not end" : ends ? $"the ice breaks in {Minutes(y.Left)}" : y.IsWinter ? $"spring in {Minutes(y.Left)}" : $"{(y.Winter == 1 ? "first snow" : y.Winter == 2 ? "hard winter" : "great winter")} in {Minutes(y.Left)}";
            yearFill.style.width = Length.Percent(100 * (y.Great ? 1 - colder / Balance.ColdDoubles : y.IsWinter ? y.Passed / Balance.WinterSeconds : 1 - y.Left / warm)); yearBox.EnableInClassList("soon", y.Season == Season.Autumn); yearBox.EnableInClassList("cold", y.IsWinter); yearText.EnableInClassList("low", ends);
            if (!Visible(yearPanel)) return; bool last = y.Winter == Balance.Winters; int people = me.People, farmers = y.IsWinter ? me.Villagers.Count(v => v.Plot) : me.Buildings.Sum(b => b.Field && b.Source ? b.Source.Workers : 0);
            yearTitle.text = last ? "The great winter" : $"The {Ordinal[y.Winter]} winter"; string when = y.IsWinter ? last ? "It stays until one of you has won. " : $"It is over in {Minutes(y.Left)}. " : last ? $"It begins in {Minutes(y.Left)} and stays until one of you has won. " : $"It begins in {Minutes(y.Left)} and takes {Balance.WinterSeconds / 60:0} minutes. ";
            yearHow.text = when + y.Winter switch
            {
                1 => "A mild one: the fields rest, and people need firewood at every meal. Ships can still sail.",
                2 => $"A hard one: the fields rest, wells give a third of their water, and fishers catch half. The narrow waters freeze. You can cross them on foot, ships close to the shore are stuck, and whoever is on the ice when it breaks drowns.",
                _ => "The whole sea freezes. No ship can sail, and armies can walk anywhere." + (grows ? $" It gets colder all the time: every {Balance.ColdDoubles / 60:0} minutes a meal takes twice as much firewood. Whoever has none left loses the fire in the Hearth and in the landmarks, and with it the match." : "")
            };
            int meals = Game.MealsOfWinter(me); yearFor.text = $"{(!last ? y.IsWinter ? "Until spring" : "For this winter" : y.IsWinter ? $"For the next {meals} meals" : $"For its first {meals} meals")} your {people} people need"; Show(yearFor, people > 0); Show(yearNeeds, people > 0);
            foreach (var (kind, row, text) in yearRows) { float need = Game.Takes(me, kind), have = me.Stock[kind]; bool met = have >= need; row.EnableInClassList("met", met); text.text = $"{need:0}{Balance.Unit(kind)} {(kind == ResourceKind.Wood ? "firewood" : kind.ToString().ToLowerInvariant())}, {(met ? "all in store" : $"only {Mathf.FloorToInt(have)}{Balance.Unit(kind)} in store")}"; }
            string all = farmers == 1 ? "Your farmer goes" : $"Your {farmers} farmers go"; yearMore.text = !Game.WinterFor(me) && y.IsWinter ? "A blessing keeps the cold away from your land for a while." : farmers == 0 ? y.IsWinter ? "Fishers, hunters, miners and builders can go on working." : "Wells, fishers, hunters, mines and building sites go on working." : y.IsWinter ? last ? "" : $"{(farmers == 1 ? "Your farmer returns" : $"Your {farmers} farmers return")} to the fields in spring." : $"{all} for firewood while the fields rest, unless you have other work for them."; Show(yearMore, yearMore.text != "");
        }

        /// <summary>What the time of the year does to a building, or null.</summary>
        string InWinter(Building b)
        {
            var y = Game.Year; string until = y.Great ? "The great winter has frozen it" : "Frozen until spring"; if (b.Fades) return "The fire goes out, because there is no firewood. It loses a tenth of its strength at every meal"; if (b.Field && b.Field.Rests) return y.Great ? "Lies under the snow. Nothing grows here any more" : "Rests under the snow until spring. The farmers come back by themselves";
            if (b.Field && Game.Flow(b) > 1) return $"Harvest time: half as much again. {b.Source.Workers}/{b.Source.Slots} villagers working here"; if (b.Kind == BuildingKind.Well && Game.Flow(b) < 1) return $"{until}, but there is a hole in the ice: a third of the water, and buckets take longer. {b.Source.Workers}/{b.Source.Slots} villagers draw water here"; if (b.Kind == BuildingKind.FisherHut && Game.Flow(b) < 1) return $"People fish through holes in the ice and catch half as much. {b.Source.Workers}/{b.Source.Slots} at work"; if (b.Kind == BuildingKind.Dock && Game.IcedIn(b)) return $"Frozen in{(b.Queued > 0 ? ", and so is the ship on the slipway" : "")}. {(y.Great ? "No ship will sail again" : "No ship can leave before the ice breaks")}"; return null;
        }

        // ---------- snow and ice on the map ----------
        float[] mapShore; Color32[] mapWinter; float mapSnow, mapIce, mapThin;
        static readonly Color32 SnowOnMap = new(214, 221, 228, 255), IceOnMap = new(150, 178, 193, 255), ThinOnMap = new(92, 124, 142, 255);
        /// <summary>The map as it looks at this time of the year. It is painted again only when snow or ice have changed.</summary>
        Color32[] MapNow()
        {
            var y = Game.Year; if (y.Snow <= .01f && y.Ice <= 0) { mapSnow = mapIce = mapThin = 0; return mapBase; } int n = mapBase.Length;
            if (mapShore == null) { mapShore = new float[n]; var nav = Game.Map.Nav; for (int i = 0; i < n; i++) { var p = new Vector3((i % FogOfWar.N + .5f) * FogOfWar.Cell - IslandMap.Half, 0, (i / FogOfWar.N + .5f) * FogOfWar.Cell - IslandMap.Half); mapShore[i] = Game.Map.HeightAt(p) > 0 ? 0 : Mathf.Max(.1f, nav.FarFromShore(p)); } mapWinter = new Color32[n]; mapSnow = -1; }
            float ice = y.Ice * (1 - y.Adrift); if (Mathf.Abs(mapSnow - y.Snow) < .04f && Mathf.Abs(mapIce - ice) < 1 + ice * .04f && Mathf.Abs(mapThin - y.Thin) < .1f) return mapWinter; mapSnow = y.Snow; mapIce = ice; mapThin = y.Thin; var frozen = Color32.Lerp(IceOnMap, ThinOnMap, y.Thin);
            for (int i = 0; i < n; i++) { float d = mapShore[i]; mapWinter[i] = d <= 0 ? Color32.Lerp(mapBase[i], SnowOnMap, y.Snow * .74f) : d <= ice ? frozen : mapBase[i]; } return mapWinter;
        }
    }
}
