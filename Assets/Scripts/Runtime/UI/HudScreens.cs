using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>The start menu, the pause menu and the end of a match.</summary>
    public sealed partial class Hud
    {
        VisualElement start, pauseMenu, end, civs, levels, snows, leagues, leagueBox; PeopleRow[] startPeoples; Button startSail; Label levelText, endTitle, endText, pauseTitle;
        static bool Visible(VisualElement e) => e != null && e.style.display == DisplayStyle.Flex;
        /// <summary>A screen lies over the game: no orders and no camera.</summary>
        public bool Blocking => Visible(start) || Visible(pauseMenu) || Visible(end) || Visible(settings) || Visible(saves) || Visible(friends);
        Button Press(VisualElement parent, string classes, string text, Action run) => Add(parent, classes, new Button(run) { text = text, focusable = false });

        void BuildScreens()
        {
            start = Box(root, "screen start", true); start.style.backgroundImage = Resources.Load<Texture2D>("Title"); var sheet = startSheet = Box(start, "panel sheet"); Text(sheet, "name", "Hearth and Dominion"); Text(sheet, "claim", "The old land is lost. Cross the grey sea, light your Hearth and hold it through five ages.");
            Text(sheet, "heading", "Your people"); civs = Box(sheet, "cards"); foreach (var civ in Civilization.All)
            {
                var card = Add(civs, "card", new Button(() => { MatchSetup.Next.Human = civ.Kind; ShowChoices(); }) { focusable = false }); var head = Box(card, "card-head"); var image = Picture(head, "icon-" + civ.Landmarks[^1].ToString().ToLowerInvariant()); image.AddToClassList("card-icon"); var words = Box(head, ""); Text(words, "title", civ.Name); Text(words, "status", civ.Motto); foreach (var s in civ.Strengths) Text(card, "strength", s);
                var row = Box(card, "card-row"); foreach (var k in new[] { UnitKind.Spearman, UnitKind.Archer, UnitKind.Rider, UnitKind.Champion, UnitKind.Beast, UnitKind.Warship }) Picture(row, $"icon-{civ.Prefix}{k}".ToLowerInvariant());
            }
            Text(sheet, "heading", "The others"); startPeoples = BuildPeoples(sheet, 1, (i, civ) => { MatchSetup.Next.Put(i, civ); ShowChoices(); }, (i, with) => { MatchSetup.Next.Join(i, with); ShowChoices(); }); var line = Box(sheet, "choices");
            var right = Box(line, "choice"); Text(right, "heading", "Difficulty"); levels = Box(right, "options"); foreach (Difficulty d in Enum.GetValues(typeof(Difficulty))) Press(levels, "option", d.ToString(), () => { MatchSetup.Next.Difficulty = d; ShowChoices(); });
            var third = Box(line, "choice"); Text(third, "heading", "Winters"); snows = Box(third, "options"); foreach (bool on in new[] { true, false }) Press(snows, "option", MatchSetup.Snows(on), () => { MatchSetup.Next.Winters = on; ShowChoices(); }); leagueBox = Box(line, "choice"); Text(leagueBox, "heading", "Your enemies"); leagues = Box(leagueBox, "options"); foreach (bool on in new[] { false, true }) Press(leagues, "option", MatchSetup.League(on), () => { MatchSetup.Next.Leagued = on; ShowChoices(); }); levelText = Text(sheet, "status");
            var buttons = Box(sheet, "buttons"); startSail = Press(buttons, "big", "Set sail", () => Game.Begin(MatchSetup.Next.Copy())); resume = Press(buttons, "big quiet", "Continue", Continue); Press(buttons, "big quiet", "Load game", () => ShowSaves(true)); Press(buttons, "big quiet", "Multiplayer", () => ShowFriends(true)); Press(buttons, "big quiet", "Settings", () => ShowSettings(true)); if (!Application.isEditor) Press(buttons, "big quiet", "Quit", Application.Quit);

            pauseMenu = Box(root, "screen veil", true); var p = Box(pauseMenu, "panel sheet narrow"); pauseTitle = Text(p, "name", "Pause");
            Text(p, "keys", "Move the camera: WASD, arrows or the screen edge\nTurn: Q and E    Zoom: wheel    Drag: middle button\nSelect: left click or a box    Order: right click\nDouble click: all of the same kind on screen\nCtrl+1 to 9: save a group    Alt+1 to 9: select it\nF: attack on the way    G: hold    X: stop    T: all troops\nV: show the range of every building\n1 to 0: the buttons of the panel    Tab: next page of buildings\nR: turn a building\nShift + right click: do this after the work at hand\nShift + left click while building: add it to the queue\nF5: quick save    F9: load the quick save\nF3: technical figures at the top left");
            Press(p, "big", "Back to the game", ToggleMenu); inviteButton = Press(p, "big quiet", "Invite a friend", Invite); var file = fileRow = Box(p, "pair"); Press(file, "big quiet first", "Save game", () => ShowSaves(true, true)); Press(file, "big quiet", "Load game", () => ShowSaves(true)); var more = Box(p, "pair"); Press(more, "big quiet first", "Settings", () => ShowSettings(true)); newButton = Press(more, "big quiet", "New game", NewGame); leaveButton = Press(more, "big quiet", "Leave", Session.Leave); if (!Application.isEditor) Press(p, "big quiet", "Quit", Application.Quit); pauseNote = Text(p, "save-note");

            end = Box(root, "screen veil", true); var e = Box(end, "panel sheet narrow"); endTitle = Text(e, "name"); endText = Text(e, "keys"); endNew = Press(e, "big", "New game", NewGame); endLoad = Press(e, "big quiet", "Load game", () => ShowSaves(true)); endLeave = Press(e, "big", "Leave", Session.Leave); Press(e, "big quiet", "Keep watching", () => { Show(end, false); if (!Shares) Time.timeScale = 1; });
            Show(pauseMenu, false); Show(end, false); ShowChoices(); Show(start, !Game.Running);
        }

        void ShowChoices()
        {
            var n = MatchSetup.Next; for (int i = 0; i < civs.childCount; i++) civs[i].EnableInClassList("chosen", i == (int)n.Human); RefreshPeoples(startPeoples, n, 0, i => Numbered(n, i), _ => true, true); for (int i = 0; i < levels.childCount; i++) levels[i].EnableInClassList("chosen", i == (int)n.Difficulty); for (int i = 0; i < snows.childCount; i++) snows[i].EnableInClassList("chosen", i == (n.Winters ? 0 : 1)); Show(leagueBox, n.Enemies > 1); for (int i = 0; i < leagues.childCount; i++) leagues[i].EnableInClassList("chosen", i == (n.Leagued ? 1 : 0)); startSail.SetEnabled(n.Enemies > 0);
            levelText.text = n.Enemies == 0 ? "Nobody is left to play against. Turn one of the others against you." : $"{MatchSetup.About(n.Difficulty, n.Peoples > 2)} {MatchSetup.About(n.Winters)}";
        }
        /// <summary>A match with a friend goes on while somebody reads a menu.</summary>
        static bool Shares => Session.Current && Session.Current.Shares;
        void CloseScreens() { Show(friends, false); Show(start, false); Show(pauseMenu, false); Show(end, false); }
        public void ToggleMenu() { if (Visible(saves)) { ShowSaves(false); return; } if (Visible(settings)) { ShowSettings(false); return; } if (FriendsBack()) return; if (!Game.Running || Visible(end)) return; bool on = !Visible(pauseMenu); pauseNote.text = ""; RefreshPause(); Show(pauseMenu, on); Show(paused, false); if (!Shares) Time.timeScale = on ? 0 : 1; }
        void NewGame() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

        void ShowEnd()
        {
            bool won = Game.Won; Sounds.End(won); var me = Game.Human; string by = Game.Winner.Person ?? (Game.Players.Count > 2 ? Game.Winner.Name : "the rival"); int minutes = Mathf.FloorToInt(Game.Clock / 60); endTitle.text = won ? "Victory" : "Defeat";
            endText.text = (won ? $"The fires of {Rival} are out. {(Game.Players.Exists(p => p != me && p.Allied(me)) ? "You and your allies" : "Your people")} rule the sea." : $"Your fires have gone out. The sea belongs to {by}.") + $"\n\nTime played: {minutes} minutes\nYour age: {Balance.AgeName(me.Age)}{string.Concat(Game.Players.Where(p => p != me).Select(p => $"\n{(Game.Players.Count > 2 ? p.Name : p.Person ?? "The rival")}: {Balance.AgeName(p.Age)}"))}\nEnemies defeated: {me.Defeats}\nLost: {me.Losses}\nImprovements: {me.Upgrades.Count} of {Balance.Upgrades.Count}"; RefreshPause(); Show(friends, false); Show(pauseMenu, false); Show(end, true);
        }
    }
}
