using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// The squares everything is built on. They are 3 m wide, the same for the whole world, and count from its middle: the square (0, 0) reaches from there 3 m to the east and to the north.
    /// Buildings cover whole squares and look north, east, south or west. Walls and gates can also run from corner to corner, at 45 degrees.
    /// </summary>
    public static class Raster
    {
        /// <summary>How wide a square is, and how long it is from corner to corner.</summary>
        public const float Side = 3, Slant = Side * 1.41421356f;
        /// <summary>The eight neighbours of a square, clockwise from the north. Even ones share a side, odd ones only a corner.</summary>
        public static readonly Vector2Int[] Around = { new(0, 1), new(1, 1), new(1, 0), new(1, -1), new(0, -1), new(-1, -1), new(-1, 0), new(-1, 1) };

        public static Vector2Int At(Vector3 p) => new(Mathf.FloorToInt(p.x / Side), Mathf.FloorToInt(p.z / Side));
        public static Vector3 Middle(Vector2Int s) => new((s.x + .5f) * Side, 0, (s.y + .5f) * Side);
        /// <summary>The closest of four directions, or of eight.</summary>
        public static int Quarter(Quaternion turn) => Mathf.RoundToInt(Yaw(turn) / 90) & 3;
        public static int Eighth(Quaternion turn) => Mathf.RoundToInt(Yaw(turn) / 45) & 7;
        static float Yaw(Quaternion turn) { var f = turn * Vector3.forward; return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        public static Quaternion Turn(int eighth) => Quaternion.Euler(0, (eighth & 7) * 45, 0);
        /// <summary>Does this stand at 45 degrees to the squares?</summary>
        public static bool Leans(Quaternion turn) => (Eighth(turn) & 1) != 0;

        /// <summary>The closest place where something of this size (across and deep, in squares) covers whole squares.</summary>
        public static Vector3 Snap(Vector3 p, Vector2Int size, int quarter) { if ((quarter & 1) != 0) size = new(size.y, size.x); return new(Line(p.x, size.x), p.y, Line(p.z, size.y)); }
        static float Line(float at, int squares) => (squares & 1) == 0 ? Mathf.Round(at / Side) * Side : (Mathf.Floor(at / Side) + .5f) * Side;
        /// <summary>All squares below something of this size.</summary>
        public static IEnumerable<Vector2Int> Below(Vector3 middle, Vector2Int size, int quarter)
        {
            if ((quarter & 1) != 0) size = new(size.y, size.x); int x0 = Mathf.RoundToInt(middle.x / Side - size.x / 2f), z0 = Mathf.RoundToInt(middle.z / Side - size.y / 2f); for (int z = 0; z < size.y; z++) for (int x = 0; x < size.x; x++) yield return new(x0 + x, z0 + z);
        }
        /// <summary>All squares whose middle lies in a rectangle, however it is turned.</summary>
        public static IEnumerable<Vector2Int> Below(Footprint f)
        {
            float far = f.X + f.Z; Vector2Int low = At(f.Center - new Vector3(far, 0, far)), high = At(f.Center + new Vector3(far, 0, far)); for (int z = low.y; z <= high.y; z++) for (int x = low.x; x <= high.x; x++) if (f.Contains(Middle(new(x, z)), -.2f)) yield return new(x, z);
        }

        /// <summary>The way of a wall between two squares: some of it straight and the rest at 45 degrees, so it has one bend at most. Late: the straight part comes last.</summary>
        public static List<Vector2Int> Way(Vector2Int a, Vector2Int b, bool late)
        {
            var d = b - a; int x = System.Math.Sign(d.x), z = System.Math.Sign(d.y), wide = Mathf.Abs(d.x), deep = Mathf.Abs(d.y), slant = Mathf.Min(wide, deep), straight = Mathf.Max(wide, deep) - slant; var on = wide > deep ? new Vector2Int(x, 0) : new(0, z); var way = new List<Vector2Int> { a };
            for (int i = 0; i < slant + straight; i++) way.Add(way[^1] + ((late ? i < slant : i >= straight) ? new(x, z) : on)); return way;
        }
        /// <summary>The end of a line that somebody meant to be straight or exactly at 45 degrees, although the mouse is a little beside it.</summary>
        public static Vector2Int Tidy(Vector2Int a, Vector2Int b)
        {
            var d = b - a; int wide = Mathf.Abs(d.x), deep = Mathf.Abs(d.y), far = Mathf.Max(wide, deep), near = Mathf.Min(wide, deep), slip = Mathf.Max(far > 5 ? 1 : 0, far / 12); if (near > 0 && near <= slip) return a + (wide > deep ? new Vector2Int(d.x, 0) : new(0, d.y));
            return near < far && far - near <= slip ? a + new Vector2Int(System.Math.Sign(d.x) * near, System.Math.Sign(d.y) * near) : b;
        }

        // ---------- the shape of a wall ----------
        /// <summary>One bit for each of the eight neighbours a piece of wall goes on to.</summary>
        public const int NorthSouth = 0b00010001, EastWest = 0b01000100, Rising = 0b00100010, Falling = 0b10001000;
        public static bool IsStraight(int links) => links is NorthSouth or EastWest;
        public static bool IsSlanted(int links) => links is Rising or Falling;
        /// <summary>Bends, ends and crossings look the same from four sides, so there is one model for all four: the one with the smallest number. Quarter: how often it has to be turned.</summary>
        public static int Shape(int links, out int quarter) { int least = links; quarter = 0; for (int q = 1; q < 4; q++) { int back = (links >> q * 2 | links << 8 - q * 2) & 255; if (back < least) { least = back; quarter = q; } } return least; }
    }
}
