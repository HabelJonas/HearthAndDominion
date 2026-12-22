using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text;
using UnityEngine;
using Form = HearthAndDominion.SavedType.Form;

namespace HearthAndDominion
{
    /// <summary>Reads what a SaveWriter wrote. Fields the game does not know any more are skipped, and new ones keep the value they have.</summary>
    sealed class SaveReader
    {
        readonly BinaryReader from; readonly Stream stream; readonly string[] words; readonly Dictionary<int, object> numbers = new(); readonly Dictionary<(Type, string), object> names = new(); readonly Game game; int actors;
        public SaveReader(byte[] data, Game game)
        {
            this.game = game; from = new BinaryReader(stream = new MemoryStream(data), Encoding.UTF8); words = new string[Fits(from.ReadInt32())]; for (int i = 0; i < words.Length; i++) words[i] = from.ReadString();
        }

        /// <summary>No list can have more entries than there is data left.</summary>
        int Fits(int n) => n >= 0 && n <= stream.Length - stream.Position ? n : throw new InvalidDataException("bad count");

        /// <summary>The same things in the same order as when the game was saved.</summary>
        public void Introduce(object actor) => numbers[++actors * 2] = actor;
        public T Get<T>() => (T)Get(typeof(T), null);
        int Number() { int n = 0, shift = 0; while (true) { byte b = from.ReadByte(); n |= (b & 127) << shift; if (b < 128) return n; shift += 7; if (shift > 28) throw new InvalidDataException("bad number"); } }
        string Word() { int i = Number(); return i == 0 ? null : words[i - 1]; }

        public void Rows(Type type, IReadOnlyList<object> rows)
        {
            var slots = SavedType.Of(type); for (int left = Number(); left > 0; left--)
            {
                string key = Word(); int length = from.ReadInt32(); long end = stream.Position + length; int k = Array.FindIndex(slots, s => s.Key == key); if (k >= 0) { var s = slots[k]; bool refill = SavedType.FormOf(s.Type) is Form.List or Form.Set or Form.Map; foreach (var row in rows) s.Field.SetValue(row, Get(s.Type, refill ? s.Field.GetValue(row) : null)); }
                if (k >= 0 && stream.Position != end) throw new InvalidDataException($"{type.Name}{key} has the wrong length"); stream.Position = end;
            }
        }

        /// <param name="now">What is there already. Lists and sets are filled again instead of being replaced.</param>
        object Get(Type t, object now)
        {
            switch (SavedType.FormOf(t))
            {
                case Form.Bool: return from.ReadBoolean(); case Form.Byte: return from.ReadByte(); case Form.Int: return from.ReadInt32(); case Form.Long: return from.ReadInt64(); case Form.Float: return from.ReadSingle(); case Form.Double: return from.ReadDouble(); case Form.Text: return Word();
                case Form.Enum: { var word = Word(); if (!names.TryGetValue((t, word), out var v)) names[(t, word)] = v = Enum.TryParse(t, word, out var known) ? known : throw new InvalidDataException($"{t.Name} {word} is unknown"); return v; }
                case Form.Vector2: return new Vector2(from.ReadSingle(), from.ReadSingle()); case Form.Vector3: return new Vector3(from.ReadSingle(), from.ReadSingle(), from.ReadSingle()); case Form.Turn: return new Quaternion(from.ReadSingle(), from.ReadSingle(), from.ReadSingle(), from.ReadSingle());
                case Form.Maybe: return from.ReadBoolean() ? Get(Nullable.GetUnderlyingType(t), null) : null;
                case Form.Array:
                    {
                        int n = Number() - 1; if (n < 0) return null; var item = t.GetElementType(); if (item == typeof(byte)) return from.ReadBytes(Fits(n)); if (item == typeof(float)) { var floats = new float[Fits(n * 4) / 4]; Buffer.BlockCopy(from.ReadBytes(n * 4), 0, floats, 0, n * 4); return floats; }
                        var read = Many(item, n); var a = Array.CreateInstance(item, n); for (int i = 0; i < n; i++) a.SetValue(read[i], i); return a;
                    }
                case Form.List: { int n = Number() - 1; if (n < 0) return null; var list = (IList)(now ?? Activator.CreateInstance(t)); list.Clear(); foreach (var v in Many(t.GetGenericArguments()[0], n)) list.Add(v); return list; }
                case Form.Set:
                    {
                        int n = Number() - 1; if (n < 0) return null; var set = now ?? Activator.CreateInstance(t); t.GetMethod("Clear").Invoke(set, null); var add = t.GetMethod("Add"); foreach (var v in Many(t.GetGenericArguments()[0], n)) if (v != null) add.Invoke(set, new[] { v }); return set;
                    }
                case Form.Map:
                    {
                        int n = Number() - 1; if (n < 0) return null; var sides = t.GetGenericArguments(); var map = (IDictionary)(now ?? Activator.CreateInstance(t)); map.Clear(); var keys = Many(sides[0], n); var values = Many(sides[1], Number() - 1); for (int i = 0; i < n; i++) if (keys[i] != null) map[keys[i]] = values[i]; return map;
                    }
                case Form.Struct: { var v = Activator.CreateInstance(t); Rows(t, new[] { v }); return v; }
                case Form.Reference: return Refer(t);
                default: throw new InvalidOperationException($"{t} cannot be loaded");
            }
        }

        object[] Many(Type t, int n)
        {
            if (n < 0 || n > stream.Length) throw new InvalidDataException("bad count"); var list = new object[n]; if (SavedType.FormOf(t) != Form.Struct) { for (int i = 0; i < n; i++) list[i] = Get(t, null); return list; }
            for (int i = 0; i < n; i++) list[i] = Activator.CreateInstance(t); Rows(t, list); return list;
        }

        object Refer(Type t)
        {
            int n = Number(); if (n == 0) return null; if (!from.ReadBoolean()) return numbers.TryGetValue(n, out var known) && t.IsInstanceOfType(known) ? known : null;
            var made = FormatterServices.GetUninitializedObject(t); foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) if (f.FieldType == typeof(Game)) f.SetValue(made, game); numbers[n] = made; Rows(t, new[] { made }); return made;
        }
    }
}
