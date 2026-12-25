using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What became of a people: written down again and again during the match, and shown at the end of it. Two computers that share a match each keep their own.</summary>
    public sealed class Chronicle
    {
        /// <summary>Seconds between two entries.</summary>
        public const float Every = 15;
        /// <summary>Everybody who eats, everything in the stores that can be carried, and everybody who fights.</summary>
        public readonly List<int> Folk = new(), Stores = new(), Troops = new();
        /// <summary>When each age began. Below zero: before anybody wrote it down.</summary>
        public readonly List<float> Ages = new();
        /// <summary>The time of the first entry, and the time when the last fire went out. Below zero: not yet.</summary>
        public float Since = -1, Fell = -1;

        public void Note(Player p, float clock)
        {
            bool late = Since < 0 && clock > Every; if (Since < 0) Since = clock; while (Ages.Count <= (int)p.Age) Ages.Add(late ? -1 : clock); if (Fell >= 0) return; if (p.Defeated) Fell = clock; else if (clock < Since + Folk.Count * Every) return;
            Folk.Add(p.People); Troops.Add(p.Troops); Stores.Add(p.Defeated ? 0 : Mathf.RoundToInt(p.Stock[ResourceKind.Wood] + p.Stock[ResourceKind.Food] + p.Stock[ResourceKind.Stone] + p.Stock[ResourceKind.Gold]));
        }

        /// <summary>The figure at some time of the match, between two entries.</summary>
        public float At(List<int> what, float clock)
        {
            if (what.Count == 0) return 0; float i = Mathf.Clamp((clock - Since) / Every, 0, what.Count - 1); int a = (int)i, b = Mathf.Min(a + 1, what.Count - 1); return Fell >= 0 && clock >= Fell ? 0 : Mathf.Lerp(what[a], what[b], i - a);
        }
        public int Most(List<int> what) { int m = 0; foreach (int v in what) m = Mathf.Max(m, v); return m; }
    }
}
