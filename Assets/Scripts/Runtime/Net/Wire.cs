using System;
using System.IO;
using System.Text;

namespace HearthAndDominion
{
    /// <summary>A growing row of bytes to write to or to read from. Reading past the end, or anything that makes no sense, throws InvalidDataException, so data from the other side can never do harm here.</summary>
    public sealed class Wire
    {
        public byte[] Data; public int At, End;
        public Wire(int room = 256) => Data = new byte[room];
        public Wire(byte[] data) { Data = data; End = data.Length; }
        public Wire(byte[] data, int from, int count) { Data = data; At = from; End = from + count; }
        public int Left => End - At;
        public void Clear() => At = End = 0;
        public byte[] ToArray() { var all = new byte[At]; Buffer.BlockCopy(Data, 0, all, 0, At); return all; }
        static Exception Bad(string what) => new InvalidDataException(what);

        void Room(int n) { if (At + n > Data.Length) Array.Resize(ref Data, Math.Max(At + n, Data.Length * 2)); }
        int Take(int n) { if (n < 0 || n > End - At) throw Bad("message too short"); int at = At; At += n; return at; }

        // ---------- writing ----------
        public void Byte(int v) { Room(1); Data[At++] = (byte)v; }
        public void Bool(bool v) => Byte(v ? 1 : 0);
        /// <summary>Small numbers take one byte, larger ones up to five.</summary>
        public void Number(uint v) { Room(5); while (v > 127) { Data[At++] = (byte)(v | 128); v >>= 7; } Data[At++] = (byte)v; }
        public void Number(int v) => Number((uint)v);
        /// <summary>For numbers that can be negative.</summary>
        public void Signed(int v) => Number((uint)((v << 1) ^ (v >> 31)));
        public void Short(int v) { Room(2); Data[At++] = (byte)v; Data[At++] = (byte)(v >> 8); }
        public void Int(int v) { Room(4); for (int i = 0; i < 4; i++) Data[At++] = (byte)(v >> 8 * i); }
        public void Long(long v) { Room(8); for (int i = 0; i < 8; i++) Data[At++] = (byte)(v >> 8 * i); }
        public void Float(float v) => Int(BitConverter.SingleToInt32Bits(v));
        public void Raw(byte[] v, int from, int count) { Room(count); Buffer.BlockCopy(v, from, Data, At, count); At += count; }
        public void Raw(byte[] v) => Raw(v, 0, v.Length);
        public void Bytes(byte[] v) { Number(v.Length); Raw(v); }
        public void Text(string s) => Bytes(Encoding.UTF8.GetBytes(s ?? ""));

        // ---------- reading ----------
        public byte Byte() => Data[Take(1)];
        public bool Bool() => Byte() != 0;
        public uint Number() { uint n = 0; for (int shift = 0; shift < 35; shift += 7) { byte b = Byte(); n |= (uint)(b & 127) << shift; if (b < 128) return n; } throw Bad("bad number"); }
        /// <summary>A count or an index that must not be larger than this.</summary>
        public int Number(int most, string what) { uint n = Number(); return n <= most ? (int)n : throw Bad($"too many: {what}"); }
        public int Signed() { uint n = Number(); return (int)(n >> 1) ^ -(int)(n & 1); }
        public int Short() { int a = Take(2); return Data[a] | Data[a + 1] << 8; }
        public int Int() { int a = Take(4); return Data[a] | Data[a + 1] << 8 | Data[a + 2] << 16 | Data[a + 3] << 24; }
        public long Long() { uint low = (uint)Int(); return (long)Int() << 32 | low; }
        public float Float() => BitConverter.Int32BitsToSingle(Int());
        public byte[] Raw(int count) { int a = Take(count); var v = new byte[count]; Buffer.BlockCopy(Data, a, v, 0, count); return v; }
        public byte[] Bytes(int most) => Raw(Number(most, "bytes"));
        public string Text(int most) => Encoding.UTF8.GetString(Bytes(most * 4)) is { } s && s.Length <= most ? s : throw Bad("text too long");
    }
}
