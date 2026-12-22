using System;
using System.Linq;
using System.Text;

namespace HearthAndDominion
{
    /// <summary>The code a host gives to a friend: 95 random bits and one letter that finds typing mistakes. Whoever has it can join, nobody else.</summary>
    public sealed class Invite
    {
        const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; const int Length = 20;
        readonly string plain; readonly byte[] key;
        Invite(string plain) { this.plain = plain; key = Seal.Derive(Encoding.ASCII.GetBytes(plain), "invite"); }

        public static Invite New() { var r = Seal.Random(Length - 1); var s = new string(r.Select(b => Letters[b & 31]).ToArray()); return new Invite(s + Check(s)); }
        static char Check(string s) { int n = 7; foreach (char c in s) n = (n * 33 + Letters.IndexOf(c) + 1) % 1021; return Letters[n % 32]; }
        /// <summary>In groups of five, easy to read aloud.</summary>
        public string Code => string.Join("-", Enumerable.Range(0, Length / 5).Select(i => plain.Substring(i * 5, 5)));

        static string Bare(string text) => new((text ?? "").ToUpperInvariant().Where(char.IsLetterOrDigit).Select(c => c is 'O' ? '0' : c is 'I' or 'L' ? '1' : c).ToArray());
        /// <summary>Does this look like a code at all, or rather like an address?</summary>
        public static bool Looks(string text) => Bare(text).Length >= Length - 3 && !(text.Contains('.') || text.Contains(':'));
        /// <summary>Forgives small letters, spaces and missing dashes. False when it is not a code or has a mistake in it.</summary>
        public static bool TryRead(string text, out Invite invite) { var s = Bare(text); invite = s.Length == Length && s.All(c => Letters.IndexOf(c) >= 0) && Check(s.Substring(0, Length - 1)) == s[^1] ? new Invite(s) : null; return invite != null; }

        /// <summary>Opens the door of the host.</summary>
        public byte[] Door => Seal.Derive(key, "door");
        /// <summary>Locks the letters in which both sides tell each other where they are.</summary>
        public byte[] Letter => Seal.Derive(key, "letters");
        /// <summary>The name of the place where these letters are left. It says nothing about the code.</summary>
        public string Place => "hd" + BitConverter.ToString(Seal.Derive(key, "place"), 0, 15).Replace("-", "").ToLowerInvariant();
    }
}
