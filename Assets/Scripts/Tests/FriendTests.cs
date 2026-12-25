using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace HearthAndDominion.Tests
{
    /// <summary>Hosting and joining through the real menus and a real connection. The other side is a small actor that knows its lines.</summary>
    public sealed class FriendTests : InputBase
    {
        protected override bool StartsAtOnce => false;

        /// <summary>The computer of the friend.</summary>
        sealed class Actor : IDisposable
        {
            public NetPort Port; public NetLink Link; public readonly List<(char what, byte[] all)> Heard = new(); public byte[] Token = Array.Empty<byte>();
            public static Actor Guest(Session host, bool code, string name, int? build = null, byte[] token = null, NetPort port = null)
            {
                Invite.TryRead(host.Code, out var invite); var a = new Actor { Port = port ?? NetPort.Guest() }; a.Link = a.Port.Ring(new[] { new IPEndPoint(IPAddress.Loopback, host.Port.Port) }, code ? invite : null, 10); a.greeting = Line('H', w => { w.Int(build ?? Session.Build); w.Text(name); w.Bytes(token ?? Array.Empty<byte>()); }); return a;
            }
            Wire greeting;
            public static Wire Line(char what, Action<Wire> rest = null) { var w = new Wire(); w.Byte(what); rest?.Invoke(w); return w; }
            public void Say(char what, Action<Wire> rest = null) => Link.Send(Line(what, rest));
            public void Listen()
            {
                if (Port.IsHost && Port.Joined.TryDequeue(out var l)) { Link = l; l.MaxMessage = 1 << 14; } if (Link == null) return; if (greeting != null && Link.State == LinkState.Open) { Link.Send(greeting); greeting = null; } while (Link.Inbox.TryDequeue(out var m)) { char what = (char)m[0]; if (what == 'Y') Token = m.Skip(1).Take(16).ToArray(); Heard.Add((what, m)); }
            }
            public int Count(char what) { Listen(); return Heard.Count(h => h.what == what); }
            public Wire Last(char what) { var r = new Wire(Heard.Last(h => h.what == what).all); r.Byte(); return r; }
            public void Dispose() => Port?.Dispose();
        }
        readonly List<Actor> actors = new(); Actor New(Actor a) { actors.Add(a); return a; }
        [SetUp] public void Name() => Settings.PlayerName = "Anna";
        [TearDown] public void Close() { foreach (var a in actors) a.Dispose(); actors.Clear(); Session.End(); Time.timeScale = 1; MatchSetup.Next = new MatchSetup(); Game.Pending = null; }

        IEnumerator Wait(int pictures = 6) { for (int i = 0; i < pictures; i++) yield return null; }
        IEnumerator Push(string text) { yield return Wait(3); var b = Find(text); Assert.IsNotNull(b, $"the button {text}, but there are: " + string.Join(", ", Root.Query<Button>().ToList().Where(x => x.worldBound.width > 0).Select(x => x.text))); yield return Click(Middle(b)); yield return Wait(3); }
        IEnumerator PushNamed(string name) { yield return Wait(3); var b = Root.Q(name); Assert.IsTrue(b != null && b.worldBound.width > 0, name); yield return Click(Middle(b)); yield return Wait(3); }
        bool Shown(string part) => Root.Query<Label>().ToList().Any(l => l.worldBound.width > 0 && l.resolvedStyle.display == DisplayStyle.Flex && l.text.Contains(part));
        IEnumerator Says(string part) => Until(() => { foreach (var a in actors) a.Listen(); return Shown(part); }, $"\"{part}\" on the screen, only " + string.Join(" | ", Root.Query<Label>().ToList().Where(l => l.worldBound.width > 0).Select(l => l.text)));
        static int MatchNumber(Actor a) => a.Last('M').Int();

        /// <summary>Two games on one computer, or one that has not quite closed yet: each needs a port of its own, or one of them hears nothing.</summary>
        [Test]
        public void TwoHostsOnOneComputerDoNotShareAPort() { using var a = NetPort.Host(Invite.New(), 27470); using var b = NetPort.Host(Invite.New(), 27470); Assert.AreNotEqual(a.Port, b.Port); }

        /// <summary>Each with a town of their own, side by side against computers.</summary>
        [UnityTest]
        public IEnumerator HostsAnAlliedMatch()
        {
            yield return Wait(); yield return Push("Multiplayer"); yield return PushNamed("host"); var s = Session.Current; var ben = New(Actor.Guest(s, true, "Ben")); yield return Says("Ben is here"); yield return Push("Allied"); Assert.IsTrue(s.Versus && s.Plan.Allied(0, 1)); Assert.AreEqual(3, s.Plan.Peoples, "somebody has to be there to fight"); Assert.AreEqual(1, s.Plan.Enemies); s.Choose(more: n => { n.Put(3, CivKind.Germans); n.Leagued = true; n.Size = MapSize.Large; n.Isles = Isles.Few; }); yield return Wait();
            yield return Until(() => { ben.Listen(); var l = ben.Last('L'); l.Text(60); var p = MatchSetup.Read(l); return p.Versus && p.Allied(0, 1) && p.Peoples == 4 && p.Allied(2, 3) && !p.Allied(1, 2) && p.Size == MapSize.Large && p.Isles == Isles.Few; }, "the friend hears about it"); yield return Shot("mp-lobby-allied"); yield return PushNamed("lobby sail"); Assert.IsTrue(game.Running); Assert.AreEqual(IslandMap.CountOf(MapSize.Large, Isles.Few), game.Map.Islands.Count); Assert.AreEqual(4, game.Players.Count); Assert.AreEqual(2, game.Computers.Count); Assert.AreEqual("Ben", game.Players[1].Name); Assert.IsTrue(game.Human.Allied(game.Players[1])); CollectionAssert.Contains(game.Players[2].Civ.Leaders, game.Players[2].Name); Assert.AreNotEqual(game.Players[2].Name, game.Players[3].Name);
            yield return Until(() => ben.Count('M') > 0, "the match is sent"); ben.Say('R', w => w.Int(MatchNumber(ben))); yield return Until(() => Time.timeScale == 1, "both start together"); yield return Until(() => ben.Count('F') > 8, "reports arrive"); ben.Link.Close(); yield return Says("Waiting for Ben"); yield return Push("Let the computer play"); Assert.AreEqual(3, game.Computers.Count); Assert.IsTrue(game.Human.Allied(game.Players[1]), "the computer keeps the promise");
        }

        [UnityTest]
        public IEnumerator HostsAMatch()
        {
            yield return Wait(); yield return Shot("mp-start"); yield return Push("Multiplayer"); yield return Shot("mp-choice"); yield return PushNamed("host"); var s = Session.Current; Assert.IsTrue(s && s.IsHost); Assert.IsTrue(Shown(s.Code), "the code is on the screen"); Assert.IsTrue(Shown("Waiting for your friend")); yield return Shot("mp-lobby-empty");
            // the wrong version, then the right one
            var old = New(Actor.Guest(s, true, "Ben", 12345)); yield return Until(() => old.Count('N') > 0, "the wrong version is refused"); Assert.IsFalse(s.FriendHere); old.Dispose();
            var ben = New(Actor.Guest(s, true, "Ben")); yield return Until(() => ben.Count('Y') > 0, "is let in"); yield return Says("Ben is here"); yield return Push("Against each other"); yield return Until(() => { ben.Listen(); var l = ben.Last('L'); l.Text(60); return l.Bool(); }, "the friend hears about it"); ben.Say('C', w => w.Byte((int)CivKind.Germans)); yield return Until(() => s.FriendCiv == CivKind.Germans, "the friend chooses their people"); yield return Shot("mp-lobby-host");
            yield return PushNamed("lobby sail"); Assert.IsTrue(game.Running && game.Setup.Versus); Assert.AreEqual(0, game.Computers.Count, "nobody plays by itself"); Assert.AreEqual(CivKind.Germans, game.Players[1].Civ.Kind); yield return Until(() => ben.Count('M') > 0, "the match is sent"); Assert.AreEqual(0, Time.timeScale, "waits for the friend"); Assert.IsTrue(Shown("Ben is loading"));
            { var m = ben.Last('M'); int number = m.Int(); Assert.AreEqual(1, m.Byte(), "leads the second people"); m.Text(60); int size = m.Int(); m.Byte(); Assert.IsTrue(m.Bool(), "a fresh match"); var match = Session.Unpack(m.Data, m.At, size); Assert.AreEqual(size, match.Length); ben.Say('R', w => w.Int(number)); }
            yield return Until(() => Time.timeScale == 1, "both start together"); yield return Until(() => ben.Count('F') > 8, "reports arrive");

            // orders of the friend, for their own ship and for a foreign one
            var hers = game.Players[1].Ship; var mine = game.Human.Ship; void Sail(Ship ship) => ben.Say('O', w => { w.Byte(MatchNumber(ben) & 255); w.Byte(0); w.Who(ship); new Errand { Deed = Deed.Walk, At = ship.transform.position + ship.transform.forward * 60, Text = "sail" }.Write(w); w.Bool(false); }); Sail(mine); Sail(hers); yield return Until(() => hers.IsMoving, "the ship of the friend obeys"); Assert.IsFalse(mine.IsMoving, "the other one does not");
            // the menu does not stop a shared match, a pause does
            yield return Press(Key.Escape); if (!Object.FindAnyObjectByType<Hud>().Blocking) yield return Press(Key.Escape); yield return Wait(); Assert.AreEqual(1, Time.timeScale, "the match goes on behind the menu"); yield return Shot("mp-pause-host"); yield return Push("Playing with Ben"); Assert.IsTrue(Shown("Ben is here")); yield return Push("Back to the game"); yield return Push("Back to the game"); ben.Say('P', w => w.Bool(true)); yield return Says("Ben has paused the game"); Assert.AreEqual(0, Time.timeScale); yield return Shot("mp-paused"); yield return Push("Go on"); yield return Until(() => Time.timeScale == 1, "goes on");

            // the line breaks, and the friend finds the way back
            ben.Port.Weather = (_, _, _) => false; yield return Says("Waiting for Ben"); Assert.AreEqual(0, Time.timeScale); yield return Shot("mp-lost-host"); var token = ben.Token; ben.Dispose(); var again = New(Actor.Guest(s, false, "Ben", token: token)); yield return Until(() => again.Count('M') > 0, "gets the match again, without being asked for the code"); again.Say('R', w => w.Int(MatchNumber(again))); yield return Until(() => Time.timeScale == 1, "goes on together");
            // the friend leaves, the computer takes over, and a stranger asks to come in
            again.Link.Close(); yield return Says("Waiting for Ben"); yield return Push("Let the computer play"); Assert.AreEqual(1, Time.timeScale); Assert.AreEqual(1, game.Computers.Count); Assert.IsFalse(Shown("Waiting for Ben")); var cleo = New(Actor.Guest(s, false, "Cleo <b>")); yield return Says("Cleo b wants to join"); Assert.AreEqual(0, cleo.Count('Y')); yield return Shot("mp-stranger"); yield return Push("Let them in"); yield return Until(() => cleo.Count('M') > 0, "is let in"); Assert.AreEqual(0, game.Computers.Count, "leads the people of the computer now"); cleo.Say('R', w => w.Int(MatchNumber(cleo))); yield return Until(() => cleo.Count('F') > 5, "reports");

            // back to the lobby, and the end
            yield return Press(Key.Escape); yield return Wait(); yield return Push("New game"); yield return Until(() => cleo.Count('X') > 0, "the friend goes back as well"); Find(); yield return Says("Cleo b is here"); Assert.IsFalse(game.Running); yield return PushNamed("lobby close"); Assert.IsFalse(Session.Current); yield return Until(() => { cleo.Listen(); return cleo.Link.State == LinkState.Closed; }, "says goodbye"); yield return Push("Back"); Assert.IsNotNull(Find("Set sail"), "the start menu"); LogAssert.NoUnexpectedReceived();
        }

        /// <summary>The host loads a saved game, from the lobby and in the middle of a match. The friend comes along, and each leads the right people.</summary>
        [UnityTest]
        public IEnumerator TheFriendComesAlongWhenLoading()
        {
            foreach (var x in Saves.All()) Saves.Delete(x); yield return Wait(); game.Begin(new MatchSetup { Seed = 5, Human = CivKind.Greeks, Rival = CivKind.Germans }); yield return Wait(); Run(30); yield return Press(Key.F5); yield return Written(Saves.QuickName);
            game.Occupy(1, true); game.Players[1].Stock.Add(ResourceKind.Gold, 777); Saves.Write(new SavedGame { Name = "Duel", Clock = game.Clock, Human = CivKind.Greeks, Rival = CivKind.Germans }, game.Save()); yield return Written("Duel"); float duel = game.Clock, gold = game.Players[1].Stock[ResourceKind.Gold]; yield return SceneManager.LoadSceneAsync("Game"); Find();

            // what the friend gets has to be the match that now stands still here
            (int number, int seat, byte[] match) Sent(Actor a) { var m = a.Last('M'); int number = m.Int(), seat = m.Byte(); m.Text(60); int size = m.Int(); m.Byte(); Assert.IsTrue(m.Bool(), "a fresh match"); return (number, seat, Session.Unpack(m.Data, m.At, size)); }
            IEnumerator Choose(string name) { yield return Wait(); yield return PushNamed("saved " + name); yield return PushNamed("save go"); }
            IEnumerator Comes(Actor a, int matches, int seat, bool versus)
            {
                var old = game; yield return Until(() => !old && Object.FindAnyObjectByType<Game>() is { Running: true }, "loading"); Find(); yield return Until(() => a.Count('M') > matches, "the friend gets the saved match"); Assert.AreEqual(0, Time.timeScale, "waits for the friend"); var got = Sent(a); Assert.AreEqual(seat, got.seat, "leads the right people"); Assert.AreEqual(versus, game.Setup.Versus); Assert.AreEqual(versus ? 0 : 1, game.Computers.Count, "computers"); Assert.AreEqual(versus ? "Ben" : "Rival", game.Players[1].Name);
                Assert.AreEqual(game.Save().Length, got.match.Length, 200, "the same match"); int reports = a.Count('F'); a.Say('R', w => w.Int(got.number)); yield return Until(() => Time.timeScale == 1, "goes on together"); yield return Until(() => a.Count('F') > reports + 5, "reports arrive"); Assert.IsFalse(Object.FindAnyObjectByType<Hud>().Blocking); Assert.IsNull(Session.Current.Notice?.Text);
            }

            // from the lobby, side by side
            yield return Push("Multiplayer"); yield return PushNamed("host"); var s = Session.Current; var ben = New(Actor.Guest(s, true, "Ben")); yield return Says("Ben is here"); yield return Push("Load game"); yield return Shot("mp-load"); yield return Choose(Saves.QuickName); yield return Comes(ben, 0, 0, false); Assert.IsFalse(s.Versus);
            // in the middle of the match, with the quick key
            Run(20); float later = game.Clock; yield return Press(Key.F9); yield return Comes(ben, 1, 0, false); Assert.Less(game.Clock, later - 10);
            // a match against each other, from the menu of the running one: the friend gets their own people back
            yield return Press(Key.Escape); if (!Object.FindAnyObjectByType<Hud>().Blocking) yield return Press(Key.Escape); yield return Push("Load game"); yield return Choose("Duel"); yield return Comes(ben, 2, 1, true); Assert.IsTrue(s.Versus); Assert.AreEqual(duel, game.Clock, 5); Assert.AreEqual(gold, game.Players[1].Stock[ResourceKind.Gold], 5);
            // against each other, with a match that was once played alone: the friend takes the place of the computer
            yield return Press(Key.Escape); if (!Object.FindAnyObjectByType<Hud>().Blocking) yield return Press(Key.Escape); yield return Push("New game"); Find(); yield return Says("Ben is here"); yield return Push("Against each other"); yield return Push("Load game"); yield return Choose(Saves.QuickName); yield return Comes(ben, 3, 1, true);
            // without the friend the match waits for them, and alone the computer plays
            ben.Link.Close(); yield return Says("Waiting for Ben"); yield return Press(Key.F9); { var old = game; yield return Until(() => !old && Object.FindAnyObjectByType<Game>() is { Running: true }, "loading"); Find(); } yield return Says("Waiting for Ben"); Assert.AreEqual(0, Time.timeScale, "the loaded match waits"); var back = New(Actor.Guest(s, true, "Ben")); yield return Until(() => back.Count('M') > 0, "gets the match after coming back"); Assert.AreEqual(0, game.Computers.Count, "the computer makes room"); Assert.IsTrue(game.Players[1].IsHuman && game.Setup.Versus); Session.End(); Time.timeScale = 1; Game.Pending = Read("Duel"); yield return SceneManager.LoadSceneAsync("Game"); yield return Wait(); Find(); Assert.IsTrue(game.Running); Assert.IsFalse(game.Setup.Versus); Assert.AreEqual(1, game.Computers.Count, "without a friend the computer plays"); Assert.AreEqual(1, Time.timeScale);
            foreach (var x in Saves.All()) Saves.Delete(x); LogAssert.NoUnexpectedReceived(); byte[] Read(string name) { Assert.IsTrue(Saves.Read(Saves.All().Single(x => x.Name == name), out var data, out _)); return data; }
        }

        [UnityTest]
        public IEnumerator JoinsAMatch()
        {
            // a match of the host, with half a minute of reports
            game.Begin(new MatchSetup { Seed = 5, Versus = true, Human = CivKind.Greeks, Rival = CivKind.Germans }); Run(20); var match = game.Save(); var reports = new List<byte[]>(); game.Echo = new MatchEcho(game, 1, w => reports.Add(w.ToArray())); foreach (var p in game.Players) p.Ship.SailTo(p.Ship.transform.position + p.Ship.transform.forward * 80); for (int i = 0; i < 300; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } float clock = game.Clock; var goal = game.Players[1].Ship.transform.position; yield return SceneManager.LoadSceneAsync("Game"); Find(); yield return Wait();
            var invite = Invite.New(); var dora = New(new Actor { Port = NetPort.Host(invite, 27460) }); dora.Port.Announce("Dora", "in the lobby", Session.Build); void Lobby(bool running) => dora.Say('L', w => { w.Text("Dora"); new MatchSetup { Versus = true, Human = CivKind.Greeks, Rival = CivKind.Germans, Winters = true }.Write(w); w.Bool(running); }); void Send(int number, bool fresh = false) { var w = Actor.Line('M', x => { x.Int(number); x.Byte(1); x.Text("Dora"); x.Int(match.Length); x.Byte(0); x.Bool(fresh); }); var all = Session.Pack(w.ToArray(), match); dora.Link.Send(all, all.Length); dora.Say('Z', x => { x.Byte(0); x.Bool(false); }); }

            yield return Push("Multiplayer"); yield return PushNamed("join"); var s = Session.Current; Assert.IsTrue(s && !s.IsHost); yield return Until(() => Root.Q("game Dora") != null, "the game of a neighbour is in the list"); yield return Shot("mp-join");
            // a code with a mistake, then the right one, and out again
            var field = Root.Q<TextField>("invite code"); field.value = "ABCDE-ABCDE-ABCDE-ABCDE"; yield return PushNamed("join go"); Assert.IsTrue(Shown("mistake in this code")); yield return Shot("mp-join-wrong"); field.value = invite.Code.ToLowerInvariant(); yield return PushNamed("join go"); yield return Until(() => dora.Count('H') > 0, "knocks with the code"); Assert.IsTrue(dora.Link.Invited); dora.Link.Close(); yield return Says("closed the game");
            yield return PushNamed("game Dora"); yield return Until(() => dora.Count('H') > 1, "knocks without a code"); Assert.IsFalse(dora.Link.Invited); { var h = dora.Last('H'); Assert.AreEqual(Session.Build, h.Int()); Assert.AreEqual("Anna", h.Text(60)); } dora.Say('W'); yield return Says("Waiting until Dora lets you in"); yield return Shot("mp-asking"); dora.Say('Y', w => { w.Raw(new byte[16] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 }); w.Text("Anna"); }); Lobby(false); yield return Says("Dora starts the match"); Assert.IsTrue(Shown("The game of Dora")); yield return Shot("mp-lobby-guest");
            Assert.IsFalse(Root.Q("lobby sail").worldBound.width > 0, "only the host starts"); int before = dora.Count('C'); yield return Push("Greeks"); yield return Until(() => dora.Count('C') > before, "tells the host which people");

            Send(1); yield return Until(() => dora.Count('R') > 0, "has loaded the match"); Find(); Assert.IsTrue(game.Running && game.IsReplica); Assert.AreEqual(1, game.Human.Index); Assert.AreEqual("Dora", game.Players[0].Name); Assert.IsFalse(Object.FindAnyObjectByType<Hud>().Blocking); Assert.AreSame(game.Human.Ship, controls.Selection.Single()); int told = 0; float began = Time.unscaledTime, first = game.Clock;
            IEnumerator Play(float seconds) { for (float t = Time.unscaledTime; Time.unscaledTime - t < seconds;) { while (told < reports.Count && told * .1f < Time.unscaledTime - began) dora.Link.Send(reports[told], reports[told++].Length); dora.Listen(); yield return null; } }
            yield return Play(5); Assert.Greater(game.Clock, first + 3); Assert.Less(game.Replica.Late, .6f); Assert.Greater(game.Human.Ship.Status.Length, 0); yield return Shot("mp-guest");
            // orders and pausing go to the host
            rig.Focus(game.Human.Ship.transform.position, true); yield return Play(.3f); int orders = dora.Count('O'); var water = game.Human.Ship.transform.position + game.Human.Ship.transform.right * 20; controls.Select(game.Human.Ship); controls.Command(null, null, water); yield return Until(() => dora.Count('O') > orders, "the order is sent"); yield return Press(Key.P); yield return Until(() => dora.Count('P') > 0, "asks for a pause"); dora.Say('Z', w => { w.Byte(2); w.Bool(false); }); yield return Says("Paused"); Assert.AreEqual(0, Time.timeScale); dora.Say('Z', w => { w.Byte(0); w.Bool(false); }); yield return Until(() => Time.timeScale == 1, "goes on");
            yield return Press(Key.Escape); if (!Object.FindAnyObjectByType<Hud>().Blocking) yield return Press(Key.Escape); yield return Wait(); Assert.IsNotNull(Find("Leave")); Assert.IsNull(Find("Save game")); Assert.IsNull(Find("New game")); Assert.AreEqual(1, Time.timeScale); yield return Shot("mp-pause-guest"); yield return Press(Key.Escape);

            // a broken line: comes back by itself, and looks at the same place as before
            dora.Port.Weather = (_, _, _) => false; yield return Says("is lost. Trying to get back"); yield return Shot("mp-lost-guest"); var pivot = rig.Pivot; dora.Port.Weather = null; int greeted = dora.Count('H'); yield return Until(() => dora.Count('H') > greeted, "knocks again"); { var h = dora.Last('H'); h.Int(); h.Text(60); Assert.AreEqual(5, h.Bytes(16)[4], "shows the pass"); } dora.Say('Y', w => { w.Raw(new byte[16]); w.Text("Anna"); }); Lobby(true); int ready = dora.Count('R'); Send(2); yield return Until(() => dora.Count('R') > ready, "has the match again"); Find(); yield return Wait(); Assert.Less(Game.Flat(pivot, rig.Pivot), 3); Assert.IsFalse(Shown("Trying to get back"));
            foreach (var r in reports) dora.Link.Send(r, r.Length); yield return Until(() => { dora.Listen(); return game.Clock > clock - 1; }, "catches up at once"); Assert.IsNull(game.Replica.Trouble); Assert.Less(Game.Flat(goal, game.Human.Ship.transform.position), 2, "the ship is where it is at the host");
            // the host loads another match: nobody may be left looking at a place from the old one
            rig.Focus(game.Human.Ship.transform.position + new Vector3(150, 0, 90), true); yield return Wait(); ready = dora.Count('R'); { var old = game; Send(3, true); yield return Until(() => dora.Count('R') > ready && !old, "has the other match"); } Find(); yield return Wait(); Assert.Less(Game.Flat(rig.Pivot, game.Human.Ship.transform.position), 40, "looks at the own ship");
            // the host goes back to the lobby, and then leaves
            dora.Say('X'); Lobby(false); yield return Until(() => { var g = Object.FindAnyObjectByType<Game>(); return g && !g.Running && Shown("Dora starts the match"); }, "back in the lobby"); Find(); dora.Link.Close(); yield return Says("Dora has closed the game"); yield return PushNamed("join back"); yield return Push("Back"); Assert.IsNotNull(Find("Set sail")); LogAssert.NoUnexpectedReceived();
        }
    }
}
