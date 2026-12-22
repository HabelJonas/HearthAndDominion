using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;

namespace HearthAndDominion
{
    public enum LinkState { Calling, Open, Closed, Lost, Refused }

    /// <summary>
    /// One connection to another computer. Messages arrive complete, once, and in the order they were sent, although the packets below may get lost or overtake each other.
    /// All work happens on the thread of the NetPort; the game only puts messages in and takes them out.
    /// </summary>
    public sealed class NetLink
    {
        const int ChunkSize = 1100, Head = 13, Ahead = 2048; const double Silence = 10000, Heartbeat = 250;
        sealed class Chunk { public byte[] Data; public double Sent, First; public int Tries; }
        sealed class Bytes { public byte[] Data = new byte[4096]; public int From, To; public int Count => To - From; public void Add(byte[] b, int at, int n) { if (To + n > Data.Length) { int c = Count; var d = c + n > Data.Length ? new byte[Math.Max(c + n, Data.Length * 2)] : Data; Buffer.BlockCopy(Data, From, d, 0, c); Data = d; From = 0; To = c; } Buffer.BlockCopy(b, at, Data, To, n); To += n; } }

        readonly NetPort port; readonly object gate; internal uint Id; Seal mine, theirs;
        readonly Bytes waiting = new(), coming = new(); readonly SortedDictionary<uint, Chunk> flying = new(); readonly Dictionary<uint, byte[]> early = new(); uint nextOut, nextIn, best; ulong number, highest, seenLow, seenHigh; bool any, answer; double heard, spoke, stamped; uint stamp;
        double window = 16, edge = 1e9, eased, trip = 100, sway = 50; readonly List<uint> gone = new(); static readonly byte[] none = new byte[0];
        internal IPEndPoint Remote; internal double Born;

        /// <summary>The largest message that is accepted from the other side. A host keeps this small.</summary>
        public int MaxMessage = 24 << 20;
        public volatile LinkState State = LinkState.Calling;
        /// <summary>Why the other side said no.</summary>
        public string Reason { get; internal set; }
        public readonly ConcurrentQueue<byte[]> Inbox = new();
        /// <summary>This guest knew the invite code. Without it the host has to agree first.</summary>
        public bool Invited { get; internal set; }
        /// <summary>Milliseconds there and back.</summary>
        public int Ping { get; private set; }
        public long BytesIn { get; private set; } public long BytesOut { get; private set; } public int Resent { get; private set; }
        /// <summary>Bytes that have not arrived yet.</summary>
        public int Backlog { get { lock (gate) { int n = waiting.Count; foreach (var c in flying.Values) n += c.Data.Length; return n; } } }
        public bool IsLocal => Remote != null && NetPort.IsPrivate(Remote.Address);

        internal NetLink(NetPort port, object gate, uint id) { this.port = port; this.gate = gate; Id = id; }
        internal void Start(byte[] key, bool host, double now) { mine = new Seal(key, host ? "from the host" : "from the guest"); theirs = new Seal(key, host ? "from the guest" : "from the host"); heard = Born = now; }

        public void Send(Wire message) => Send(message.Data, message.At);
        public void Send(byte[] message, int count)
        {
            var size = new Wire(5); size.Number(count); lock (gate) { if (State is not (LinkState.Open or LinkState.Calling)) return; waiting.Add(size.Data, 0, size.At); waiting.Add(message, 0, count); }
        }
        /// <summary>Says goodbye. What is still on its way may get lost.</summary>
        public void Close() { lock (gate) { if (State == LinkState.Open) for (int i = 0; i < 3; i++) Post(NetPort.Now, true, null); if (State is LinkState.Open or LinkState.Calling) End(LinkState.Closed); } }
        internal void End(LinkState how) { State = how; mine?.Dispose(); theirs?.Dispose(); mine = theirs = null; flying.Clear(); early.Clear(); }

        // ---------- sending ----------
        internal void Tick(double now)
        {
            if (State != LinkState.Open) return; if (now - heard > Silence) { End(LinkState.Lost); return; }
            double patience = Math.Min(1200, Math.Max(45, trip + 4 * sway)); int budget = 48; bool lost = false, late = false;
            foreach (var pair in flying)
            {
                var c = pair.Value; if (budget == 0) break; bool over = pair.Key + 3 <= best && now - c.Sent > trip * 1.15 + 4, old = now - c.Sent > patience * Math.Min(8, Math.Pow(1.5, c.Tries - 1)); if (!over && !old) continue;
                c.Sent = now; c.Tries++; Resent++; lost = true; late |= !over; budget--; Post(now, false, c, pair.Key);
            }
            if (lost && now - eased > trip) { eased = now; window = edge = Math.Max(10, window * (late ? .5 : .75)); }
            while (budget-- > 0 && waiting.Count > 0 && flying.Count < window)
            {
                int n = Math.Min(ChunkSize, waiting.Count); var c = new Chunk { Data = new byte[n], Sent = now, First = now, Tries = 1 }; Buffer.BlockCopy(waiting.Data, waiting.From, c.Data, 0, n); waiting.From += n; if (waiting.Count == 0) waiting.From = waiting.To = 0; flying.Add(nextOut, c); Post(now, false, c, nextOut++);
            }
            if (answer || now - spoke > Heartbeat) Post(now, false, null);
        }

