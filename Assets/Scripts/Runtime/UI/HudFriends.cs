using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>Playing with a friend: hosting, joining, the lobby, and a word about the other side during the match.</summary>
    public sealed partial class Hud
    {
        VisualElement friends, friendStart, lobby, join, inviteBox, lobbyModes, lobbyLevels, lobbySnows, lobbyLeagues, lobbyLeagueBox, peopleRow, levelBox, notice, noticeButtons, startSheet, fileRow; ScrollView nearby; TextField myName, codeField; Label lobbyTitle, codeText, codeHow, friendLine, modeText, lobbyNote, joinNote, joinHow, noticeText, friendNote;
        Button copy, sail, lobbyLoad, lobbyBack, lobbyClose, joinGo, joinBack, inviteButton, leaveButton, newButton, endNew, endLoad, endLeave; Notice shownNotice; string shownNearby, startProblem; float friendTimer; bool friendsFromPause; PeopleRow[] lobbyPeoples;
        static bool Focused(TextField t) => t != null && t.focusController?.focusedElement is VisualElement e && (e == t || t.Contains(e));

        void BuildFriends()
        {
            friends = Box(root, "screen veil", true); var sheet = Box(friends, "panel sheet saves solid");
            friendStart = Box(sheet, ""); Text(friendStart, "name", "Multiplayer"); Text(friendStart, "claim", "Play with a friend, over the internet or in the same network.");
            var nameRow = Box(friendStart, "save-row", true); Text(nameRow, "setting-name wide", "Your name"); myName = Add(nameRow, "save-name", new TextField { maxLength = 20, name = "player name" }); myName.SetValueWithoutNotify(Settings.PlayerName); myName.textEdition.placeholder = "How your friend sees you"; myName.textEdition.hidePlaceholderOnFocus = true; myName.RegisterValueChangedCallback(e => Settings.PlayerName = Shared.Plain(e.newValue, 20)); myName.RegisterCallback<FocusOutEvent>(_ => Settings.Save());
            var ways = Box(friendStart, "ways"); Way("Host a game", "You choose the match and start it. You get a code for your friend.", Host).name = "host"; Way("Join a game", "Your friend hosts. Type in their code, or pick their game from the list.", Browse).name = "join"; friendNote = Text(friendStart, "save-note"); Press(Box(friendStart, "buttons"), "big quiet", "Back", () => ShowFriends(false)).name = "friends back";
            Button Way(string title, string text, Action run) { var b = Add(ways, "way", new Button(run) { focusable = false }); Text(b, "title", title); Text(b, "status", text); return b; }

            lobby = Box(sheet, ""); lobbyTitle = Text(lobby, "name"); inviteBox = Box(lobby, "invite"); Text(inviteBox, "heading", "Code for your friend"); var codeRow = Box(inviteBox, "save-row"); codeText = Text(codeRow, "code"); copy = Press(codeRow, "option", "Copy", () => { GUIUtility.systemCopyBuffer = Session.Current.Code; copy.text = "Copied"; copy.schedule.Execute(() => copy.text = "Copy").StartingIn(2000); }); copy.name = "copy code";
            codeHow = Text(inviteBox, "status", "Send it to your friend, for example in a chat. They choose Multiplayer, then Join a game, and paste it there. In the same network your game also appears in their list."); friendLine = Text(lobby, "friend");
            var modes = Box(lobby, ""); Text(modes, "heading", "How do you want to play?"); lobbyModes = Box(modes, "options"); Press(lobbyModes, "option", "Together", () => Session.Current.Choose(versus: false)); Press(lobbyModes, "option", "Allied", () => Side(true)); Press(lobbyModes, "option", "Against each other", () => Side(false)); modeText = Text(modes, "status");
            peopleRow = Box(lobby, ""); Text(peopleRow, "heading", "Peoples"); lobbyPeoples = BuildPeoples(peopleRow, 0, (i, civ) => { var s = Session.Current; if (s.IsHost) s.Choose(more: n => n.Put(i, civ)); else s.Choose(mine: civ); }, (i, with) => Session.Current.Choose(more: n => n.Join(i, with))); var terms = Box(peopleRow, "choices"); levelBox = Box(terms, "choice"); Text(levelBox, "heading", "Difficulty"); lobbyLevels = Box(levelBox, "options"); var snowBox = Box(terms, "choice"); Text(snowBox, "heading", "Winters"); lobbySnows = Box(snowBox, "options"); foreach (bool on in new[] { true, false }) Press(lobbySnows, "option", MatchSetup.Snows(on), () => Session.Current.Choose(winters: on)); terms = Box(peopleRow, "choices"); lobbyWorld = BuildWorld(terms, pick => Session.Current.Choose(more: pick)); lobbyLeagueBox = Box(terms, "choice last"); Text(lobbyLeagueBox, "heading", "Enemies"); lobbyLeagues = Box(lobbyLeagueBox, "options"); foreach (bool on in new[] { false, true }) Press(lobbyLeagues, "option", MatchSetup.League(on), () => Session.Current.Choose(more: n => n.Leagued = on));
            foreach (Difficulty d in Enum.GetValues(typeof(Difficulty))) Press(lobbyLevels, "option", d.ToString(), () => Session.Current.Choose(level: d));
            lobbyNote = Text(lobby, "save-note"); var go = Box(lobby, "buttons"); sail = Press(go, "big", "Set sail", () => { if (Session.Current) Game.Begin(Session.Current.Setup()); }); sail.name = "lobby sail"; lobbyBack = Press(go, "big", "Back to the game", () => ShowFriends(false)); lobbyLoad = Press(go, "big quiet", "Load game", () => ShowSaves(true)); lobbyClose = Press(go, "big quiet", "", CloseLobby); lobbyClose.name = "lobby close";

            join = Box(sheet, ""); Text(join, "name", "Join a game"); Text(join, "heading", "Code from your friend"); var line = Box(join, "save-row", true); codeField = Add(line, "save-name", new TextField { maxLength = 80, name = "invite code" }); codeField.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode is KeyCode.Return or KeyCode.KeypadEnter) { e.StopPropagation(); JoinCode(); } }, TrickleDown.TrickleDown); joinGo = Press(line, "big join-go", "Join", JoinCode); joinGo.name = "join go"; joinHow = Text(join, "status", "The address of the other computer works here as well.");
            Text(join, "heading", "Games in your network"); nearby = Add(join, "save-list nearby", new ScrollView(ScrollViewMode.Vertical) { focusable = false, horizontalScrollerVisibility = ScrollerVisibility.Hidden }); joinNote = Text(join, "save-note"); joinBack = Press(Box(join, "buttons"), "big quiet", "Back", LeaveJoin); joinBack.name = "join back"; Show(friends, false);

            notice = Box(root, "panel notice", true); noticeText = Text(notice, "notice-text"); noticeButtons = Box(notice, "options"); Show(notice, false); if (Session.Current) ShowFriends(true);
        }

        /// <summary>The friend leads a people of their own. As allies the two need somebody to fight, so a third people joins if there is none yet.</summary>
        static void Side(bool allied) => Session.Current.Choose(versus: true, more: n => { if (Session.Current.Running) return; n.Join(1, allied); if (n.Enemies == 0) n.Put(n.Peoples, n.Human == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); });

        // ---------- going from page to page ----------
        /// <summary>Opens the page that fits: the lobby, the list of games, or the choice between both.</summary>
        public void ShowFriends(bool on)
        {
            if (on) { friendsFromPause = Visible(pauseMenu); startProblem = null; } if (friendsFromPause) Show(pauseMenu, !on); Show(startSheet, !on); Show(friends, on); Settings.Save(); if (on) RefreshFriends(); else RefreshMenus();
        }
        void Host()
        {
            Settings.Save(); var s = Session.Host(out var problem); startProblem = problem; if (s) s.Choose(mine: MatchSetup.Next.Human, theirs: MatchSetup.Next.Rival); RefreshFriends();
        }
        void Browse() { Settings.Save(); Session.Browse(out startProblem); shownNearby = null; codeField.SetValueWithoutNotify(""); RefreshFriends(); if (Session.Current) codeField.schedule.Execute(() => codeField.Focus()); }
        void JoinCode() { if (Session.Current && joinGo.enabledSelf) { Session.Current.Join(codeField.value); RefreshFriends(); } }
        void LeaveJoin() { if (!Session.Current) return; if (Session.Current.Stage is Stage.Calling or Stage.Asking) Session.Current.Cancel(); else Session.End(); RefreshFriends(); }
        void CloseLobby() { if (Session.Current && !Session.Current.IsHost && !Game.IsReplica) { Session.Current.Cancel(); RefreshFriends(); return; } Session.End(); if (Game.Running) ShowFriends(false); else RefreshFriends(); }
        /// <summary>From the pause menu: a running match can be opened for a friend at any time.</summary>
        void Invite() { if (!Session.Current) { Host(); if (startProblem != null) { pauseNote.text = startProblem; return; } } ShowFriends(true); }
        bool FriendsBack() { if (!Visible(friends)) return false; if (Game.Running) ShowFriends(false); else if (!Session.Current) ShowFriends(false); else if (Visible(join)) LeaveJoin(); return true; }

        // ---------- what the pages say ----------
        void TickFriends() { if ((friendTimer -= Time.unscaledDeltaTime) < 0) { friendTimer = .2f; if (Visible(friends)) RefreshFriends(); } RefreshNotice(); if (Session.Current && Session.Current.Shares) Show(paused, false); }

        void RefreshFriends()
        {
            var s = Session.Current; bool inLobby = s && (s.IsHost || s.Stage is Stage.Lobby or Stage.Loading or Stage.Playing or Stage.Broken); Show(friendStart, !s); Show(lobby, inLobby); Show(join, s && !inLobby); friendNote.text = startProblem ?? ""; if (!s) return; if (inLobby) RefreshLobby(s); else RefreshJoin(s);
        }

        void RefreshLobby(Session s)
        {
            bool host = s.IsHost, here = s.FriendHere, running = Game.Running, versus = s.Versus; lobbyTitle.text = host ? "Your game" : $"The game of {s.FriendName}"; Show(inviteBox, host && !here); codeText.text = s.Code ?? ""; string line = Network(s);
            friendLine.text = !host ? $"You are connected. {line}" : here ? $"{s.FriendName} is here. {line}" : s.Advice is { } tip ? $"Waiting for your friend... {tip}" : "Waiting for your friend..."; friendLine.EnableInClassList("here", here); string them = here ? s.FriendName : "Your friend";
            var n = s.Plan; bool allied = n.Allied(0, 1); string friend = here ? s.FriendName : "your friend"; Mark(lobbyModes, !versus ? 0 : allied ? 1 : 2, host && !(running && here)); for (int i = 1; i < 3; i++) Show(lobbyModes[i], !running || allied == (i == 1)); modeText.text = !versus ? $"You lead one people side by side. Both of you can give orders to everybody. The {(n.Peoples > 2 ? "others are" : "rival is")} played by the computer." : allied ? $"You and {friend} each have a town of your own, and fight side by side. You see what the other one sees, and win together." : $"You and {friend} each lead a people of your own. The last fire that burns wins.";
            int seat = !host && versus ? 1 : 0; Show(peopleRow, !running); RefreshPeoples(lobbyPeoples, n, seat, i => i == seat ? versus ? "You" : host ? $"You and {friend}" : $"You and {s.FriendName}" : i < 2 && versus ? host ? here ? s.FriendName : "Your friend" : s.FriendName : Numbered(n, i), i => host || i == seat && versus, host); RefreshWorld(lobbyWorld, n, host); Show(levelBox, n.Peoples > (versus ? 2 : 1)); Show(lobbyLeagueBox, n.Enemies > 1); Mark(lobbyLeagues, n.Leagued ? 1 : 0, host); Mark(lobbyLevels, (int)s.Difficulty, host); Mark(lobbySnows, s.Winters ? 0 : 1, host);
            Show(sail, host && !running); sail.SetEnabled((here || !versus) && n.Enemies > 0); Show(lobbyBack, running); Show(lobbyLoad, host && !running); lobbyClose.text = host ? running ? here ? "Stop playing together" : "Take the invitation back" : "Close" : "Leave";
            lobbyNote.text = !host ? s.Stage == Stage.Loading ? "Loading the match..." : s.Running ? "The match is on its way to you..." : $"{s.FriendName} starts the match." : running ? here ? "" : "Your friend can come in at any time while you play." : n.Enemies == 0 ? "Nobody is left to play against. Turn one of the others against you." : versus && !here ? "The match can start as soon as your friend is here." : here ? "" : "You can already set sail. Your friend can also come in later.";
        }
        static string Network(Session s) => s.Link is { State: LinkState.Open } l ? $"{(l.IsLocal ? "Same network" : "Internet")}, {l.Ping} ms" : "";
        static void Mark(VisualElement row, int chosen, bool free) { for (int i = 0; i < row.childCount; i++) { row[i].EnableInClassList("chosen", i == chosen); row[i].SetEnabled(free || i == chosen); row[i].pickingMode = free ? PickingMode.Position : PickingMode.Ignore; } }

        void RefreshJoin(Session s)
        {
            bool busy = s.Stage is Stage.Calling or Stage.Asking; codeField.SetEnabled(!busy); joinGo.SetEnabled(!busy); nearby.SetEnabled(!busy); joinBack.text = busy ? "Cancel" : "Back"; joinNote.text = busy ? s.Hint : s.Stage == Stage.Failed ? s.Problem : ""; joinNote.EnableInClassList("bad", s.Stage == Stage.Failed);
            var games = s.Nearby.OrderBy(g => g.Name).ToList(); string now = string.Join("\n", games.Select(g => $"{g.Id} {g.Name} {g.Note} {g.Fits} {g.At}")); if (now == shownNearby) return; shownNearby = now; nearby.Clear(); if (games.Count == 0) { Text(nearby.contentContainer, "status", "None yet. A game appears here by itself as soon as somebody in your network hosts one."); return; }
            foreach (var g in games) { var row = new Button(() => { s.Join(g); RefreshFriends(); }) { focusable = false, name = "game " + g.Name }; row.AddToClassList("save"); var words = Box(row, "save-words"); Text(words, "title", $"The game of {Shared.Plain(g.Name, 40)}"); Text(words, g.Fits ? "status" : "why", g.Fits ? Shared.Plain(g.Note, 80) : "Another version of the game. You both need the same one."); nearby.Add(row); }
        }

        void RefreshNotice()
        {
            var n = Session.Current ? Session.Current.Notice : null; if (n == shownNotice) return; shownNotice = n; Show(notice, n != null); if (n == null) return; Sounds.Here("notice"); noticeText.text = n.Text; noticeButtons.Clear(); foreach (var (label, run) in n.Answers) Press(noticeButtons, "option", label, run); notice.BringToFront();
        }

        /// <summary>Only the host can save, load and start matches.</summary>
        void RefreshPause()
        {
            var s = Session.Current; bool guest = Game.IsReplica; pauseTitle.text = Shares ? "Menu" : "Pause"; Show(fileRow, !guest); Show(newButton, !guest); Show(inviteButton, !guest); Show(leaveButton, guest); inviteButton.text = !s ? "Invite a friend" : s.FriendHere ? $"Playing with {s.FriendName}" : "Your friend's code"; Show(endNew, !guest); Show(endLoad, !guest); Show(endLeave, guest);
        }
    }
}
