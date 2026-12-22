using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;

namespace HearthAndDominion
{
    /// <summary>
    /// How two computers find each other over the internet with nothing but an invite code. Both leave short encrypted letters with their addresses at a public message board (ntfy, free and without an account),
    /// at a place that only the code leads to. Then both knock at each other's addresses at the same time, which opens the way through most routers. The game itself never runs over the board.
    /// </summary>
    public sealed class Meeting : IDisposable
    {
        /// <summary>Several boards, so that one of them may be out of order.</summary>
        public static string[] Boards = { "https://ntfy.sh", "https://ntfy.envs.net", "https://ntfy.adminforge.de" };
        public static string[] Mirrors = { "stun.l.google.com:19302", "stun.cloudflare.com:3478", "stun.nextcloud.com:3478" };

        readonly NetPort port; readonly Invite invite; readonly bool host; readonly byte[] me = Seal.Random(8); readonly HashSet<string> read = new(); readonly List<HttpWebRequest> open = new(); readonly CancellationTokenSource end = new(); int reached, letters;
        /// <summary>How many boards can be reached at the moment.</summary>
        public int Reached => Volatile.Read(ref reached);
        /// <summary>The other side has written to us.</summary>
        public bool Answered => Volatile.Read(ref letters) > 0;
        /// <summary>What went wrong last, for the log.</summary>
        public string Trouble { get; private set; }

        public Meeting(NetPort port, Invite invite)
        {
            this.port = port; this.invite = invite; host = port.IsHost; Background("Mirrors", FindMirrors); for (int i = 0; i < Boards.Length; i++) { string board = Boards[i]; Background("Board", () => Listen(board)); } if (!host) Background("Letters", Write);
        }
        void Background(string name, Action work) => new Thread(() => { try { work(); } catch (Exception e) { Trouble = e.Message; } }) { IsBackground = true, Name = name }.Start();
        public void Dispose() { end.Cancel(); port.AskOutside(Array.Empty<IPEndPoint>()); lock (open) foreach (var r in open.ToArray()) Background("Hang up", r.Abort); }
        bool Wait(double seconds) => !end.Token.WaitHandle.WaitOne((int)(seconds * 1000));

        void FindMirrors()
        {
            var all = new List<IPEndPoint>(); foreach (string m in Mirrors) foreach (var a in Resolve(m, 3478)) if (all.Count(x => x.AddressFamily == a.AddressFamily) < 3 && !all.Contains(a)) { all.Add(a); if (!end.IsCancellationRequested) port.AskOutside(all.ToArray()); }
        }
        /// <summary>A name or number with or without a port. Takes a while, so never on the main thread.</summary>
        public static IPEndPoint[] Resolve(string text, int usual)
        {
            text = text.Trim(); int at = text.LastIndexOf(':'), p = usual; string name = text; if (text.StartsWith("[") && text.Contains(']')) { int e = text.IndexOf(']'); name = text.Substring(1, e - 1); if (e + 1 < text.Length && !(text[e + 1] == ':' && int.TryParse(text.Substring(e + 2), out p))) return Array.Empty<IPEndPoint>(); }
            else if (at > 0 && text.IndexOf(':') == at) { name = text.Substring(0, at); if (!int.TryParse(text.Substring(at + 1), out p)) return Array.Empty<IPEndPoint>(); } if (p is < 1 or > 65535) return Array.Empty<IPEndPoint>();
            try { return (IPAddress.TryParse(name, out var ip) ? new[] { ip } : Dns.GetHostAddresses(name)).Where(a => a.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6).Take(6).Select(a => new IPEndPoint(a, p)).ToArray(); } catch (Exception e) when (e is SocketException or ArgumentException) { return Array.Empty<IPEndPoint>(); }
        }