        readonly byte[] packet = new byte[ChunkSize + 128];
        void Post(double now, bool bye, Chunk c, uint name = 0)
        {
            if (mine == null || Remote == null) return; var w = new Wire(packet, 0, packet.Length); w.Byte('D'); w.Int((int)Id); w.Long((long)++number); w.Byte((bye ? 1 : 0) | (c != null ? 2 : 0)); w.Int((int)(uint)now); w.Int((int)stamp); w.Short((int)Math.Min(65535, stamped > 0 ? now - stamped : 65535));
            ulong have = 0; for (int i = 0; i < 64; i++) if (early.ContainsKey(nextIn + 1 + (uint)i)) have |= 1ul << i; w.Int((int)nextIn); w.Long((long)have); if (c != null) { w.Int((int)name); w.Raw(c.Data); }
            int length = mine.Close(packet, Head, w.At - Head, number); spoke = now; answer = false; BytesOut += length; port.Post(packet, length, Remote);
        }

        // ---------- receiving ----------
        /// <summary>False when the packet is not from the other side of this link.</summary>
        internal bool Receive(byte[] p, int length, IPEndPoint from, double now)
        {
            if (theirs == null || length < Head + Seal.Tag) return false; var w = new Wire(p, 5, 8); ulong n = (ulong)w.Long(); if (!New(n)) return true; if (!theirs.Open(p, Head, length, n)) return false; Note(n);
            if (n == highest || Remote == null) Remote = from; // the address may change on the way, for example when a router restarts
            heard = now; BytesIn += length; if (State == LinkState.Calling) State = LinkState.Open; w = new Wire(p, Head, length - Head - Seal.Tag); int kind = w.Byte(); uint sent = (uint)w.Int(), echo = (uint)w.Int(); int held = w.Short(); uint next = (uint)w.Int(); ulong have = (ulong)w.Long();
            if ((kind & 1) != 0) { End(LinkState.Closed); return true; } if (n == highest) { stamp = sent; stamped = now; } if (held < 65535) Measure((uint)now - echo - held); Arrived(next, have, now);
            if ((kind & 2) != 0) { uint name = (uint)w.Int(); answer = true; if (name - nextIn < Ahead && !early.ContainsKey(name)) early[name] = w.Raw(w.Left); while (early.TryGetValue(nextIn, out var data)) { early.Remove(nextIn++); coming.Add(data, 0, data.Length); } Unpack(); }
            return true;
        }
        void Unpack()
        {
            while (coming.Count > 0)
            {
                int at = coming.From, shift = 0; uint size = 0; while (true) { if (at == coming.To) return; byte b = coming.Data[at++]; size |= (uint)(b & 127) << shift; if (b < 128) break; shift += 7; if (shift > 28) throw new InvalidDataException("bad length"); }
                if (size > MaxMessage) throw new InvalidDataException("message too large"); if (coming.To - at < size) return; var m = new byte[size]; Buffer.BlockCopy(coming.Data, at, m, 0, (int)size); coming.From = at + (int)size; if (coming.Count == 0) coming.From = coming.To = 0; Inbox.Enqueue(m);
            }
        }
        void Measure(double ms) { if (ms is < 0 or > 20000) return; if (!any) { any = true; trip = ms; sway = ms / 2; } else { sway += (Math.Abs(ms - trip) - sway) * .2; trip += (ms - trip) * .12; } Ping = (int)Math.Round(trip); }
        void Arrived(uint next, ulong have, double now)
        {
            gone.Clear(); foreach (uint k in flying.Keys) if (k < next || k > next && k - next - 1 < 64 && (have >> (int)(k - next - 1) & 1) != 0) gone.Add(k); else if (k > next + 64) break;
            foreach (uint k in gone) { flying.Remove(k); if (k > best) best = k; window = Math.Min(600, window < edge ? window + 1 : window + 1 / window); }
        }

        // every packet counts only once, even when somebody sends a copy of it later
        bool New(ulong n) { if (n > highest) return true; ulong d = highest - n; return d < 64 ? (seenLow >> (int)d & 1) == 0 : d < 128 && (seenHigh >> (int)(d - 64) & 1) == 0; }
        void Note(ulong n)
        {
            if (n > highest) { ulong d = n - highest; highest = n; if (d >= 128) seenLow = seenHigh = 0; else if (d >= 64) { seenHigh = d == 64 ? seenLow : seenLow << (int)(d - 64); seenLow = 0; } else { seenHigh = seenHigh << (int)d | seenLow >> (int)(64 - d); seenLow <<= (int)d; } seenLow |= 1; }
            else { ulong d = highest - n; if (d < 64) seenLow |= 1ul << (int)d; else seenHigh |= 1ul << (int)(d - 64); }
        }
    }
}
