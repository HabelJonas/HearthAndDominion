using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Deterministic gradient noise, so one seed always gives the same map.</summary>
    public static class Noise
    {
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
            }
        }

        public static float Gradient(float x, float y, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            float Corner(int a, int b)
            {
                float t = Hash(ix + a, iy + b, seed) * Mathf.PI * 2;
                return Steady.Cos(t) * (fx - a) + Steady.Sin(t) * (fy - b);
            }
            return 1.5f * Mathf.Lerp(Mathf.Lerp(Corner(0, 0), Corner(1, 0), u), Mathf.Lerp(Corner(0, 1), Corner(1, 1), u), v);
        }

        public static float Fbm(float x, float y, int octaves, int seed)
        {
            float sum = 0, amp = .5f;
            for (int i = 0; i < octaves; i++) { sum += amp * Gradient(x, y, seed + i * 17); x = x * 2.03f + 13.1f; y = y * 2.03f + 7.7f; amp *= .5f; }
            return sum;
        }

        public static float Ridged(float x, float y, int octaves, int seed)
        {
            float sum = 0, amp = .5f, w = 1;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1 - Mathf.Abs(Gradient(x, y, seed + i * 31)); n *= n * w;
                sum += amp * n; w = Mathf.Clamp01(n * 1.6f); x = x * 2.07f + 5.3f; y = y * 2.07f + 9.1f; amp *= .5f;
            }
            return sum;
        }
    }
}
