using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The side of the host: the door, the friend who comes in, and the match that is sent to them.</summary>
    public sealed partial class Session
    {
        sealed class Visitor { public NetLink Link; public string Name; public float Since; }
        readonly List<Visitor> visitors = new(); Invite invite; string sign; bool playing;
        public string Code => invite?.Code;
        /// <summary>Somebody without the code who asks to come in.</summary>
        public string Stranger => visitors.FirstOrDefault(v => v.Name != null)?.Name;

        /// <summary>Opens a game for a friend. The running match, if there is one, can be joined at once. Null when the network cannot be used at all.</summary>
        public static Session Host(out string problem)
        {
            problem = null; NetPort port; var code = Invite.New(); try { port = NetPort.Host(code); } catch (SocketException e) { problem = "The network cannot be used: " + e.Message; return null; }
            var s = Make(true); s.port = port; s.invite = code; s.Stage = Stage.Lobby; s.HostCiv = MatchSetup.Next.Human; s.FriendCiv = MatchSetup.Next.Rival; s.Difficulty = MatchSetup.Next.Difficulty; s.Winters = MatchSetup.Next.Winters; if (Online) { s.meeting = new Meeting(port, code); s.router = new RouterDoor(port); } s.PutUpSign(); return s;
        }
        float opened = -1;
        /// <summary>What the host should know about their own network while they wait. Null when all is well.</summary>
        public string Advice
        {
            get
            {
                if (meeting == null || FriendHere) return null; if (opened < 0) opened = Time.unscaledTime; if (Time.unscaledTime - opened < 9) return null; if (meeting.Reached == 0 && !port.SeenOutside) return "This computer does not seem to be online. Only friends in the same network can join.";
                if (meeting.Reached == 0) return "The code does not work right now, because no message board can be reached. Friends in the same network can join."; return port.Strict && !(router?.Open ?? false) ? "Your router is strict. If your friend cannot get in, let them host and join their game." : null;
            }
        }
        /// <summary>Tests stay inside of this computer.</summary>
        public static bool Online = true; internal static bool Near = true;

        public void Choose(bool? versus = null, CivKind? mine = null, CivKind? theirs = null, Difficulty? level = null, bool? winters = null)
        {
            if (!IsHost) { if (mine is { } c) { FriendCiv = c; var w = Say('C'); w.Byte((int)c); Send(w); } return; }
            Versus = versus ?? Versus; HostCiv = mine ?? HostCiv; FriendCiv = theirs ?? FriendCiv; Difficulty = level ?? Difficulty; Winters = winters ?? Winters; TellLobby();
        }
        /// <summary>The setup of a new match, as agreed in the lobby.</summary>
        public MatchSetup Setup() => new() { Seed = MatchSetup.Next.Seed, Human = HostCiv, Rival = FriendCiv, Difficulty = Difficulty, Versus = Versus, Winters = Winters, Goods = MatchSetup.Next.Goods };
        void TellLobby() { if (!FriendHere) return; var w = Say('L'); w.Text(MyName); w.Bool(Versus); w.Byte((int)HostCiv); w.Byte((int)FriendCiv); w.Byte((int)Difficulty); w.Bool(Winters); w.Bool(Running); Send(w); }
        void PutUpSign() { string now = MyName + "|" + (FriendHere ? "full" : Running ? "a match is running" : "in the lobby"); if (now == sign || !Near) return; sign = now; port.Announce(MyName, now.Substring(now.IndexOf('|') + 1), Build); }

        void TickHost()
        {
            if (port.Fault is { } f && f != fault) { fault = f; Debug.LogWarning("Network: " + f.Message); } PutUpSign();
            while (port.Joined.TryDequeue(out var l)) { l.MaxMessage = 1 << 14; visitors.Add(new Visitor { Link = l, Since = Time.unscaledTime }); }
            for (int i = visitors.Count - 1; i >= 0; i--) { var v = visitors[i]; if (v.Link.State != LinkState.Open || v.Name == null && Time.unscaledTime - v.Since > 10) { if (v.Link.State == LinkState.Open) v.Link.Close(); visitors.RemoveAt(i); } else if (v.Name == null && v.Link.Inbox.TryDequeue(out var m)) try { Listen(v, m); } catch (InvalidDataException) { v.Link.Close(); } }
            Match(); if (link != null) if (link.State == LinkState.Open) Hear(); else Lost(); Clock();
            if (link != null && playing && game && game.Echo != null) game.Echo.Step(Time.unscaledDeltaTime, Time.timeScale == 0); Advise();
        }
        Exception fault;

        // ---------- at the door ----------
        void Listen(Visitor v, byte[] m)
        {
            var r = new Wire(m); if (r.Byte() != 'H') throw new InvalidDataException("no greeting"); int build = r.Int(); string name = Clean(r.Text(60), "Friend"); var known = r.Bytes(16);
            if (build != Build) { Refuse(v, "You two have different versions of the game. Copy the same version to both computers."); return; } bool back = token.Length == 16 && Seal.Same(known, 0, token, 0, 16) && known.Length == 16; if (back && link != null) { link.Close(); link = null; } if (link != null) { Refuse(v, "This game is full."); return; }
            v.Name = name; if (v.Link.Invited || back) Admit(v); else v.Link.Send(Say('W'));
        }
        static void Refuse(Visitor v, string why) { var w = Say('N'); w.Text(why); v.Link.Send(w); v.Name = null; v.Since = Time.unscaledTime - 8; }
        /// <summary>The answer to somebody who has no code.</summary>
        public void Answer(bool yes) { var v = visitors.FirstOrDefault(x => x.Name != null); if (v == null) return; if (yes && link == null) Admit(v); else Refuse(v, yes ? "This game is full." : "The host does not want to play right now."); }
        void Admit(Visitor v)
        {
            visitors.Remove(v); link = v.Link; FriendName = v.Name == MyName ? v.Name + " 2" : v.Name; port.Welcoming = false; token = Seal.Random(16); Stage = Stage.Lobby; meeting?.Dispose(); meeting = null; var w = Say('Y'); w.Raw(token); w.Text(FriendName); Send(w); TellLobby(); PutUpSign();
            if (game && game.Running) { bool waited = missing; missing = false; Seat(); Share(waited); } Heard($"{FriendName} has joined.");
        }
        void Heard(string text) { if (game && game.Running) game.Heard(text); }

        // ---------- the match ----------
        /// <summary>Notices when a match begins or ends here, however that came about.</summary>
        void Match()
        {
            var now = Game.Current; bool runs = now && now.Running; if (now == game && runs == Running) return; bool other = now != game; game = now; if (other) { playing = false; paused = 0; missing = held = false; }
            if (runs) { Running = true; Versus = game.Setup.Versus || Versus && game.Outlook != null; HostCiv = game.Setup.Human; FriendCiv = game.Setup.Rival; Difficulty = game.Setup.Difficulty; Winters = game.Setup.Winters; if (Versus && link == null) missing = true; Seat(); TellLobby(); if (link != null) Share(true, true); } else if (Running) { Running = false; packing = null; later.Clear(); Stage = link != null ? Stage.Lobby : Stage; Send(Say('X')); TellLobby(); }
        }
        /// <summary>Puts the friend, or the computer, in the place of the second people.</summary>
        void Seat() { if (!missing) game.Occupy(1, Versus); Introduce(game); }
        /// <summary>Sends the whole match. When both start together, the clock waits until the friend has it. In a fresh match, the friend starts by looking at their own people.</summary>
        void Share(bool wait, bool fresh = false)
        {
            match++; missing = false; held = wait; heldSince = Time.unscaledTime; playing = false; int seat = Versus ? 1 : 0; var data = game.Save(); var w = Say('M', 256); w.Int(match); w.Byte(seat); w.Text(MyName); w.Int(data.Length); w.Byte(paused); w.Bool(fresh); var head = w.ToArray(); packing = Task.Run(() => Pack(head, data)); later.Clear(); game.Echo = new MatchEcho(game, seat, Send); playing = true; Stage = Stage.Loading; Tell();
        }

        void Hear()
        {
            for (int i = 0; i < 400 && link != null && link.Inbox.TryDequeue(out var m); i++) try
            {
                var r = new Wire(m); switch ((char)r.Byte())
                {
                    case 'C': FriendCiv = !Running && Versus ? r.Pick<CivKind>() : FriendCiv; TellLobby(); break;
                    case 'R': if (r.Int() == match) { held = false; Stage = Stage.Playing; Tell(); } break;
                    case 'O': if (r.Byte() == (match & 255) && game && game.Running && Stage == Stage.Playing) game.Orders.Obey(game.Players[Versus ? 1 : 0], r); break;
                    case 'P': bool on = r.Bool(); if (Stage == Stage.Playing) { paused = on ? 2 : 0; Tell(); } break;
                    case 'A': if (r.Int() == match && game && game.Running && Time.unscaledTime > nextShare) { nextShare = Time.unscaledTime + 5; Debug.LogWarning("Network: sending the match again"); Share(false); } break;
                }
            }
            catch (InvalidDataException e) { Debug.LogWarning("Network: a message that makes no sense: " + e.Message); }
        }
        float nextShare;

        /// <summary>The friend is gone. A match against each other waits for them; together, the host simply goes on.</summary>
        void Lost()
        {
            bool left = link.State == LinkState.Closed; link = null; packing = null; later.Clear(); playing = false; held = false; paused = 0; Stage = Stage.Lobby; port.Welcoming = true; if (game) game.Echo = null; if (left) token = Array.Empty<byte>(); if (meeting == null && Online) meeting = new Meeting(port, invite);
            if (game && game.Running && game.Winner == null) { missing = Versus || !left; Heard(left ? $"{FriendName} has left the game." : $"The connection to {FriendName} is lost."); } PutUpSign(); if (!missing) Time.timeScale = 1;
        }
        /// <summary>The host does not want to wait any longer: the computer takes over, or the host leads their people alone.</summary>
        public void GoOnAlone() { if (!missing) return; missing = false; token = Array.Empty<byte>(); if (Versus) { game.Occupy(1, false); Introduce(game); } Time.timeScale = 1; }

        void Clock() { if (held && Time.unscaledTime - heldSince > LoadPatience) { held = false; Tell(); } if (Shares) { float want = paused != 0 || held || missing ? 0 : 1; if (Time.timeScale != want) Time.timeScale = want; } }

        void Advise()
        {
            if (!game || !game.Running) { Note(Stranger is { } s ? $"{s} wants to join your game." : null, ("Let them in", () => Answer(true)), ("No", () => Answer(false))); return; }
            if (Stranger is { } who && link == null) Note($"{who} wants to join your game.", ("Let them in", () => Answer(true)), ("No", () => Answer(false)));
            else if (missing) Note(FriendName == "" ? "Waiting for your friend. Give them this code: " + Code : $"Waiting for {FriendName}. The game goes on as soon as they are back.", (Versus ? "Let the computer play" : "Go on without them", GoOnAlone));
            else if (held) Note($"{FriendName} is loading the match..."); else if (paused == 2) Note($"{FriendName} has paused the game.", ("Go on", TogglePause)); else if (paused == 1) Note("Paused", ("Go on", TogglePause)); else Note(null);
        }
    }
}
