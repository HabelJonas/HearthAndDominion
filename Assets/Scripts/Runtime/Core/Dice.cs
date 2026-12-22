using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Chance that can be saved: after loading, the same throws follow as without.</summary>
    public sealed class Dice
    {
        readonly int seed; int throws; [Unsaved] System.Random random;
        public Dice(int seed) => this.seed = seed;
        System.Random Next() { if (random == null) { random = new System.Random(seed); for (int i = 0; i < throws; i++) random.NextDouble(); } throws++; return random; }
        public int Next(int max) => Next().Next(max);
        public double NextDouble() => Next().NextDouble();
    }
}