        // ---------- the boards ----------
        HttpWebRequest Ask(string url, string method, int patience)
        {
            var r = (HttpWebRequest)WebRequest.Create(url); r.Method = method; r.Timeout = 10000; r.ReadWriteTimeout = patience; r.KeepAlive = false; r.AllowAutoRedirect = false; r.ServicePoint.ConnectionLimit = 12; lock (open) open.Add(r); if (end.IsCancellationRequested) r.Abort(); return r;
        }
        void Listen(string board)
        {
            double pause = 2; while (!end.IsCancellationRequested)
            {
                HttpWebRequest r = null; bool counted = false; try
                {
                    r = Ask($"{board}/{invite.Place}/json?since=30s", "GET", 100000); using var answer = r.GetResponse(); using var lines = new StreamReader(new Limited(answer.GetResponseStream())); Interlocked.Increment(ref reached); counted = true;
                    while (lines.ReadLine() is { } line) { pause = 2; var m = Regex.Match(line, "\"message\":\"([A-Za-z0-9_-]{40,1400})\""); if (m.Success) Read(m.Groups[1].Value, board); }
                }
                catch (Exception e) when (e is WebException or IOException or ObjectDisposedException or InvalidOperationException) { if (!end.IsCancellationRequested) Trouble = $"{board}: {e.Message}"; }
                finally { if (counted) Interlocked.Decrement(ref reached); if (r != null) lock (open) open.Remove(r); }
                if (!Wait(pause)) return; pause = Math.Min(60, pause * 2);
            }
        }
        /// <summary>A stream that nobody can use to fill the memory: lines at the board are short.</summary>
        sealed class Limited : Stream
        {
            readonly Stream s; int line; public Limited(Stream s) => this.s = s;
            public override int Read(byte[] b, int at, int n) { int got = s.Read(b, at, Math.Min(n, 1024)); for (int i = 0; i < got; i++) if (b[at + i] == '\n') line = 0; else if (++line > 16384) throw new IOException("line too long"); return got; }
            public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false; public override long Length => 0; public override long Position { get => 0; set { } }
            public override void Flush() { } public override long Seek(long o, SeekOrigin w) => 0; public override void SetLength(long v) { } public override void Write(byte[] b, int at, int n) { }
            protected override void Dispose(bool all) { if (all) s.Dispose(); base.Dispose(all); }
        }
        void Leave(string board, byte[] letter)
        {
            HttpWebRequest r = null; try { r = Ask($"{board}/{invite.Place}", "POST", 10000); r.ContentType = "text/plain"; var body = System.Text.Encoding.ASCII.GetBytes(Convert.ToBase64String(letter).TrimEnd('=').Replace('+', '-').Replace('/', '_')); r.ContentLength = body.Length; using (var s = r.GetRequestStream()) s.Write(body, 0, body.Length); using var answer = r.GetResponse(); }
            catch (Exception e) when (e is WebException or IOException or ObjectDisposedException or InvalidOperationException) { if (!end.IsCancellationRequested) Trouble = $"{board}: {e.Message}"; }
            finally { if (r != null) lock (open) open.Remove(r); }
        }

        // ---------- the letters ----------
        void Write()
        {
            for (int i = 0; i < 40 && !port.SeenOutside; i++) if (!Wait(.05)) return; // the address in the internet is usually there at once
            foreach (double pause in new[] { 3.0, 5, 8, 12 }) { if (Answered && pause > 5) return; var letter = Letter(me); foreach (string b in Boards) { string board = b; Background("Letter", () => Leave(board, letter)); } if (!Wait(pause)) return; }
        }
        byte[] Letter(byte[] guest)
        {
            var w = new Wire(); w.Raw(Seal.Random(16)); w.Byte(host ? 2 : port.Strict ? 3 : 1); w.Raw(guest); var all = port.Addresses(); w.Byte(all.Count); foreach (var a in all) { var b = a.Address.GetAddressBytes(); w.Byte(b.Length); w.Raw(b); w.Short(a.Port); } int n = w.At; w.Raw(new byte[Seal.Tag]);
            var letter = w.ToArray(); using var seal = new Seal(Seal.Mark(invite.Letter, letter, 16), "letter"); seal.Close(letter, 16, n - 16, 1); return letter;
        }
        void Read(string text, string board)
        {
            try
            {
                var p = Convert.FromBase64String(text.Replace('-', '+').Replace('_', '/') + new string('=', (4 - text.Length % 4) % 4)); if (p.Length < 16 + 10 + Seal.Tag) return; string name = Convert.ToBase64String(p, 0, 16); using (var seal = new Seal(Seal.Mark(invite.Letter, p, 16), "letter")) if (!seal.Open(p, 16, p.Length, 1)) return;
                lock (read) if (read.Count > 500 || !read.Add(name)) return; var r = new Wire(p, 16, p.Length - 16 - Seal.Tag); int kind = r.Byte(); var guest = r.Raw(8); var there = new List<IPEndPoint>(); for (int n = r.Number(16, "addresses"); n > 0; n--) { int size = r.Byte(); if (size is not (4 or 16)) return; var a = new IPAddress(r.Raw(size)); int at = r.Short(); if (at > 0) there.Add(new IPEndPoint(a, at)); }
                if (host && kind is (1 or 3)) { Interlocked.Increment(ref letters); port.KnockAt(there); if (kind == 3) foreach (var a in there) port.KnockWide(a.Address); var answer = Letter(guest); foreach (string b in Boards) { string other = b; Background("Letter", () => Leave(other, answer)); } }
                else if (!host && kind == 2 && Seal.Same(guest, 0, me, 0, 8)) { Interlocked.Increment(ref letters); port.RingAlso(there); }
            }
            catch (Exception e) when (e is FormatException or InvalidDataException) { }
        }
    }
}
