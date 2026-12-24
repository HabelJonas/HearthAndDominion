using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The side of the friend: finding the host, showing their match, and coming back when the line breaks.</summary>
    public sealed partial class Session
    {
        MatchReplica replica; Task<byte[]> unpacking; Task<IPEndPoint[]> asking; int seat, startPaused; float since, nextTry, nextAsk; bool loading, fresh; string hint; readonly HashSet<string> rung = new(); Outlook memory; int[] chosen = Array.Empty<int>(); int[][] groups; NetLink before; List<IPEndPoint> back = new();
        public MatchReplica Replica => replica;
        /// <summary>What is happening while the friend is being called.</summary>
        public string Hint => hint;
        public List<FoundGame> Nearby => port?.Found ?? new();

        /// <summary>Looks around for games in the same network.</summary>
        public static Session Browse(out string problem) { problem = null; NetPort p; try { p = NetPort.Guest(); } catch (SocketException e) { problem = "The network cannot be used: " + e.Message; return null; } var s = Make(false); s.port = p; if (Near) p.LookAround(Build); return s; }

        public void Join(FoundGame g) { if (!g.Fits) { Fail("This game has a different version. Copy the same version to both computers."); return; } Call(null, new[] { g.At }, 15); FriendName = Clean(g.Name, "Host"); hint = $"Calling {FriendName}..."; }
        /// <summary>With an invite code, or with the address of the host.</summary>
        public void Join(string text)
        {
            text = (text ?? "").Trim(); if (text == "") { Fail("Type the code that your friend gave you."); return; } FriendName = "Your friend";
            if (Invite.Looks(text) || !text.Contains('.') && !text.Contains(':') && text != "localhost") { if (!Invite.TryRead(text, out var code)) { Fail("There is a mistake in this code. It has 20 letters and numbers, like ABCDE-12345-FGHJK-67890."); return; } invite = code; Call(code, Nearby.Select(g => g.At), 60); if (Online) meeting = new Meeting(port, code); hint = "Looking for your friend..."; return; }
            Stop(); Stage = Stage.Calling; since = Time.unscaledTime; hint = "Looking up this address..."; asking = Task.Run(() => Meeting.Resolve(text, NetPort.Usual));
        }
        void Call(Invite code, IEnumerable<IPEndPoint> to, float seconds) { Stop(); invite = code; rung.Clear(); link = port.Ring(to, code, seconds); Stage = Stage.Calling; since = Time.unscaledTime; }
        void Stop() { asking = null; port?.HangUp(); meeting?.Dispose(); meeting = null; if (link is { State: LinkState.Open }) link.Close(); link = null; Problem = null; }
        /// <summary>Back to the list of games.</summary>
        public void Cancel() { Stop(); Stage = Stage.Browsing; invite = null; token = Array.Empty<byte>(); }
        public void Fail(string why) { Stop(); Problem = why; Stage = Stage.Failed; loading = false; unpacking = null; replica = null; token = Array.Empty<byte>(); if (game && game.IsReplica) Menu(); }

        void TickGuest()
        {
            var now = Game.Current; if (now != game) game = now;
            if (loading) { if (unpacking is { IsCompleted: true } u) { unpacking = null; if (u.IsFaulted) { Fail("The match did not arrive in one piece. Try it again."); return; } if (fresh) memory = null; else if (game && game.IsReplica && game.Running) Remember(); Game.Pending = u.Result; Menu(); } else if (unpacking == null && game && game.IsReplica && game.Replica == replica && game.Running) Arrived(); if (link is { State: LinkState.Open }) { Advise2(); return; } }
            if (asking is { IsCompleted: true } a) { asking = null; if (a.IsFaulted || a.Result.Length == 0) { Fail("There is no computer with this name or address."); return; } Call(null, a.Result, 15); hint = "Calling this address..."; }
            if (Stage == Stage.Calling && link != null) Ringing(); else if (Stage == Stage.Broken) Again(); else if (link != null) if (link.State == LinkState.Open) Heed(); else Broken();
            if (game && game.IsReplica && Shares) { float want = paused != 0 || held || Stage == Stage.Broken ? 0 : 1; if (Time.timeScale != want) Time.timeScale = want; }
            if (replica is { Trouble: not null } && Stage == Stage.Playing && Time.unscaledTime > nextAsk) { nextAsk = Time.unscaledTime + 8; var w = Say('A'); w.Int(match); Send(w); } Advise2();
        }

        // ---------- finding the host ----------
        void Ringing()
        {
            float t = Time.unscaledTime - since; if (invite != null) { var more = Nearby.Where(g => rung.Add(g.At.ToString())).Select(g => g.At).ToList(); if (more.Count > 0) port.RingAlso(more); }
            switch (link.State)
            {
                case LinkState.Open: Greet(); return;
                case LinkState.Refused: Fail(link.Reason ?? "The host said no."); return;
                case LinkState.Lost or LinkState.Closed: Fail(Why()); return;
            }
            if (invite == null) return; hint = meeting == null || t < 4 ? "Looking for your friend..." : meeting.Answered ? "Your friend is there. Opening the way between you..." : meeting.Reached == 0 ? "Looking for your friend... This computer does not seem to be online." : t < 12 ? "Looking for your friend..." : "Nobody answers yet. Is your friend's game still open, and is the code right?"; if (t > 40 && !(meeting?.Answered ?? false)) Fail(Why());
        }
        string Why() => invite == null ? "Nobody answers there. Is the game of your friend open?" : meeting == null || meeting.Answered ? "Your friend is there, but your two networks do not let each other through. Turn it around: let your friend host, and you join." : meeting.Reached == 0 ? "This computer is not online, and no such game was found in your network." : "Nobody answers. Is your friend's game still open, and is the code right?";
        void Greet() { meeting?.Dispose(); meeting = null; Stage = Stage.Asking; hint = "Saying hello..."; var w = Say('H', 128); w.Int(Build); w.Text(MyName); w.Bytes(token); Send(w); }

        // ---------- listening to the host ----------
        void Heed()
        {
            while (!loading && link != null && link.State == LinkState.Open && link.Inbox.TryDequeue(out var m))
            {
                var r = new Wire(m); switch ((char)r.Byte())
                {
                    case 'W': hint = $"Waiting until {FriendName} lets you in..."; break;
                    case 'N': Fail(Shared.Plain(r.Text(200), 200)); return;
                    case 'Y': token = r.Raw(16); r.Text(60); Stage = Stage.Lobby; hint = null; break;
                    case 'L': FriendName = Clean(r.Text(60), "Host"); Versus = r.Bool(); HostCiv = r.Pick<CivKind>(); FriendCiv = r.Pick<CivKind>(); Difficulty = r.Pick<Difficulty>(); Winters = r.Bool(); Running = r.Bool(); break;
                    case 'M': { match = r.Int(); seat = r.Byte() & 1; Versus = seat == 1; FriendName = Clean(r.Text(60), "Host"); int size = r.Int(); paused = r.Byte(); fresh = r.Bool(); int at = r.At; loading = true; Stage = Stage.Loading; replica = new MatchReplica(Send, match); unpacking = Task.Run(() => Unpack(m, at, size)); break; }
                    case 'F': replica?.Receive(r); break;
                    case 'Z': paused = r.Byte(); held = r.Bool(); break;
                    case 'X': Running = false; paused = 0; held = false; Stage = Stage.Lobby; replica = null; memory = null; if (game && game.IsReplica) Menu(); break;
                }
            }
        }
        /// <summary>The new scene is about to build the match of the host.</summary>
        public void Prepare(Game g) { if (IsHost || replica == null) return; g.Seat = seat; g.Replica = replica; if (memory != null) { var m = memory; var ids = chosen; var sets = groups; replica.Memory = x => new Outlook { Pivot = m.Pivot, Yaw = m.Yaw, Distance = m.Distance, Goal = m.Goal, Selection = ids.Select(x.Find).Where(e => e).ToList(), Groups = sets?.Select(s => s?.Select(x.Find).Where(e => e).ToArray()).ToArray() }; } }
        void Arrived() { loading = false; Stage = Stage.Playing; var w = Say('R'); w.Int(match); Send(w); }
        void Remember() { memory = game.Note(); chosen = memory.Selection.Where(e => e).Select(e => e.Id).ToArray(); groups = memory.Groups?.Select(s => s?.Where(e => e).Select(e => e.Id).ToArray()).ToArray(); }

        // ---------- a broken line ----------
        void Broken()
        {
            if (link.State == LinkState.Closed && link.Reason == null) { string who = FriendName; Fail($"{who} has closed the game."); return; } if (Stage is Stage.Asking or Stage.Lobby && !(game && game.IsReplica)) { Fail("The connection is lost."); return; }
            if (game && game.IsReplica && game.Winner != null) { link = null; Stage = Stage.Failed; Problem = "The connection is lost."; return; } if (link.Remote != null) back = new List<IPEndPoint> { link.Remote }; before = link; Stage = Stage.Broken; since = nextTry = Time.unscaledTime; link = null; loading = false; unpacking = null; paused = 0; held = false;
        }
        void Again()
        {
            if (link != null) { if (link.State == LinkState.Open) { Greet(); return; } if (link.State == LinkState.Calling) return; link = null; nextTry = Time.unscaledTime + 1; } if (Time.unscaledTime < nextTry) return;
            var to = back.Concat(Nearby.Where(g => g.Name == FriendName).Select(g => g.At)).Distinct().ToList(); link = port.Ring(to, invite, 20); if (invite != null && Online) { meeting?.Dispose(); meeting = new Meeting(port, invite); }
        }

        void Advise2()
        {
            if (!(game && game.IsReplica)) { Note(null); return; } if (Stage is Stage.Broken or Stage.Asking) Note($"The connection to {FriendName} is lost. Trying to get back... {Time.unscaledTime - since:0} s", ("Leave", Leave)); else if (Stage == Stage.Loading) Note("Loading the match...");
            else if (paused == 1) Note($"{FriendName} has paused the game.", ("Go on", TogglePause)); else if (paused == 2) Note("Paused", ("Go on", TogglePause)); else if (held) Note("Waiting for the start..."); else Note(null);
        }
        /// <summary>Back to the start menu, without the friend.</summary>
        public static void Leave() { bool there = Game.Current && Game.Current.IsReplica; End(); if (there) Menu(); }
    }
}
