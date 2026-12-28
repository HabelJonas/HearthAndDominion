using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Marks a field that saved games leave out, because it is only for the eye or is worked out again after loading.</summary>
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class UnsavedAttribute : Attribute { }

    /// <summary>
    /// What a saved game keeps of a type: every field, unless it is marked with [Unsaved] or holds a piece of the picture (models, materials, events).
    /// New fields are therefore saved by themselves. A field that cannot be saved is reported by Problems, and a test looks at that.
    /// </summary>
    static class SavedType
    {
        public enum Form { Bool, Byte, Int, Long, Float, Double, Text, Enum, Vector2, Vector3, Turn, Maybe, Array, List, Set, Map, Struct, Reference, Unknown }
        public sealed class Slot { public readonly string Key; public readonly FieldInfo Field; public readonly Type Type; public readonly Form Form; public Slot(string key, FieldInfo field) { Key = key; Field = field; Type = field.FieldType; Form = FormOf(Type); } }

        static readonly Dictionary<Type, Slot[]> slots = new(); static readonly Dictionary<Type, Form> forms = new();
        /// <summary>Things that stand in the world. They are built first and filled afterwards.</summary>
        static readonly Type[] actors = { typeof(Game), typeof(Player), typeof(Entity), typeof(ResourceNode), typeof(Relic), typeof(Flotsam), typeof(Field), typeof(FogOfWar), typeof(Paths) };
        public static bool IsActor(Type t) => actors.Any(a => a.IsAssignableFrom(t));

        public static Slot[] Of(Type t)
        {
            if (slots.TryGetValue(t, out var known)) return known; var list = new List<Slot>();
            for (var part = t; part != null && part != typeof(object) && part != typeof(ValueType) && part != typeof(MonoBehaviour); part = part.BaseType)
                list.InsertRange(0, part.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(f => !f.IsDefined(typeof(UnsavedAttribute)) && !IsPicture(f.FieldType)).Select(f => new Slot($"{(part.IsGenericType ? "" : part.Name)}.{Plain(f.Name)}:{Label(f.FieldType)}", f)));
            return slots[t] = list.ToArray();
        }
        static string Plain(string field) => field[0] == '<' ? field.Substring(1, field.IndexOf('>') - 1) : field;
        static string Label(Type t) => t.IsArray ? Label(t.GetElementType()) + "[]" : t.IsGenericType ? $"{t.Name}({string.Join(",", t.GetGenericArguments().Select(Label))})" : t.Name;

        /// <summary>Models, sounds, materials and listeners. The match itself is not a picture, but there is only one.</summary>
        static bool IsPicture(Type t) => t.IsArray ? IsPicture(t.GetElementType()) : t.IsGenericType && !typeof(Delegate).IsAssignableFrom(t) ? t.GetGenericArguments().Any(IsPicture) : t == typeof(Game) || typeof(Delegate).IsAssignableFrom(t) || typeof(UnityEngine.Object).IsAssignableFrom(t) && !IsActor(t);

        public static Form FormOf(Type t) { if (!forms.TryGetValue(t, out var f)) forms[t] = f = Find(t); return f; }
        static Form Find(Type t)
        {
            if (t == typeof(bool)) return Form.Bool; if (t == typeof(byte)) return Form.Byte; if (t == typeof(int)) return Form.Int; if (t == typeof(long)) return Form.Long; if (t == typeof(float)) return Form.Float; if (t == typeof(double)) return Form.Double; if (t == typeof(string)) return Form.Text;
            if (t.IsEnum) return Form.Enum; if (t == typeof(Vector2)) return Form.Vector2; if (t == typeof(Vector3)) return Form.Vector3; if (t == typeof(Quaternion)) return Form.Turn; if (Nullable.GetUnderlyingType(t) != null) return Form.Maybe; if (t.IsArray) return Form.Array;
            if (t.IsGenericType) { var g = t.GetGenericTypeDefinition(); if (g == typeof(List<>)) return Form.List; if (g == typeof(HashSet<>)) return Form.Set; if (g == typeof(Dictionary<,>)) return Form.Map; }
            bool ours = t.Assembly == typeof(Game).Assembly; if (t.IsValueType) return ours || t.FullName.StartsWith("System.ValueTuple") ? Form.Struct : Form.Unknown; return IsActor(t) || ours && t.IsSealed && !typeof(UnityEngine.Object).IsAssignableFrom(t) ? Form.Reference : Form.Unknown;
        }

        /// <summary>Every field that would be lost, by name. Empty when all is well.</summary>
        public static List<string> Problems(params Type[] roots)
        {
            var result = new List<string>(); var seen = new HashSet<Type>(); var open = new Queue<Type>(roots); while (open.Count > 0)
            {
                var t = open.Dequeue(); if (!seen.Add(t)) continue; foreach (var s in Of(t)) Look(s.Type, $"{t.Name}{s.Key}");
            }
            return result;
            void Look(Type t, string where)
            {
                switch (FormOf(t)) { case Form.Unknown: result.Add(where); break; case Form.Array: Look(t.GetElementType(), where); break; case Form.Maybe or Form.List or Form.Set or Form.Map: foreach (var a in t.GetGenericArguments()) Look(a, where); break; case Form.Struct: open.Enqueue(t); break; case Form.Reference: if (!t.IsAbstract) open.Enqueue(t); break; }
            }
        }
    }
}
