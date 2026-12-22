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

        [UnityTest]
        public IEnumerator HostsAMatch()
        {
            yield return Wait(); yield return Shot("mp-start"); yield return Push("Multiplayer"); yield return Shot("mp-choice"); yield return PushNamed("host"); var s = Session.Current; Assert.IsTrue(s && s.IsHost); Assert.IsTrue(Shown(s.Code), "the code is on the screen"); Assert.IsTrue(Shown("Waiting for your friend")); yield return Shot("mp-lobby-empty");
            // the wrong version, then the right one
            var old = New(Actor.Guest(s, true, "Ben", 12345)); yield return Until(() => old.Count('N') > 0, "the wrong version is refused"); Assert.IsFalse(s.FriendHere); old.Dispose();
            var ben = New(Actor.Guest(s, true, "Ben")); yield return Until(() => ben.Count('Y') > 0, "is let in"); yield return Says("Ben is here"); yield return Push("Against each other"); yield return Until(() => { ben.Listen(); var l = ben.Last('L'); l.Text(60); return l.Bool(); }, "the friend hears about it"); ben.Say('C', w => w.Byte((int)CivKind.Germans)); yield return Until(() => s.FriendCiv == CivKind.Germans, "the friend chooses their people"); yield return Shot("mp-lobby-host");
            yield return PushNamed("lobby sail"); Assert.IsTrue(game.Running && game.Setup.Versus); Assert.AreEqual(0, game.Computers.Count, "nobody plays by itself"); Assert.AreEqual(CivKind.Germans, game.Players[1].Civ.Kind); yield return Until(() => ben.Count('M') > 0, "the match is sent"); Assert.AreEqual(0, Time.timeScale, "waits for the friend"); Assert.IsTrue(Shown("Ben is loading"));
            { var m = ben.Last('M'); int number = m.Int(); Assert.AreEqual(1, m.Byte(), "leads the second people"); m.Text(60); int size = m.Int(); m.Byte(); var match = Session.Unpack(m.Data, m.At, size); Assert.AreEqual(size, match.Length); ben.Say('R', w => w.Int(number)); }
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

        [UnityTest]
        public IEnumerator JoinsAMatch()
        {
            // a match of the host, with half a minute of reports
            game.Begin(new MatchSetup { Seed = 5, Versus = true, Human = CivKind.Greeks, Rival = CivKind.Germans }); Run(20); var match = game.Save(); var reports = new List<byte[]>(); game.Echo = new MatchEcho(game, 1, w => reports.Add(w.ToArray())); foreach (var p in game.Players) p.Ship.SailTo(p.Ship.transform.position + p.Ship.transform.forward * 80); for (int i = 0; i < 300; i++) { game.Tick(.1f); game.Echo.Step(.1f, false); } float clock = game.Clock; var goal = game.Players[1].Ship.transform.position; yield return SceneManager.LoadSceneAsync("Game"); Find(); yield return Wait();
            var invite = Invite.New(); var dora = New(new Actor { Port = NetPort.Host(invite, 27460) }); dora.Port.Announce("Dora", "in the lobby", Session.Build); void Lobby(bool running) => dora.Say('L', w => { w.Text("Dora"); w.Bool(true); w.Byte(1); w.Byte(0); w.Byte(1); w.Bool(running); }); void Send(int number) { var w = Actor.Line('M', x => { x.Int(number); x.Byte(1); x.Text("Dora"); x.Int(match.Length); x.Byte(0); }); var all = Session.Pack(w.ToArray(), match); dora.Link.Send(all, all.Length); dora.Say('Z', x => { x.Byte(0); x.Bool(false); }); }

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
            // the host goes back to the lobby, and then leaves
            dora.Say('X'); Lobby(false); yield return Until(() => { var g = Object.FindAnyObjectByType<Game>(); return g && !g.Running && Shown("Dora starts the match"); }, "back in the lobby"); Find(); dora.Link.Close(); yield return Says("Dora has closed the game"); yield return PushNamed("join back"); yield return Push("Back"); Assert.IsNotNull(Find("Set sail")); LogAssert.NoUnexpectedReceived();
        }
    }
}
