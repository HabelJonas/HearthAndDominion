using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace HearthAndDominion
{
    /// <summary>A game that somebody hosts in the same network.</summary>
    public sealed class FoundGame { public long Id; public string Name, Note; public IPEndPoint At; public double Seen; public bool Fits; }

    /// <summary>
    /// Finding games in the same network, and finding out how this computer looks from the outside.
    /// Guests ask by broadcast and by the search messages (SSDP) that televisions and printers use as well: most firewalls let those pass. As soon as both computers know each other's address, they write directly.
    /// </summary>
    public sealed partial class NetPort
    {
        static readonly IPAddress Group = IPAddress.Parse("239.255.255.250"); const int Street = 1900; const string Kind = "urn:hearth-and-dominion:game:1";
        Socket street; readonly Dictionary<long, FoundGame> found = new(); readonly long id = new Wire(Seal.Random(8)).Long(); double nextLook, nextShout, nextOutside; bool looking; byte[] sign; readonly byte[] ask = Seal.Random(12); IPEndPoint[] mirrors = Array.Empty<IPEndPoint>(); readonly HashSet<IPEndPoint> outside = new(), doors = new();

        // ---------- the same network ----------
        /// <summary>A host puts up a sign: this text is what others in the network see.</summary>
        public void Announce(string name, string note, int build) { var w = new Wire(); w.Byte('A'); w.Byte(Protocol); w.Int(build); w.Long(id); w.Short(Port); w.Text(name); w.Text(note); lock (gate) { sign = w.ToArray(); OpenStreet(); } }
        /// <summary>A guest looks around for signs.</summary>
        public void LookAround(int build) { lock (gate) { looking = true; this.build = build; OpenStreet(); } }
        int build;
        public List<FoundGame> Found { get { lock (gate) return found.Values.Where(f => Now - f.Seen < 6000).OrderBy(f => f.Name).ThenBy(f => f.Id).ToList(); } }

        void OpenStreet()
        {
            if (street != null) return; try
            {
                var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, ExclusiveAddressUse = false }; s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); s.Bind(new IPEndPoint(IPAddress.Any, Street));
                foreach (var (a, _) in Homes()) try { s.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new MulticastOption(Group, a)); } catch (SocketException) { } street = s;
            }
            catch (Exception) { } // another program keeps it for itself; broadcasts still work
        }

        void Look(double now)
        {
            if (!looking || IsHost || now < nextLook) return; nextLook = now + 1500; var q = new byte[] { (byte)'Q', Protocol }; for (int i = 0; i < 4; i++) Post(q, 2, new IPEndPoint(IPAddress.Broadcast, Usual + i));
            foreach (var (a, mask) in Homes()) { var b = a.GetAddressBytes(); var m = mask.GetAddressBytes(); for (int i = 0; i < 4; i++) b[i] |= (byte)~m[i]; for (int i = 0; i < 4; i++) Post(q, 2, new IPEndPoint(new IPAddress(b), Usual + i)); }
            Shout($"M-SEARCH * HTTP/1.1\r\nHOST: {Group}:{Street}\r\nMAN: \"ssdp:discover\"\r\nMX: 1\r\nST: {Kind}\r\n\r\n"); foreach (var f in found.Values) if (now - f.Seen < 6000) Post(q, 2, f.At);
        }
        /// <summary>To everybody who listens in every network this computer is part of.</summary>
        void Shout(string text)
        {
            var data = Encoding.ASCII.GetBytes(text); foreach (var (a, _) in Homes()) try { four.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, a.GetAddressBytes()); Post(data, data.Length, new IPEndPoint(Group, Street)); } catch (SocketException) { }
        }
        /// <summary>Something was called out in the street: a guest who is looking, or a host with a sign.</summary>
        void Heard(byte[] p, int n, IPEndPoint from)
        {
            if (n > 1500 || !IsPrivate(from.Address)) return; string text = Encoding.ASCII.GetString(p, 0, n); if (!text.Contains(Kind)) return;
            if (IsHost && sign != null && text.StartsWith("M-SEARCH")) { Post(sign, sign.Length, from); if (Now > nextShout) { nextShout = Now + 700; Shout($"NOTIFY * HTTP/1.1\r\nHOST: {Group}:{Street}\r\nCACHE-CONTROL: max-age=5\r\nNT: {Kind}\r\nNTS: ssdp:alive\r\nUSN: {id:x}\r\nSIGN: {Convert.ToBase64String(sign)}\r\n\r\n"); } }
            else if (looking && text.StartsWith("NOTIFY")) foreach (string line in text.Split('\n')) if (line.StartsWith("SIGN: ")) try { var s = Convert.FromBase64String(line.Substring(6).Trim()); Neighbour(s, s.Length, from); } catch (Exception e) when (e is FormatException or System.IO.InvalidDataException) { }
        }
        void Neighbour(byte[] p, int n, IPEndPoint from)
        {
            if (!IsPrivate(from.Address)) return; if (p[0] == 'Q') { if (IsHost && sign != null) Post(sign, sign.Length, from); return; } if (!looking) return;
            var r = new Wire(p, 1, n - 1); int version = r.Byte(), b = r.Int(); long who = r.Long(); int port = r.Short(); var game = new FoundGame { Id = who, Name = r.Text(40), Note = r.Text(80), At = new IPEndPoint(from.Address, port), Seen = Now, Fits = version == Protocol && b == build };
            if (found.TryGetValue(who, out var old)) game.At = old.At; else { if (found.Count >= 50) return; Post(new byte[] { (byte)'Q', Protocol }, 2, game.At); } found[who] = game;
        }

        /// <summary>The addresses of this computer in its own networks, with their masks. The one that leads to the router comes first.</summary>
        internal static List<(IPAddress address, IPAddress mask)> Homes()
        {
            if (homes != null && Now - homesAt < 5000) return homes; var all = new List<(IPAddress, IPAddress, bool)>(); try
            {
                foreach (var card in Cards()) { var ip = card.GetIPProperties(); bool way = false; try { way = ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)); } catch (Exception) { } foreach (var u in ip.UnicastAddresses) if (u.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(u.Address)) all.Add((u.Address, Mask(u), way)); }
            }
            catch (Exception) { }
            homesAt = Now; return homes = all.OrderByDescending(a => a.Item3).Take(8).Select(a => (a.Item1, a.Item2)).ToList();
        }
        static List<(IPAddress address, IPAddress mask)> homes; static double homesAt;
        static IPAddress Mask(UnicastIPAddressInformation u) { try { if (u.IPv4Mask is { } m && !m.Equals(IPAddress.Any)) return m; } catch (Exception) { } return IPAddress.Parse("255.255.255.0"); }
        static IEnumerable<NetworkInterface> Cards() => NetworkInterface.GetAllNetworkInterfaces().Where(c => c.NetworkInterfaceType != NetworkInterfaceType.Loopback && c.OperationalStatus is OperationalStatus.Up or OperationalStatus.Unknown && !new[] { "docker", "br-", "veth", "virbr", "lo" }.Any(n => c.Name.StartsWith(n)));
        internal static IEnumerable<IPAddress> Routers() { try { return Cards().SelectMany(c => { try { return c.GetIPProperties().GatewayAddresses.Select(g => g.Address).ToArray(); } catch (Exception) { return Array.Empty<IPAddress>(); } }).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any)).Distinct().ToArray(); } catch (Exception) { return Array.Empty<IPAddress>(); } }

        // ---------- the internet ----------
        /// <summary>Asks these public servers (STUN) again and again under which address this port is seen from the internet. That also keeps the way through the router open.</summary>
        public void AskOutside(IPEndPoint[] servers) { lock (gate) { mirrors = servers; nextOutside = 0; } }
        void Listen(double now)
        {
            if (mirrors.Length == 0 || now < nextOutside) return; nextOutside = now + (outside.Count > 0 ? 15000 : 700); var w = new Wire(20); w.Raw(new byte[] { 0, 1, 0, 0, 0x21, 0x12, 0xA4, 0x42 }); w.Raw(ask); foreach (var m in mirrors) Post(w.Data, 20, m);
        }
        void Outside(byte[] p, int n)
        {
            if (n < 20 || p[0] != 1 || p[1] != 1 || !Seal.Same(p, 8, ask, 0, 12)) return;
            for (int i = 20; i + 4 <= n;)
            {
                int kind = p[i] << 8 | p[i + 1], size = p[i + 2] << 8 | p[i + 3]; i += 4; if (i + size > n) return;
                if (kind == 0x20 && (size == 8 || size == 20)) { int port = (p[i + 2] << 8 | p[i + 3]) ^ 0x2112; var a = new byte[size - 4]; for (int k = 0; k < a.Length; k++) a[k] = (byte)(p[i + 4 + k] ^ p[4 + k]); var seen = new IPEndPoint(new IPAddress(a), port); if (outside.Count < 8) outside.Add(seen); return; }
                i += (size + 3) / 4 * 4;
            }
        }
        /// <summary>A port that the router opened for us.</summary>
        public void AddOutside(IPEndPoint at) { lock (gate) doors.Add(at); }
        public bool SeenOutside { get { lock (gate) return outside.Count > 0; } }

        /// <summary>Every address under which a friend might reach this port.</summary>
        public List<IPEndPoint> Addresses()
        {
            var all = new List<IPEndPoint>(); lock (gate) { all.AddRange(doors); all.AddRange(outside); } all.AddRange(Homes().Select(h => new IPEndPoint(h.address, Port)));
            if (six != null) try { all.AddRange(Cards().SelectMany(c => c.GetIPProperties().UnicastAddresses).Select(u => u.Address).Where(a => a.AddressFamily == AddressFamily.InterNetworkV6 && (a.GetAddressBytes()[0] & 224) == 32).Take(4).Select(a => new IPEndPoint(a, Port))); } catch (Exception) { }
            return all.Distinct().Take(16).ToList();
        }
    }
}
