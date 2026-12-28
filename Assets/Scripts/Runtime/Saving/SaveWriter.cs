using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using Form = HearthAndDominion.SavedType.Form;
using NodePart = HearthAndDominion.Game.NodePart;

namespace HearthAndDominion
{
    /// <summary>
    /// Writes objects field by field. Every field carries its name and length, so a later version of the game can add and drop fields and still read old files.
    /// Things of the world are written as numbers, handed out by Introduce; other objects are written where they are met first.
    /// </summary>
    sealed class SaveWriter
    {
        sealed class Same : IEqualityComparer<object> { bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b); public int GetHashCode(object o) => RuntimeHelpers.GetHashCode(o); }
        readonly MemoryStream stream = new(); readonly BinaryWriter to; readonly Dictionary<string, int> words = new(); readonly Dictionary<object, int> numbers = new(new Same()); readonly Dictionary<Type, Dictionary<object, string>> names = new(); readonly Dictionary<SavedType.Slot, int> keys = new(); int actors, others;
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
            var slots = SavedType.Of(type); Number(slots.Length); foreach (var s in slots) { long start = Open(s); for (int i = 0; i < rows.Count; i++) Put(s.Type, s.Form, s.Field.GetValue(rows[i])); Close(start); }
        }
        /// <summary>The same for a single object: there are tens of thousands of trees, and each holds one.</summary>
        void Row(Type type, object row) { var slots = SavedType.Of(type); Number(slots.Length); foreach (var s in slots) { long start = Open(s); Put(s.Type, s.Form, s.Field.GetValue(row)); Close(start); } }
        long Open(SavedType.Slot s) { if (!keys.TryGetValue(s, out int word)) { if (!words.TryGetValue(s.Key, out word)) words[s.Key] = word = words.Count; keys[s] = word; } Number(word + 1); long start = stream.Position; to.Write(0); return start; }
        void Close(long start) { long end = stream.Position; stream.Position = start; to.Write((int)(end - start - 4)); stream.Position = end; }

        void Put(Type t, object v) => Put(t, SavedType.FormOf(t), v);
        void Put(Type t, Form form, object v)
        {
            switch (form)
            {
                case Form.Bool: to.Write((bool)v); break; case Form.Byte: to.Write((byte)v); break; case Form.Int: to.Write((int)v); break; case Form.Long: to.Write((long)v); break; case Form.Float: to.Write((float)v); break; case Form.Double: to.Write((double)v); break; case Form.Text: Word((string)v); break;
                case Form.Enum: Word(NameOf(t, v)); break;
                case Form.Vector2: { var p = (Vector2)v; to.Write(p.x); to.Write(p.y); break; }
                case Form.Vector3: { var p = (Vector3)v; to.Write(p.x); to.Write(p.y); to.Write(p.z); break; }
                case Form.Turn: { var q = (Quaternion)v; to.Write(q.x); to.Write(q.y); to.Write(q.z); to.Write(q.w); break; }
                case Form.Maybe: to.Write(v != null); if (v != null) Put(Nullable.GetUnderlyingType(t), v); break;
                case Form.Array: if (v == null) Number(0); else if (v is byte[] bytes) { Number(bytes.Length + 1); to.Write(bytes); } else if (v is float[] floats) { Number(floats.Length + 1); var raw = new byte[floats.Length * 4]; Buffer.BlockCopy(floats, 0, raw, 0, raw.Length); to.Write(raw); } else Many(t.GetElementType(), (IEnumerable)v); break;
                case Form.List or Form.Set: if (v == null) Number(0); else Many(t.GetGenericArguments()[0], (IEnumerable)v); break;
                case Form.Map:
                    if (v == null) { Number(0); break; } var sides = t.GetGenericArguments(); var keys = new List<object>(); var values = new List<object>(); foreach (DictionaryEntry e in (IDictionary)v) if (!Gone(e.Key)) { keys.Add(e.Key); values.Add(e.Value); } Many(sides[0], keys); Many(sides[1], values); break;
                case Form.Struct: Row(t, v); break;
                case Form.Reference: Refer(v); break;
                default: throw new InvalidOperationException($"{t} cannot be saved");
            }
        }

        string NameOf(Type t, object v) { if (!names.TryGetValue(t, out var known)) names[t] = known = new(); if (!known.TryGetValue(v, out var name)) known[v] = name = v.ToString(); return name; }

        /// <summary>Of these there are tens of thousands, so their fields are read directly. The file looks the same as without this.</summary>
        bool Quick(SavedType.Slot s, IEnumerable items)
        {
            switch (items)
            {
                case List<DecorSpawn> decor:
                    switch (s.Field.Name) { case "Model": foreach (var d in decor) Word(d.Model); return true; case "Position": foreach (var d in decor) Put(d.Position); return true; case "Size": foreach (var d in decor) to.Write(d.Size); return true; case "Turn": foreach (var d in decor) to.Write(d.Turn); return true; } return false;
                case List<NodePart> nodes:
                    switch (s.Field.Name)
                    {
                        case "Growth": foreach (var n in nodes) to.Write(n.Growth); return true; case "Size": foreach (var n in nodes) to.Write(n.Size); return true; case "Turn": foreach (var n in nodes) to.Write(n.Turn); return true;
                        case "Spawn": var parts = SavedType.Of(typeof(NodeSpawn)); foreach (var n in nodes) { var at = n.Spawn; Number(parts.Length); foreach (var p in parts) { long start = Open(p); switch (p.Field.Name) { case "Model": Word(at.Model); break; case "Position": Put(at.Position); break; case "Amount": to.Write(at.Amount); break; default: Put(p.Type, p.Form, p.Field.GetValue(at)); break; } Close(start); } } return true;
                    }
                    return false;
                default: return false;
            }
        }
        void Put(Vector3 p) { to.Write(p.x); to.Write(p.y); to.Write(p.z); }

        void Many(Type t, IEnumerable items)
        {
            if (items is List<DecorSpawn> or List<NodePart>)
            {
                Number(((ICollection)items).Count + 1); var slots = SavedType.Of(t); Number(slots.Length); foreach (var s in slots) { long start = Open(s); if (!Quick(s, items)) foreach (var v in items) Put(s.Type, s.Form, s.Field.GetValue(v)); Close(start); } return;
            }
            var list = items.Cast<object>().ToList(); Number(list.Count + 1); var form = SavedType.FormOf(t); if (form == Form.Struct) Rows(t, list); else foreach (var v in list) Put(t, form, v);
        }

        /// <summary>Zero for nothing; otherwise a number and, the first time, the object itself.</summary>
        void Refer(object v)
        {
            if (Gone(v)) { Number(0); return; } if (numbers.TryGetValue(v, out int n)) { Number(n); to.Write(false); return; } if (SavedType.IsActor(v.GetType())) { Number(0); return; } // it has already left the world
            numbers.Add(v, n = ++others * 2 + 1); Number(n); to.Write(true); Row(v.GetType(), v);
        }
    }
}
