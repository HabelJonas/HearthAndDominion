using UnityEngine;

namespace HearthAndDominion
{
    public enum Season { Summer, Autumn, Winter, Spring }

    /// <summary>The time of the year at one moment of a match. It follows from the clock alone, so a saved game and two computers that share a match always agree about it. Without winters it is always summer.</summary>
    public readonly struct Year
    {
        public readonly Season Season;
        /// <summary>The winter that is here, or the one that comes next: 1, 2 or 3. The third is the great winter, which stays until somebody has won. 0 in a match without winters.</summary>
        public readonly int Winter;
        /// <summary>Seconds of this season that are over, and seconds until the winter begins or ends. The great winter has no end.</summary>
        public readonly float Passed, Left;
        /// <summary>From 0 to 1: how white the land is, how far the leaves have turned, and how many of them have fallen.</summary>
        public readonly float Snow, Gold, Bare;
        /// <summary>How far the ice reaches from the shores, in metres. Thin: from 0 to 1, it cracks before it breaks. Adrift: from 0 to 1, how far the broken floes have melted.</summary>
        public readonly float Ice, Thin, Adrift;
        /// <summary>The ice carries people, and holds ships fast.</summary>
        public readonly bool Holds;

        public bool IsWinter => Season == Season.Winter;
        /// <summary>From the second winter on wells freeze, and people fish through holes in the ice.</summary>
        public bool Hard => IsWinter && Winter > 1;
        public bool Great => IsWinter && Winter == Balance.Winters;
        /// <summary>Nothing but the time of the year: which season, and which winter.</summary>
        public bool Same(Year o) => Season == o.Season && Winter == o.Winter;

        Year(int n, float t, float narrows)
        {
            const float winter = Balance.YearSeconds - Balance.WinterSeconds, autumn = winter - Balance.AutumnSeconds; bool last = n == Balance.Winters - 1; float cold = t - winter; Winter = n + 1;
            Season = cold >= 0 ? Season.Winter : t >= autumn ? Season.Autumn : t < Balance.SpringSeconds ? Season.Spring : Season.Summer; Passed = Season switch { Season.Winter => cold, Season.Autumn => t - autumn, Season.Spring => t, _ => t - Balance.SpringSeconds }; Left = cold < 0 ? -cold : last ? float.PositiveInfinity : Balance.YearSeconds - t;
            Gold = Mathf.SmoothStep(0, 1, (t - autumn) / (Balance.AutumnSeconds * .6f)); Bare = Mathf.SmoothStep(0, 1, (cold + 25) / 45); Snow = Mathf.SmoothStep(0, White(Winter), cold / Balance.SnowSeconds); Ice = cold > 0 ? Reach(Winter, cold, narrows) : 0; Thin = last ? 0 : Mathf.Clamp01((cold - (Balance.WinterSeconds - Balance.ThinSeconds)) / Balance.ThinSeconds); Adrift = 0; Holds = Winter > 1 && cold >= Grown(Winter);
            if (n == 0 || t > 90) return; Bare = 1 - Mathf.SmoothStep(0, 1, (t - 12) / 60); Snow = White(n) * (1 - Mathf.SmoothStep(0, 1, t / Balance.MeltSeconds)); Adrift = Mathf.Clamp01(t / Balance.DriftSeconds); if (Adrift < 1) { Ice = Reach(n, Balance.WinterSeconds, narrows); Thin = 1; } // what the last winter has left
        }

        /// <summary>Narrows: how far the ice of the second winter reaches on this map, in metres.</summary>
        public static Year At(float clock, float narrows = Balance.NarrowIce) { int n = Mathf.Clamp((int)(clock / Balance.YearSeconds), 0, Balance.Winters - 1); return new Year(n, clock - n * Balance.YearSeconds, narrows); }
        /// <summary>Seconds after the begin of a winter until its ice carries people.</summary>
        public static float Grown(int winter) => (winter == Balance.Winters ? Balance.GreatIceSeconds : Balance.IceSeconds) + 3;
        /// <summary>The first winter only freezes a rim along the beaches, the second one closes the narrow waters, and the great winter takes the whole sea.</summary>
        static float Reach(int winter, float cold, float narrows) { float k = Mathf.Clamp01(cold / (winter == Balance.Winters ? Balance.GreatIceSeconds : Balance.IceSeconds)); return winter == Balance.Winters ? 40 * k + (Balance.WideIce - 40) * k * k : (winter == 1 ? Balance.RimIce : narrows) * k; }
        /// <summary>In the first winter the grass still shows through the snow.</summary>
        static float White(int winter) => winter == 1 ? .62f : 1;
        /// <summary>The second of the match in which a winter begins.</summary>
        public static float Begins(int winter) => winter * Balance.YearSeconds - Balance.WinterSeconds;

        public string Name => Great ? "The great winter" : Season.ToString();
    }
}
