using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>Everybody who takes part: the rows in the start menu and in the lobby where they are chosen, and the short list on the left during a match of more than two peoples.</summary>
    public sealed partial class Hud
    {
        // ---------- before the match ----------
        /// <summary>One line for each people: its color, its name, who it is, and on which side it stands.</summary>
        sealed class PeopleRow { public VisualElement Box, Civs, Sides; public Label Name; }

        PeopleRow[] BuildPeoples(VisualElement parent, int first, Action<int, CivKind?> pick, Action<int, bool> join)
        {
            var rows = new PeopleRow[MatchSetup.Most]; for (int i = first; i < rows.Length; i++)
            {
                int who = i; var box = Box(parent, "row-of-people"); box.name = "people " + (i + 1); var row = rows[i] = new PeopleRow { Box = box }; Box(box, "people-color").style.backgroundColor = Bright(Game.Colors[i]); row.Name = Text(box, "people-name"); row.Civs = Box(box, "options people-civs"); foreach (var civ in Civilization.All) Press(row.Civs, "option", civ.Name, () => pick(who, civ.Kind)); if (i > 1) Press(row.Civs, "option", "Nobody", () => pick(who, null));
                row.Sides = Box(box, "options"); Press(row.Sides, "option", "Against you", () => join(who, false)); Press(row.Sides, "option", "With you", () => join(who, true));
            }
            return rows;
        }
        /// <summary>The dark colors of the war paint would hardly be seen on a dark panel.</summary>
        static Color Bright(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.HSVToRGB(h, s * .85f, Mathf.Max(v, .74f)); }

        /// <summary>A place for one more people shows up as soon as the one before it is taken. The seat is the people of the person at this screen.</summary>
        static void RefreshPeoples(PeopleRow[] rows, MatchSetup n, int seat, Func<int, string> nameOf, Func<int, bool> free, bool host)
        {
            for (int i = 0; i < rows.Length; i++) if (rows[i] is { } row)
            {
                bool taken = i < n.Peoples, person = i == 0 || i == 1 && n.Versus; Show(row.Box, taken || host && i == n.Peoples); row.Name.text = taken ? nameOf(i) : "One more people"; row.Name.EnableInClassList("open", !taken); Mark(row.Civs, taken ? (int)n.CivOf(i) : Civilization.All.Length, free(i)); Show(row.Sides, taken && i != seat && !person); if (taken && i != seat) Mark(row.Sides, n.Allied(seat, i) ? 1 : 0, host);
            }
        }
        /// <summary>How big the world is and how many islands it has. The numbers belong to the size.</summary>
        (VisualElement sizes, VisualElement isles) BuildWorld(VisualElement line, Action<Action<MatchSetup>> choose)
        {
            VisualElement Part(string heading) { var b = Box(line, "choice"); Text(b, "heading", heading); return Box(b, "options"); }
            var sizes = Part("Size of the world"); foreach (var size in Sizes) Press(sizes, "option", size.ToString(), () => choose(n => n.Size = size)); var isles = Part("Islands"); foreach (var many in Crowds) Press(isles, "option", "", () => choose(n => n.Isles = many)).name = "isles " + many; return (sizes, isles);
        }
        static readonly MapSize[] Sizes = { MapSize.Small, MapSize.Medium, MapSize.Large }; static readonly Isles[] Crowds = { Isles.Few, Isles.Some, Isles.Many };
        static void RefreshWorld((VisualElement sizes, VisualElement isles) world, MatchSetup n, bool host)
        {
            Mark(world.sizes, Array.IndexOf(Sizes, n.Size), host); Mark(world.isles, Array.IndexOf(Crowds, n.Isles), host); for (int i = 0; i < Crowds.Length; i++) ((Button)world.isles[i]).text = IslandMap.CountOf(n.Size, Crowds[i]).ToString();
        }
        /// <summary>Before the match nobody knows yet what the others are called.</summary>
        static string Numbered(MatchSetup n, int i) => n.Peoples == 2 ? "The rival" : new[] { "First", "Second", "Third", "Fourth" }[i] + " people";

        // ---------- during the match ----------
        sealed class PeopleLine { public Player Who; public VisualElement Row, Gifts; public Label Name, Age; public ResourceKind? Pointed; }
        VisualElement peopleBox; PeopleLine[] peopleLines;
        static readonly ResourceKind[] Gifts = { ResourceKind.Wood, ResourceKind.Food, ResourceKind.Stone, ResourceKind.Gold };

        PeopleLine LineOf(Player p)
        {
            var me = Game.Human; var l = new PeopleLine { Who = p, Row = Box(peopleBox, "people-line", true) }; l.Row.name = "line " + (p.Index + 1); Box(l.Row, "people-color").style.backgroundColor = Bright(p.Color); var words = Box(l.Row, "people-words"); l.Name = Text(words, "people-who"); l.Age = Text(words, "people-age"); l.Gifts = Box(l.Row, "gifts");
            if (p != me && p.Allied(me)) foreach (var k in Gifts)
            {
                var give = Add(l.Gifts, "gift", new Button(() => { if (Game.WhyNoGift(Game.Human, p, k) is { } why) Refuse(why); else { Game.Orders.Gift(p, k); Sounds.Here("trade"); } }) { focusable = false, name = $"give {k}" }); Picture(give, "icon-" + k.ToString().ToLowerInvariant());
                give.RegisterCallback<PointerEnterEvent>(_ => { l.Pointed = k; RefreshPeopleList(); }); give.RegisterCallback<PointerLeaveEvent>(_ => { l.Pointed = null; RefreshPeopleList(); });
            }
            l.Row.RegisterCallback<PointerDownEvent>(e => { if (e.target is not Button && p.Home && (p == me || p.Home.Shown)) Rig.Focus(p.Home.transform.position); }); return l;
        }
        void RefreshPeopleList()
        {
            var all = Game.Players; Show(peopleBox, all.Count > 2); if (all.Count <= 2) return; var me = Game.Human; if (peopleLines == null) { Text(peopleBox, "heading", "Peoples"); peopleLines = all.Select(LineOf).ToArray(); }
            foreach (var l in peopleLines)
            {
                var p = l.Who; bool friend = p != me && p.Allied(me); l.Name.text = p.Name; l.Row.EnableInClassList("fallen", p.Defeated); Show(l.Gifts, friend && !p.Defeated && !me.Defeated);
                l.Age.text = p.Defeated ? "The last fire is out" : friend && l.Pointed is { } k ? $"Give {Balance.GiftSize}{Balance.Unit(k)} {Balance.NameOf(k)}" : (p == me ? "" : friend ? "Ally, " : "Enemy, ") + Balance.AgeName(p.Age);
            }
        }

        /// <summary>Everyone who still has to be beaten.</summary>
        string Rival { get { var foes = Game.Players.Where(p => !p.Allied(Game.Human) && (!p.Defeated || Game.Players.Count == 2)).ToList(); return foes.Count == 1 ? foes[0].Person ?? (Game.Players.Count > 2 ? foes[0].Name : "the rival") : "your enemies"; } }
        /// <summary>What it takes to win.</summary>
        string Mission => Rival is { } r && r != "your enemies" ? $"Destroy {r}'s Hearth and all landmarks to win." : "Destroy the Hearths and all landmarks of your enemies to win.";
    }
}
