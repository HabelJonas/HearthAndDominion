using System;

namespace HearthAndDominion
{
    /// <summary>Sine and cosine for the making of the world. Those of the system differ in the last digit between Windows and Linux, and two friends who play together make their islands from the same number. These are the same everywhere, and round to what Linux gave before, so older worlds stay as they are.</summary>
    public static class Steady
    {
        const double A = 1.57079632673412561417, B = 6.07710050650619224932e-11, C = 2.02226624879595063154e-21; // a quarter turn in three parts

        public static float Sin(float x) => (float)Of(x, 0);
        public static float Cos(float x) => (float)Of(x, 1);

        /// <summary>The usual series of the free maths library fdlibm, on an eighth of a turn to both sides.</summary>
        static double Of(double x, int quarter)
        {
            double n = Math.Floor(x * .6366197723675814 + .5), r = x - n * A - n * B - n * C, z = r * r; int q = (int)((long)n + quarter & 3);
            double v = (q & 1) == 0
                ? r + r * z * (-1.66666666666666324348e-01 + z * (8.33333333332248946124e-03 + z * (-1.98412698298579493134e-04 + z * (2.75573137070700676789e-06 + z * (-2.50507602534068634195e-08 + z * 1.58969099521155010221e-10)))))
                : 1 - z / 2 + z * z * (4.16666666666666019037e-02 + z * (-1.38888888888741095749e-03 + z * (2.48015872894767294178e-05 + z * (-2.75573143513906633035e-07 + z * (2.08757232129817482790e-09 + z * -1.13596475577881948265e-11)))));
            return q < 2 ? v : -v;
        }
    }
}
