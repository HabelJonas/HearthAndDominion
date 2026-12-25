using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The end of a match: who won, what became of everybody, and how people, stores and troops developed on all sides.</summary>
    public sealed partial class Hud
    {
        Label endTitle, endText, endNote; VisualElement endTable, endCharts; readonly Chart[] charts = new Chart[3];
        static readonly string[] Columns = { "Age", "Most people", "Most troops", "Defeated", "Lost", "Improvements" };

        void BuildEnd()
        {
            end = Box(root, "screen veil", true); var e = Box(end, "panel sheet ending"); endTitle = Text(e, "name"); endText = Text(e, "claim"); endTable = Box(e, "end-table"); endCharts = Box(e, "end-charts"); string[] names = { "People", "Stores: wood, food, stone and gold", "Troops" };
            for (int i = 0; i < charts.Length; i++) { var part = Box(endCharts, "end-chart"); Text(part, "heading", names[i]); charts[i] = Add(part, "", new Chart()); charts[i].Pointed += PointEnd; } endNote = Text(e, "status end-note");
            var buttons = Box(e, "buttons"); endNew = Press(buttons, "big", "New game", NewGame); endLoad = Press(buttons, "big quiet", "Load game", () => ShowSaves(true)); endLeave = Press(buttons, "big", "Leave", Session.Leave); Press(buttons, "big quiet", "Keep watching", () => { Show(end, false); if (!Shares) Time.timeScale = 1; });
        }

        void ShowEnd()
        {
            bool won = Game.Won; Sounds.End(won); var me = Game.Human; string by = Game.Winner.Person ?? (Game.Players.Count > 2 ? Game.Winner.Name : "the rival"); endTitle.text = won ? "Victory" : "Defeat";
            endText.text = (won ? $"The fires of {Rival} are out. {(Game.Players.Exists(p => p != me && p.Allied(me)) ? "You and your allies" : "Your people")} rule the sea" : $"Your fires have gone out. The sea belongs to {by}") + $", after {Mathf.FloorToInt(Game.Clock / 60)} minutes.";
            var all = Game.Players.OrderBy(p => p == me ? 0 : p.Allied(me) ? 1 : 2).ToList(); foreach (var p in all) p.Past.Note(p, Game.Clock);
            endTable.Clear(); void Row(string classes, Color? color, string name, string[] cells) { var row = Box(endTable, "end-row " + classes); var square = Box(row, "people-color"); if (color is { } c) square.style.backgroundColor = c; else square.style.visibility = Visibility.Hidden; Text(row, "end-name", name); foreach (var cell in cells) Text(row, "end-cell", cell); }
            Row("end-head", null, "", Columns); foreach (var p in all) Row(p == me ? "end-me" : "", Bright(p.Color), (p == me ? "You" : p.Person ?? (all.Count > 2 ? p.Name : "The rival")) + (p != me && p.Allied(me) ? ", your ally" : ""), new[] { Balance.AgeName(p.Age), $"{p.Past.Most(p.Past.Folk)}", $"{p.Past.Most(p.Past.Troops)}", $"{p.Defeats}", $"{p.Losses}", $"{p.Upgrades.Count} of {Balance.Upgrades.Count}" });
            for (int i = 0; i < charts.Length; i++) { int k = i; charts[i].Set(all.Select(p => new Chart.Line(Bright(p.Color), p.Past, k == 0 ? p.Past.Folk : k == 1 ? p.Past.Stores : p.Past.Troops)), Game.Clock, Game.Setup.Winters, k == 0); }
            PointEnd(null); RefreshPause(); Show(friends, false); Show(pauseMenu, false); Show(end, true);
        }

        /// <summary>All three pictures show the same moment.</summary>
        void PointEnd(float? clock)
        {
            foreach (var c in charts) c.Read(clock); endNote.text = clock is { } t ? $"{Mathf.FloorToInt(t / 60)}:{Mathf.FloorToInt(t % 60):00} minutes, {(Game.Setup.Winters ? Year.At(t) is { IsWinter: true } y ? y.Great ? "in the great winter" : $"in the {(y.Winter == 1 ? "first" : "second")} winter" : $"in {Year.At(t).Season.ToString().ToLowerInvariant()}" : "")}".TrimEnd(' ', ',') : $"Point at a chart to read the figures of a moment. A dot: a new age begins.{(Game.Players.Exists(p => p.Past.Fell >= 0) ? " A cross: the last fire of a people goes out." : "")}{(Game.Setup.Winters && Game.Clock > Year.Begins(1) ? " The pale stretches are the winters." : "")}";
        }
    }
}
