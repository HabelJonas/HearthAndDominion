using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace HearthAndDominion
{
    /// <summary>
    /// Asks the router at home to let packets for the port of the game in, the way consoles do it (NAT-PMP or UPnP). Many routers do not allow it; then the knocking of both sides has to be enough.
    /// Only this one port is opened, only while the game is hosted, and it is closed again afterwards.
    /// </summary>
    public sealed class RouterDoor : IDisposable
    {
        const int Lease = 3600; readonly NetPort port; readonly ManualResetEvent end = new(false); readonly Thread thread; string control, service; IPAddress router, home;
        public bool Open { get; private set; }
        public RouterDoor(NetPort port) { this.port = port; thread = new Thread(() => { try { Run(); } catch (Exception) { } }) { IsBackground = true, Name = "Router" }; thread.Start(); }
        /// <summary>Closes the door again. Waits a moment, so that it also works when the game is quit.</summary>
        public void Dispose() { end.Set(); thread.Join(1500); }

        void Run()
        {
            home = NetPort.Homes().Select(h => h.address).FirstOrDefault(NetPort.IsPrivate); if (home == null) return; var routers = NetPort.Routers().Where(NetPort.IsPrivate).ToArray();
            while (true)
            {
                var at = Ask(routers, Lease) ?? Upnp(); if (at != null) { Open = true; port.AddOutside(at); } if (end.WaitOne(at == null ? 600000 : Lease * 500)) break;
            }
            if (!Open) return; if (control != null) try { Soap("DeletePortMapping", $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{port.Port}</NewExternalPort><NewProtocol>UDP</NewProtocol>"); } catch (Exception) { } else if (router != null) Ask(new[] { router }, 0);
        }

        // ---------- NAT-PMP: two tiny questions ----------
        IPEndPoint Ask(IPAddress[] routers, int seconds)
        {
            foreach (var r in routers) try
            {
                using var s = new UdpClient(AddressFamily.InterNetwork); s.Client.ReceiveTimeout = 300; s.Connect(r, 5351); var a = Say(new byte[] { 0, 0 }, 12); if (a == null) continue; var outside = new IPAddress(new[] { a[8], a[9], a[10], a[11] });
                byte H(int v) => (byte)(v >> 8); var m = Say(new byte[] { 0, 1, 0, 0, H(port.Port), (byte)port.Port, H(seconds > 0 ? port.Port : 0), (byte)(seconds > 0 ? port.Port : 0), 0, 0, H(seconds), (byte)seconds }, 16); if (m == null || seconds == 0) continue; router = r; int given = m[10] << 8 | m[11]; if (given > 0 && Public(outside)) return new IPEndPoint(outside, given);
                byte[] Say(byte[] q, int size) { for (int i = 0; i < 3; i++) try { s.Send(q, q.Length); IPEndPoint from = null; var p = s.Receive(ref from); if (p.Length >= size && p[1] == q[1] + 128 && p[2] == 0 && p[3] == 0) return p; } catch (SocketException) { } return null; }
            }
            catch (SocketException) { }
            return null;
        }
        /// <summary>Some providers put another router in front of the one at home. Then an open door here does not help.</summary>
        static bool Public(IPAddress a) { var b = a.GetAddressBytes(); return !NetPort.IsPrivate(a) && b[0] != 0 && !(b[0] == 100 && (b[1] & 192) == 64); }

        // ---------- UPnP: search the router, read what it can do, ask it ----------
        IPEndPoint Upnp()
        {
            if (control == null && !Search()) return null; string Map(int seconds) => Soap("AddPortMapping", $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{port.Port}</NewExternalPort><NewProtocol>UDP</NewProtocol><NewInternalPort>{port.Port}</NewInternalPort><NewInternalClient>{home}</NewInternalClient><NewEnabled>1</NewEnabled><NewPortMappingDescription>Game</NewPortMappingDescription><NewLeaseDuration>{seconds}</NewLeaseDuration>");
            if (Map(Lease) == null && Map(0) == null) return null; var ip = Regex.Match(Soap("GetExternalIPAddress", "") ?? "", "<NewExternalIPAddress>([0-9.]+)<"); return ip.Success && IPAddress.TryParse(ip.Groups[1].Value, out var a) && Public(a) ? new IPEndPoint(a, port.Port) : null;
        }
        bool Search()
        {
            using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ReceiveTimeout = 400 }; s.Bind(new IPEndPoint(home, 0)); var buffer = new byte[2048]; var routers = NetPort.Routers().ToArray();
            for (int round = 0; round < 3; round++)
            {
                foreach (string kind in new[] { "urn:schemas-upnp-org:device:InternetGatewayDevice:1", "urn:schemas-upnp-org:service:WANIPConnection:1" }) { var q = Encoding.ASCII.GetBytes($"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 1\r\nST: {kind}\r\n\r\n"); foreach (var to in routers.Append(IPAddress.Parse("239.255.255.250"))) try { s.SendTo(q, new IPEndPoint(to, 1900)); } catch (SocketException) { } }
                for (double until = NetPort.Now + 1200; NetPort.Now < until;)
                {
                    if (end.WaitOne(0)) return false; EndPoint from = new IPEndPoint(IPAddress.Any, 0); int n; try { n = s.ReceiveFrom(buffer, ref from); } catch (SocketException) { continue; } var where = Regex.Match(Encoding.ASCII.GetString(buffer, 0, n), "(?im)^LOCATION:\\s*(http://\\S+)");
                    if (where.Success && Uri.TryCreate(where.Groups[1].Value, UriKind.Absolute, out var url) && IPAddress.TryParse(url.Host, out var a) && a.Equals(((IPEndPoint)from).Address) && NetPort.IsPrivate(a) && Describe(url)) return true;
                }
            }
            return false;
        }
        bool Describe(Uri url)
        {
            string text = Get((HttpWebRequest)WebRequest.Create(url)); if (text == null) return false; foreach (Match m in Regex.Matches(text, "<service>.*?</service>", RegexOptions.Singleline))
            {
                var kind = Regex.Match(m.Value, "<serviceType>\\s*(urn:schemas-upnp-org:service:WAN(?:IP|PPP)Connection:\\d)\\s*<"); var path = Regex.Match(m.Value, "<controlURL>\\s*(\\S+?)\\s*<"); if (!kind.Success || !path.Success || !Uri.TryCreate(url, path.Groups[1].Value, out var full) || full.Host != url.Host) continue; service = kind.Groups[1].Value; control = full.ToString(); return true;
            }
            return false;
        }
        string Soap(string action, string content)
        {
            var body = Encoding.UTF8.GetBytes($"<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:{action} xmlns:u=\"{service}\">{content}</u:{action}></s:Body></s:Envelope>");
            var r = (HttpWebRequest)WebRequest.Create(control); r.Method = "POST"; r.ContentType = "text/xml; charset=\"utf-8\""; r.Headers["SOAPAction"] = $"\"{service}#{action}\""; r.ContentLength = body.Length; r.Timeout = r.ReadWriteTimeout = 3000; r.ServicePoint.Expect100Continue = false; try { using (var s = r.GetRequestStream()) s.Write(body, 0, body.Length); } catch (WebException) { return null; } return Get(r);
        }
        static string Get(HttpWebRequest r)
        {
            r.Timeout = r.ReadWriteTimeout = 3000; r.AllowAutoRedirect = false; r.Proxy = null; try { using var a = r.GetResponse(); using var s = a.GetResponseStream(); var all = new MemoryStream(); var b = new byte[4096]; int n; while ((n = s.Read(b, 0, b.Length)) > 0 && all.Length < 300000) all.Write(b, 0, n); return Encoding.UTF8.GetString(all.ToArray()); } catch (Exception e) when (e is WebException or IOException) { return null; }
        }
    }
}
