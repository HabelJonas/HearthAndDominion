using System;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace HearthAndDominion
{
    /// <summary>
    /// Locks packets, so that nobody on the way can read or change them: AES in counter mode, and an HMAC-SHA256 over everything. Every packet of one key needs its own number.
    /// </summary>
    sealed class Seal : IDisposable
    {
        public const int Tag = 16; readonly Aes aes; readonly ICryptoTransform cipher; readonly HMACSHA256 mac; readonly byte[] block = new byte[16]; byte[] pad = new byte[1536];
        public Seal(byte[] key, string use)
        {
            aes = Aes.Create(); aes.Mode = CipherMode.ECB; aes.Padding = PaddingMode.None; aes.Key = Derive(key, use + ", cipher"); cipher = aes.CreateEncryptor(); mac = new HMACSHA256(Derive(key, use + ", mark"));
        }
        public void Dispose() { cipher.Dispose(); aes.Dispose(); mac.Dispose(); }

        /// <summary>Packet = head (readable), then the content, then the mark. Returns the length of all.</summary>
        public int Close(byte[] packet, int head, int count, ulong number)
        {
            Mix(packet, head, count, number); var h = mac.ComputeHash(packet, 0, head + count); Buffer.BlockCopy(h, 0, packet, head + count, Tag); return head + count + Tag;
        }
        /// <summary>False when the packet does not come from the owner of the key. The content stands at head afterwards.</summary>
        public bool Open(byte[] packet, int head, int length, ulong number)
        {
            int count = length - head - Tag; if (count < 0) return false; var h = mac.ComputeHash(packet, 0, head + count); if (!Same(h, 0, packet, head + count, Tag)) return false; Mix(packet, head, count, number); return true;
        }
        void Mix(byte[] data, int at, int count, ulong number)
        {
            int whole = (count + 15) / 16 * 16; if (pad.Length < whole) pad = new byte[whole]; for (int i = 0; i < 8; i++) block[i] = (byte)(number >> 8 * i);
            for (int i = 0; i < whole; i += 16) { int n = i / 16; for (int k = 0; k < 4; k++) block[12 + k] = (byte)(n >> 8 * k); cipher.TransformBlock(block, 0, 16, pad, i); } for (int i = 0; i < count; i++) data[at + i] ^= pad[i];
        }

        // ---------- keys ----------
        public static byte[] Derive(byte[] key, string use) { using var h = new HMACSHA256(key); return h.ComputeHash(Encoding.ASCII.GetBytes("Hearth and Dominion 1: " + use)); }
        public static byte[] Mark(byte[] key, byte[] data, int count) { using var h = new HMACSHA256(key); return h.ComputeHash(data, 0, count); }
        /// <summary>Takes the same time no matter where the difference is.</summary>
        public static bool Same(byte[] a, int from, byte[] b, int at, int count) { int wrong = 0; for (int i = 0; i < count; i++) wrong |= a[from + i] ^ b[at + i]; return wrong == 0; }
        public static byte[] Random(int count) { var r = new byte[count]; using var dice = RandomNumberGenerator.Create(); dice.GetBytes(r); return r; }
    }

    /// <summary>Diffie-Hellman over the 2048 bit group of RFC 3526: both sides find the same secret, and whoever listens does not.</summary>
    sealed class KeyPair
    {
        public const int Size = 256;
        static readonly BigInteger P = BigInteger.Parse("0" + "FFFFFFFFFFFFFFFFC90FDAA22168C234C4C6628B80DC1CD129024E088A67CC74020BBEA63B139B22514A08798E3404DDEF9519B3CD3A431B302B0A6DF25F14374FE1356D6D51C245E485B576625E7EC6F44C42E9A637ED6B0BFF5CB6F406B7EDEE386BFB5A899FA5AE9F24117C4B1FE649286651ECE45B3DC2007CB8A163BF0598DA48361C55D39A69163FA8FD24CF5F83655D23DCA3AD961C62F356208552BB9ED529077096966D670C354E4ABC9804F1746C08CA18217C32905E462E36CE3BE39E772C180E86039B2783A2EC07A28FB5C55DF06F4C52C9DE2BCBF6955817183995497CEA956AE515D2261898FA051015728E5A8AACAA68FFFFFFFFFFFFFFFF", NumberStyles.HexNumber);
        readonly BigInteger secret; public readonly byte[] Public;
        public KeyPair() { secret = Of(Seal.Random(32)); Public = Bytes(BigInteger.ModPow(2, secret, P)); }
        static BigInteger Of(byte[] little) { var b = new byte[little.Length + 1]; Buffer.BlockCopy(little, 0, b, 0, little.Length); return new BigInteger(b); }
        static byte[] Bytes(BigInteger n) { var all = new byte[Size]; var b = n.ToByteArray(); Buffer.BlockCopy(b, 0, all, 0, Math.Min(b.Length, Size)); return all; }
        /// <summary>The common secret, or null when the other number is one of the few that would give it away.</summary>
        public byte[] With(byte[] other) { var y = Of(other); return y <= 1 || y >= P - 1 ? null : Bytes(BigInteger.ModPow(y, secret, P)); }
    }
}
