using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using Form = HearthAndDominion.SavedType.Form;

namespace HearthAndDominion
{
    /// <summary>
    /// Writes objects field by field. Every field carries its name and length, so a later version of the game can add and drop fields and still read old files.
    /// Things of the world are written as numbers, handed out by Introduce; other objects are written where they are met first.
    /// </summary>
    sealed class SaveWriter
    {
        sealed class Same : IEqualityComparer<object> { bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b); public int GetHashCode(object o) => RuntimeHelpers.GetHashCode(o); }
        readonly MemoryStream stream = new(); readonly BinaryWriter to; readonly Dictionary<string, int> words = new(); readonly Dictionary<object, int> numbers = new(new Same()); readonly Dictionary<object, string> names = new(); int actors, others;
        public SaveWriter() => to = new BinaryWriter(stream, Encoding.UTF8);

        /// <summary>The words first, then everything that uses them.</summary>
        public byte[] ToArray()
        {
            using var all = new MemoryStream(); using var w = new BinaryWriter(all, Encoding.UTF8); w.Write(words.Count); foreach (var word in words.Keys) w.Write(word); w.Write(stream.GetBuffer(), 0, (int)stream.Length); w.Flush(); return all.ToArray();
        }

        public void Introduce(object actor) => numbers.Add(actor, ++actors * 2);
        public void Put<T>(T value) => Put(typeof(T), value);
        void Number(int n) { uint u = (uint)n; while (u > 127) { to.Write((byte)(u | 128)); u >>= 7; } to.Write((byte)u); }
        void Word(string s) { if (s == null) { Number(0); return; } if (!words.TryGetValue(s, out int i)) words[s] = i = words.Count; Number(i + 1); }
        static bool Gone(object o) => o is null || o is UnityEngine.Object u && !u;

        /// <summary>All fields of several objects of one type, one field after the other.</summary>
        public void Rows(Type type, IReadOnlyList<object> rows)
        {
            var slots = SavedType.Of(type); Number(slots.Length); foreach (var s in slots)
            {
                Word(s.Key); long start = stream.Position; to.Write(0); foreach (var row in rows) Put(s.Type, s.Field.GetValue(row)); long end = stream.Position; stream.Position = start; to.Write((int)(end - start - 4)); stream.Position = end;
            }
        }

        void Put(Type t, object v)
        {
            switch (SavedType.FormOf(t))
            {
                case Form.Bool: to.Write((bool)v); break; case Form.Byte: to.Write((byte)v); break; case Form.Int: to.Write((int)v); break; case Form.Long: to.Write((long)v); break; case Form.Float: to.Write((float)v); break; case Form.Double: to.Write((double)v); break; case Form.Text: Word((string)v); break;
                case Form.Enum: if (!names.TryGetValue(v, out var name)) names[v] = name = v.ToString(); Word(name); break;
                case Form.Vector2: { var p = (Vector2)v; to.Write(p.x); to.Write(p.y); break; }
                case Form.Vector3: { var p = (Vector3)v; to.Write(p.x); to.Write(p.y); to.Write(p.z); break; }
                case Form.Turn: { var q = (Quaternion)v; to.Write(q.x); to.Write(q.y); to.Write(q.z); to.Write(q.w); break; }
                case Form.Maybe: to.Write(v != null); if (v != null) Put(Nullable.GetUnderlyingType(t), v); break;
                case Form.Array: if (v == null) Number(0); else if (v is byte[] bytes) { Number(bytes.Length + 1); to.Write(bytes); } else if (v is float[] floats) { Number(floats.Length + 1); var raw = new byte[floats.Length * 4]; Buffer.BlockCopy(floats, 0, raw, 0, raw.Length); to.Write(raw); } else Many(t.GetElementType(), (IEnumerable)v); break;
                case Form.List or Form.Set: if (v == null) Number(0); else Many(t.GetGenericArguments()[0], (IEnumerable)v); break;
                case Form.Map:
                    if (v == null) { Number(0); break; } var sides = t.GetGenericArguments(); var keys = new List<object>(); var values = new List<object>(); foreach (DictionaryEntry e in (IDictionary)v) if (!Gone(e.Key)) { keys.Add(e.Key); values.Add(e.Value); } Many(sides[0], keys); Many(sides[1], values); break;
                case Form.Struct: Rows(t, new[] { v }); break;
                case Form.Reference: Refer(v); break;
                default: throw new InvalidOperationException($"{t} cannot be saved");
            }
        }

        void Many(Type t, IEnumerable items)
        {
            var list = items.Cast<object>().ToList(); Number(list.Count + 1); if (SavedType.FormOf(t) == Form.Struct) Rows(t, list); else foreach (var v in list) Put(t, v);
        }

        /// <summary>Zero for nothing; otherwise a number and, the first time, the object itself.</summary>
        void Refer(object v)
        {
            if (Gone(v)) { Number(0); return; } if (numbers.TryGetValue(v, out int n)) { Number(n); to.Write(false); return; } if (SavedType.IsActor(v.GetType())) { Number(0); return; } // it has already left the world
            numbers.Add(v, n = ++others * 2 + 1); Number(n); to.Write(true); Rows(v.GetType(), new[] { v });
        }
    }
}
