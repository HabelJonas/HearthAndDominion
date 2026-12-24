using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The mood at the top: a face, a word, and one light for every good that people know. Pointing at it lists every reason, what the mood does, and how long the goods in the stores last.</summary>
    public sealed partial class Hud
    {
        VisualElement moodBox, moodPanel, moodFace, moodRows, moodGoods, moodLights; Label moodWord, moodTitle, moodHow, moodFor; string faceShown; readonly List<(VisualElement row, VisualElement icon, Label text, Label points)> reasons = new(); readonly Dictionary<ResourceKind, (VisualElement row, Label text)> goodRows = new(); readonly Dictionary<ResourceKind, VisualElement> lights = new();

        void BuildMood(VisualElement top)
        {
            moodBox = Box(top, "mood", true); moodBox.name = "mood"; moodFace = Picture(moodBox, "icon-mood3"); var words = Box(moodBox, "mood-words"); moodWord = Text(words, "meal-time"); moodLights = Box(words, "mood-lights"); foreach (var k in Balance.Goods) lights[k] = Box(moodLights, "mood-light");
            moodPanel = Box(moodBox, "panel age-panel mood-panel", true); moodTitle = Text(moodPanel, "title"); moodHow = Text(moodPanel, "status"); moodRows = Box(moodPanel, "needs"); moodFor = Text(moodPanel, "heading", "In your stores"); moodGoods = Box(moodPanel, "needs"); foreach (var k in Balance.Goods) { var row = Box(moodGoods, "need"); Box(row, "icon"); goodRows[k] = (row, Text(row, "need-text")); } Show(moodPanel, false);
            moodBox.RegisterCallback<PointerEnterEvent>(_ => ShowMood(true)); moodBox.RegisterCallback<PointerLeaveEvent>(_ => ShowMood(false)); Show(moodBox, false);
        }
        public void ShowMood(bool on) { Show(moodPanel, on); if (on) RefreshMood(); }

        void RefreshMood()
        {
            var me = Game.Human; bool on = me.Cares && me.Home && me.Home.Complete; Show(moodBox, on); if (!on) return; float mood = me.Spirits; int face = mood >= 85 ? 5 : mood >= Balance.Joy ? 4 : mood >= Balance.Fine ? 3 : mood >= Balance.Anger ? 2 : 1; string icon = "icon-mood" + face; if (icon != faceShown) { faceShown = icon; moodFace.style.backgroundImage = Icon(icon); }
            float way = me.Leaning - mood; moodWord.text = $"{Player.MoodName(mood)} {mood:0}"; moodWord.EnableInClassList("low", mood < Balance.Fine); moodBox.EnableInClassList("glad", mood >= Balance.Joy); foreach (var (k, light) in lights) { bool known = me.Knows(k); float s = me.Served(k); Show(light, known); light.EnableInClassList("some", s > .05f); light.EnableInClassList("all", s > .95f); light.EnableInClassList("missed", s <= .05f && me.Expects(k)); }
            if (!Visible(moodPanel)) return; moodTitle.text = $"{Player.MoodName(mood)}: {mood:0} of 100"; float work = me.MoodRate; string pace = work > 1.004f ? $"Everyone works {work * 100 - 100:0}% faster." : work < .996f ? $"Everyone works {100 - work * 100:0}% slower." : "Everyone works as usual.";
            string folk = mood >= Balance.Joy ? me.VillagerCount >= Balance.Settlers ? "" : me.People >= me.Housing ? " Others would like to live with you, but there is no free bed." : $" Newcomers arrive by themselves, about every {Balance.NextSettler(mood):0} seconds, while there are free beds." : mood < Balance.Anger ? " People leave your town." : $" From {Balance.Joy:0} on newcomers arrive by themselves, below {Balance.Anger:0} people leave.";
            moodHow.text = pace + folk + (Mathf.Abs(way) < 1.5f ? "" : $" It is {(way > 0 ? "rising" : "falling")} towards {me.Leaning:0}."); var why = me.Feelings(); while (reasons.Count < why.Count) { var row = Box(moodRows, "need reason"); reasons.Add((row, Box(row, "icon"), Text(row, "need-text"), Text(row, "points"))); }
            for (int i = 0; i < reasons.Count; i++)
            {
                var (row, picture, text, points) = reasons[i]; Show(row, i < why.Count); if (i >= why.Count) continue; var f = why[i]; if (picture.name != f.Icon) { picture.name = f.Icon; picture.style.backgroundImage = Icon(f.Icon == "icon-house" ? IconOf(BuildingKind.House, me) : f.Icon == "icon-landmarks" ? "icon-age" : f.Icon == "icon-nobed" ? "icon-rooms" : f.Icon == "icon-crowd" ? IconOf(UnitKind.Villager, me) : f.Icon); } text.text = f.Text; points.text = i == 0 ? $"{f.Points:0}" : f.Points > 0 ? $"+{f.Points:0}" : $"\u2212{-f.Points:0}"; points.EnableInClassList("low", f.Points < 0); points.EnableInClassList("met", f.Points > 0 && i > 0);
            }
            bool any = false; foreach (var (k, (row, text)) in goodRows)
            {
                Show(row, me.Knows(k)); if (!me.Knows(k)) continue; any = true; string name = Balance.NameOf(k, me.Civ), picture = Balance.IconOf(k, me.Civ); var image = row[0]; if (image.name != picture) { image.name = picture; image.style.backgroundImage = Icon(picture); } float need = me.GoodNeed(k), have = me.Stock[k]; int meals = need > 0 ? Mathf.FloorToInt(have / need + .001f) : 0; row.EnableInClassList("met", need > 0 && meals > 1); var shop = Balance.Buildings.First(b => b.Value.Makes == k).Key;
                text.text = k == ResourceKind.Drink && !me.HasComplete(BuildingKind.Tavern) ? $"{have:0} {name}. It takes a {me.Civ.NameOf(BuildingKind.Tavern).ToLowerInvariant()} to serve it" : have < 1 && !me.HasComplete(shop) ? $"No {name}. Build a {me.Civ.NameOf(shop).ToLowerInvariant()}" : $"{Mathf.FloorToInt(have)} {name}, {(meals == 0 ? "not enough for the next meal" : meals > 30 ? "enough for a long time" : $"enough for {meals} meal{(meals == 1 ? "" : "s")}")}";
            }
            Show(moodFor, any);
        }

        /// <summary>What a workshop makes, and what it lacks.</summary>
        string ShopText(Building b)
        {
            var good = b.Info.Makes.Value; var p = b.Owner; string name = Balance.NameOf(good, p.Civ), at = $"{b.Source.Workers}/{b.Source.Slots} villagers make {name} here"; if (!p.Supplies(good)) return $"{at}, but there is not enough {(good == ResourceKind.Bread ? "food" : "water")} in store. It always leaves two meals of it";
            float need = p.GoodNeed(good); return $"{at}. {(good == ResourceKind.Drink && !p.HasComplete(BuildingKind.Tavern) ? $"It takes a {p.Civ.NameOf(BuildingKind.Tavern).ToLowerInvariant()} to serve it" : $"Every meal takes {need:0}, and {p.Stock[good]:0} are in store")}";
        }
        /// <summary>How many live close enough to a tavern.</summary>
        static string TavernText(Building b)
        {
            var p = b.Owner; string drink = Balance.NameOf(ResourceKind.Drink, p.Civ); int reached = Mathf.RoundToInt(p.Reached * 100); return p.Stock[ResourceKind.Drink] < 1 ? $"The barrels are empty. Build a {p.Civ.NameOf(BuildingKind.Brewery).ToLowerInvariant()} and make {drink}" : $"Serves {drink} to everyone who lives within {p.TavernReach:0} m. {(reached >= 100 ? "All of your people are close enough to one" : $"{reached}% of your people are close enough to one")}";
        }
    }
}
