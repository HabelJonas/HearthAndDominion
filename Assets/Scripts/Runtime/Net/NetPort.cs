using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace HearthAndDominion
{
    /// <summary>
    /// The door of this computer to other players: one UDP port and one thread that serves it. A host waits here for guests, a guest calls a host from here.
    /// Whoever connects first agrees on a secret key; after that every packet is encrypted, and packets of anybody else are thrown away.
    /// </summary>
    public sealed partial class NetPort : IDisposable
    {
        /// <summary>The port of a host, if it is free. Both sides need the same version of the protocol.</summary>
        public const int Usual = 27440, Protocol = 11; const int Hello = 1 + 1 + 1 + 16 + KeyPair.Size + 32, Welcome = 1 + 16 + 4 + 16 + KeyPair.Size + 32;
        sealed class Call { public NetLink Link; public byte[] Nonce, Door; public readonly List<IPEndPoint> To = new(); public double Next, Until; }
        sealed class Knock { public IPEndPoint To; public double Next, Until; }

        static readonly Stopwatch clock = Stopwatch.StartNew(); public static double Now => clock.Elapsed.TotalMilliseconds;
        readonly object gate = new(); Socket four; readonly Socket six; readonly Thread thread; readonly byte[] inbox = new byte[4096]; readonly List<Socket> ready = new(); volatile bool stop;
        readonly Dictionary<uint, NetLink> links = new(); readonly Dictionary<string, (byte[] welcome, NetLink link)> greeted = new(); readonly List<Knock> knocks = new(); readonly KeyPair pair = new(); readonly byte[] door; Call call; double nextStranger;

        public readonly bool IsHost; public readonly int Port;
        /// <summary>Guests who have just connected. The host still decides whether they may play.</summary>
        public readonly ConcurrentQueue<NetLink> Joined = new();
        /// <summary>Is there still a free seat? Otherwise everybody who knocks is told that the game is full.</summary>
        public volatile bool Welcoming = true;
        /// <summary>Tests lose, delay and copy packets here.</summary>
        internal Func<byte[], int, IPEndPoint, bool> Weather;

        NetPort(bool host, Invite invite, int wish)
        {
            IsHost = host; door = invite?.Door; four = Bind(AddressFamily.InterNetwork, wish) ?? throw new SocketException((int)SocketError.AddressAlreadyInUse); Port = ((IPEndPoint)four.LocalEndPoint).Port;
            six = Bind(AddressFamily.InterNetworkV6, Port); thread = new Thread(Run) { IsBackground = true, Name = "Network" };
        }
        /// <summary>Opens the usual port, or one of the next when another game has it already.</summary>
        public static NetPort Host(Invite invite, int port = Usual)
        {
            for (int i = 0; i < 8; i++) try { return Started(new NetPort(true, invite, port + i)); } catch (SocketException) { } return Started(new NetPort(true, invite, 0));
        }
        public static NetPort Guest() => Started(new NetPort(false, null, 0));
        static NetPort Started(NetPort p) { p.thread.Start(); return p; }

        static Socket Bind(AddressFamily family, int port)
        {
            Socket s = null; bool v6 = family == AddressFamily.InterNetworkV6;
            try
            {
                s = new Socket(family, SocketType.Dgram, ProtocolType.Udp) { Blocking = false }; if (v6) s.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.IPv6Only, true); else s.EnableBroadcast = true;
                s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, false); // Mono lets two games on one computer share a port otherwise, and only the second one hears anything
                s.ReceiveBufferSize = s.SendBufferSize = 1 << 20; if (Environment.OSVersion.Platform == PlatformID.Win32NT) s.IOControl(-1744830452, new byte[4], null); // Windows would otherwise report an error when somebody has gone
                s.Bind(new IPEndPoint(v6 ? IPAddress.IPv6Any : IPAddress.Any, port)); return s;
            }
            catch (Exception) when (v6) { s?.Close(); return null; } catch { s?.Close(); throw; }
        }

        public void Dispose()
        {
            if (stop) return; lock (gate) { foreach (var l in links.Values) l.Close(); call?.Link.End(LinkState.Closed); call = null; links.Clear(); }
            stop = true; if (Thread.CurrentThread != thread) thread.Join(500); four.Close(); six?.Close(); street?.Close(); foreach (var s in swarm) s.Close(); swarm.Clear();
        }

        // ---------- the thread ----------
        void Run()
        {
            while (!stop)
            {
                try
                {
                    ready.Clear(); ready.Add(four); if (six != null) ready.Add(six); if (street != null) ready.Add(street); Socket.Select(ready, null, null, 4000);
                    foreach (var s in ready) Empty(s); if (swarm.Count > 0) foreach (var s in swarm.ToArray()) if (s.Available > 0) { Adopt(s); Empty(s); break; }
                    lock (gate) Tick(Now);
                }
                catch (ObjectDisposedException) { return; }
                catch (Exception e) { Fault = e; Thread.Sleep(20); }
            }
        }
        void Empty(Socket s) { for (int i = 0; i < 400 && s.Available > 0; i++) { EndPoint from = new IPEndPoint(s.AddressFamily == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any, 0); int n; try { n = s.ReceiveFrom(inbox, ref from); } catch (SocketException) { continue; } Handle(s, inbox, n, (IPEndPoint)from); } }
        /// <summary>The last surprise on the network thread, for the log.</summary>
        public Exception Fault { get; private set; }

        internal void Post(byte[] packet, int length, IPEndPoint to) { if (Weather == null || Weather(packet, length, to)) Throw(packet, length, to); }
        internal void Throw(byte[] packet, int length, IPEndPoint to)
        {
            var s = to.AddressFamily == AddressFamily.InterNetworkV6 ? six : four; if (s == null || stop) return; try { s.SendTo(packet, 0, length, SocketFlags.None, to); } catch (SocketException) { } catch (ObjectDisposedException) { }
        }

        void Tick(double now)
        {
            foreach (var l in links.Values) { l.Tick(now); if (l.State == LinkState.Calling && now - l.Born > 12000) l.End(LinkState.Lost); }
            foreach (uint id in links.Where(l => l.Value.State is LinkState.Closed or LinkState.Lost or LinkState.Refused).Select(l => l.Key).ToArray()) links.Remove(id);
            foreach (string k in greeted.Where(g => g.Value.link.State is LinkState.Closed or LinkState.Lost or LinkState.Refused).Select(g => g.Key).ToArray()) greeted.Remove(k);
            if (call != null)
            {
                if (now > call.Until) { call.Link.End(LinkState.Lost); call = null; }
                else if (now > call.Next) { call.Next = now + 250; var hello = Greeting(call); foreach (var to in call.To) Post(hello, hello.Length, to); }
            }
            for (int i = knocks.Count - 1; i >= 0; i--) { var k = knocks[i]; if (now > k.Until) knocks.RemoveAt(i); else if (now > k.Next) { k.Next = now + 200; Post(new[] { (byte)'P', (byte)Protocol }, 2, k.To); } }
            Swarm(now); Look(now); Listen(now);
        }

        // ---------- strict routers ----------
        // Some routers give a new outside port to every connection, so nobody can know where to knock. Then the guest calls from many ports at once and the host knocks at random ones: sooner or later two of them meet.
        readonly List<Socket> swarm = new(); readonly List<(IPAddress to, double until)> wide = new(); readonly Random dice = new(); int turn; double nextRound; const int Bees = 220;
        public bool Strict { get { lock (gate) return outside.Where(o => o.AddressFamily == AddressFamily.InterNetwork).GroupBy(o => o.Address).Any(g => g.Count() > 1); } }
        /// <summary>The host knocks at any port of this guest, a few at a time, until somebody has joined.</summary>
        public void KnockWide(IPAddress guest) { lock (gate) if (wide.Count < 3 && !IsPrivate(guest) && guest.AddressFamily == AddressFamily.InterNetwork && !wide.Any(w => w.to.Equals(guest))) wide.Add((guest, Now + 15000)); }

        void Swarm(double now)
        {
            for (int i = wide.Count - 1; i >= 0; i--) { if (now > wide[i].until || links.Count > 0) { wide.RemoveAt(i); continue; } for (int k = 0; k < 4; k++) Post(new[] { (byte)'P', (byte)Protocol }, 2, new IPEndPoint(wide[i].to, dice.Next(1024, 65536))); }
            if (call == null || !Strict) { if (swarm.Count > 0) { foreach (var s in swarm) s.Close(); swarm.Clear(); } return; } if (now - call.Link.Born < 1500) return; var to = call.To.Where(t => t.AddressFamily == AddressFamily.InterNetwork && !IsPrivate(t.Address)).Take(2).ToArray(); if (to.Length == 0) return;
            if (swarm.Count == 0) { for (int i = 0; i < Bees; i++) try { swarm.Add(Bind(AddressFamily.InterNetwork, 0)); } catch (SocketException) { break; } turn = 0; nextRound = 0; } if (now < nextRound) return;
            var hello = Greeting(call); for (int k = 0; k < 3 && turn < swarm.Count; k++, turn++) foreach (var t in to) try { swarm[turn].SendTo(hello, t); } catch (SocketException) { } if (turn >= swarm.Count) { turn = 0; nextRound = now + 4000; }
        }
        /// <summary>One of the many ports got through: from now on it is the only one.</summary>
        void Adopt(Socket s) { lock (gate) { swarm.Remove(s); foreach (var o in swarm) o.Close(); swarm.Clear(); four.Close(); four = s; } }

        void Handle(Socket s, byte[] p, int n, IPEndPoint from)
        {
            if (n < 1) return; lock (gate)
            {
                double now = Now; if (s == street) { Heard(p, n, from); return; }
                try
                {
                    switch ((char)p[0])
                    {
                        case 'D': if (n > 5 && links.TryGetValue((uint)new Wire(p, 1, 4).Int(), out var link)) Data(link, p, n, from, now); break;
                        case 'H': if (IsHost) Greet(p, n, from, now); break;
                        case 'W': if (call != null) Welcomed(p, n, from, now); break;
                        case 'N': if (call != null && n >= 19 && Seal.Same(p, 1, call.Nonce, 0, 16)) { call.Link.Reason = p[17] > Protocol ? "Your friend has a newer version of the game." : p[17] < Protocol ? "Your friend has an older version of the game." : "This game is full."; call.Link.End(LinkState.Refused); call = null; } break;
                        case 'P': if (call != null && call.To.Count < 24) { if (!call.To.Contains(from)) call.To.Add(from); call.Next = 0; } break; // the host has reached us from an address nobody knew
                        case 'Q': case 'A': Neighbour(p, n, from); break;
                        default: Outside(p, n); break;
                    }
                }
                catch (InvalidDataException) { }
            }
        }
        void Data(NetLink link, byte[] p, int n, IPEndPoint from, double now)
        {
            bool calling = link.State == LinkState.Calling;
            try { if (!link.Receive(p, n, from, now)) return; if (link.Inbox.Count > 20000) throw new InvalidDataException("too many messages"); } catch (InvalidDataException e) { link.Reason = e.Message; link.End(LinkState.Closed); return; }
            if (calling && link.State == LinkState.Open) Joined.Enqueue(link);
        }

        // ---------- agreeing on a key ----------
        byte[] Greeting(Call c) { var w = new Wire(Hello); w.Byte('H'); w.Byte(Protocol); w.Bool(c.Door != null); w.Raw(c.Nonce); w.Raw(pair.Public); w.Raw(Seal.Mark(c.Door ?? new byte[32], w.Data, w.At)); return w.ToArray(); }

        void Greet(byte[] p, int n, IPEndPoint from, double now)
        {
            if (n < 19) return; var r = new Wire(p, 1, n - 1); int version = r.Byte(); bool invited = r.Bool(); var nonce = r.Raw(16);
            if (version != Protocol) { Refuse(nonce, from); return; } if (n != Hello) return; string name = Convert.ToBase64String(nonce); if (greeted.TryGetValue(name, out var known)) { if (known.link.State == LinkState.Calling) Post(known.welcome, known.welcome.Length, from); return; }
            var other = r.Raw(KeyPair.Size); if (invited && door == null || !Seal.Same(Seal.Mark(invited ? door : new byte[32], p, n - 32), 0, p, n - 32, 32)) return; if (!Welcoming || greeted.Count >= 8) { Refuse(nonce, from); return; }
            if (!invited) { if (now < nextStranger) return; nextStranger = now + 400; } var secret = pair.With(other); if (secret == null) return;
            var link = new NetLink(this, gate, (uint)new Wire(Seal.Random(4)).Int()) { Invited = invited }; var w = new Wire(Welcome); w.Byte('W'); w.Raw(nonce); w.Int((int)link.Id); w.Raw(Seal.Random(16)); w.Raw(pair.Public);
            var key = Key(invited ? door : null, secret, p, n, w); w.Raw(Seal.Mark(Seal.Derive(key, "welcome"), w.Data, w.At)); link.Start(key, true, now); links[link.Id] = link; var welcome = w.ToArray(); greeted[name] = (welcome, link); Post(welcome, welcome.Length, from);
        }
        void Refuse(byte[] nonce, IPEndPoint to) { var w = new Wire(20); w.Byte('N'); w.Raw(nonce); w.Byte(Protocol); w.Byte(0); Post(w.Data, w.At, to); }

        /// <summary>The key depends on the common secret, the invite code, and on every byte both sides have said so far.</summary>
        static byte[] Key(byte[] door, byte[] secret, byte[] hello, int length, Wire welcome) { var all = new Wire(1024); all.Raw(secret); all.Raw(hello, 0, length); all.Raw(welcome.Data, 0, welcome.At); return Seal.Mark(door ?? new byte[32], all.Data, all.At); }

        void Welcomed(byte[] p, int n, IPEndPoint from, double now)
        {
            if (n != Welcome || !Seal.Same(p, 1, call.Nonce, 0, 16)) return; var r = new Wire(p, 17, n - 17); uint id = (uint)r.Int(); r.Raw(16); var secret = pair.With(r.Raw(KeyPair.Size)); if (secret == null) return;
            var w = new Wire(Welcome); w.Raw(p, 0, n - 32); var hello = Greeting(call); var key = Key(call.Door, secret, hello, hello.Length, w); if (!Seal.Same(Seal.Mark(Seal.Derive(key, "welcome"), p, n - 32), 0, p, n - 32, 32)) return;
            var l = call.Link; l.Id = id; l.Invited = call.Door != null; l.Remote = from; l.Start(key, false, now); l.State = LinkState.Open; links[id] = l; call = null;
        }

        // ---------- what the game asks for ----------
        /// <summary>Calls a host. More addresses may follow while it rings.</summary>
        public NetLink Ring(IEnumerable<IPEndPoint> to, Invite invite, double seconds = 30)
        {
            lock (gate) { call?.Link.End(LinkState.Closed); var link = new NetLink(this, gate, 0) { Born = Now }; call = new Call { Link = link, Nonce = Seal.Random(16), Door = invite?.Door, Until = Now + seconds * 1000 }; call.To.AddRange(to.Take(16)); return link; }
        }
        public void RingAlso(IEnumerable<IPEndPoint> to) { lock (gate) if (call != null) foreach (var t in to) if (call.To.Count < 24 && !call.To.Contains(t)) { call.To.Add(t); call.Next = 0; } }
        public void HangUp() { lock (gate) { call?.Link.End(LinkState.Closed); call = null; } }
        /// <summary>Sends a few empty packets to a guest who is about to call, so that router and firewall on this side let the answer in.</summary>
        public void KnockAt(IEnumerable<IPEndPoint> guest)
        {
            lock (gate) foreach (var to in guest.Take(16)) { double until = Now + 20000; var k = knocks.Find(x => x.To.Equals(to)); if (k != null) k.Until = until; else if (knocks.Count < 64) knocks.Add(new Knock { To = to, Until = until }); }
        }

        /// <summary>Is this a computer at home, in the same network?</summary>
        public static bool IsPrivate(IPAddress a)
        {
            if (IPAddress.IsLoopback(a)) return true; var b = a.GetAddressBytes(); return b.Length == 4 ? b[0] == 10 || b[0] == 172 && (b[1] & 240) == 16 || b[0] == 192 && b[1] == 168 || b[0] == 169 && b[1] == 254 : (b[0] & 254) == 252 || b[0] == 254 && (b[1] & 192) == 128;
        }
    }
}
