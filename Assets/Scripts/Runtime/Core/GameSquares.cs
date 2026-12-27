using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What stands on which square, what may stand there, and how the pieces of a wall find each other.</summary>
    public sealed partial class Game
    {
        [Unsaved] readonly Dictionary<Vector2Int, Building> squares = new(), lanes = new(); [Unsaved] readonly HashSet<Building> loose = new(); [Unsaved] bool holding;
        /// <summary>The building on a square, or nothing.</summary>
        public Building BuildingOn(Vector2Int s) => squares.TryGetValue(s, out var b) ? b : null;
        /// <summary>The Hearth, hut or dock whose pier needs this square, or the workshop whose people come and go here.</summary>
        public Building PierOn(Vector2Int s) => lanes.TryGetValue(s, out var b) ? b : null;

        /// <summary>Puts a building on the closest squares: into the middle of them and in one of four directions, gates in one of eight.</summary>
        public static void Fit(BuildingKind kind, ref Vector3 p, ref Quaternion turn)
        {
            var info = Balance.Buildings[kind]; float y = p.y; if (info.Part == WallPart.Gate && Raster.Leans(turn)) { turn = Raster.Turn(Raster.Eighth(turn)); var ahead = turn * Vector3.forward * ((info.Plot.y - 1) * Raster.Side / 2); p = Raster.Snap(p - ahead, new(2, 2), 0) + ahead; p.y = y; return; }
            int q = Raster.Quarter(turn); turn = Raster.Turn(q * 2); p = Raster.Snap(p, info.Plot, q);
        }
        /// <summary>How long a gate is when it stands at 45 degrees. 0 for everything else.</summary>
        static float LengthOf(BuildingKind kind, Quaternion turn) => Balance.Buildings[kind].Part == WallPart.Gate && Raster.Leans(turn) ? Balance.GateCorners * Raster.Slant : 0;
        internal static Footprint FootOf(BuildingKind kind, Vector3 p, Quaternion turn) => new(p, turn, Balance.Buildings[kind], kind != BuildingKind.Farm, LengthOf(kind, turn));
        /// <summary>The squares a building covers. It has to be in its place already.</summary>
        public static IEnumerable<Vector2Int> Squares(BuildingKind kind, Vector3 p, Quaternion turn) => Balance.Buildings[kind].Part == WallPart.Gate && Raster.Leans(turn) ? Raster.Below(FootOf(kind, p, turn)) : Raster.Below(p, Balance.Buildings[kind].Plot, Raster.Quarter(turn));
        static string KeepFree(Building b) => b.Kind == BuildingKind.Hearth ? "The landing of your Hearth must stay free" : b.Info.Yard > 0 ? "The way into the yard must stay free" : "The pier must stay free";
        /// <summary>The squares in front of it that have to stay free: piers, the landing of a Hearth, and the way into a yard.</summary>
        static IEnumerable<Vector2Int> Lane(BuildingKind kind, Vector3 p, Quaternion turn)
        {
            int deep = kind == BuildingKind.Hearth ? 10 : Balance.AtShore(kind) ? 4 : Balance.Buildings[kind].Yard > 0 ? 1 : 0; if (deep == 0) return Enumerable.Empty<Vector2Int>(); var plot = Balance.Buildings[kind].Plot; return Raster.Below(p + turn * Vector3.forward * ((plot.y + deep) * Raster.Side / 2), new(plot.x, deep), Raster.Quarter(turn));
        }

        /// <summary>A building takes its squares, or leaves them. The walls around it look for new neighbours.</summary>
        internal void Settle(Building b, bool on)
        {
            Vector3 p = b.transform.position; var turn = b.transform.rotation; foreach (var s in Squares(b.Kind, p, turn).ToList()) { if (on) squares[s] = b; else if (BuildingOn(s) == b) squares.Remove(s); if (on && b.Info.Part == WallPart.Piece) loose.Add(b); foreach (var d in Raster.Around) if (BuildingOn(s + d) is { } o && o != b && o.Info.Part == WallPart.Piece) loose.Add(o); }
            foreach (var s in Lane(b.Kind, p, turn)) if (on) lanes[s] = b; else if (PierOn(s) == b) lanes.Remove(s); if (!on && b.Info.Yard > 0) foreach (var o in Players) foreach (var c in o.Buildings) if (c != b && c.Info.Yard > 0) foreach (var s in Lane(c.Kind, c.transform.position, c.transform.rotation)) lanes.TryAdd(s, c); foreach (var w in WellsBeside(Squares(b.Kind, p, turn)).ToList()) w.Hem(Hemmed(w.transform.position)); Join(); // two yards can share the way between them
        }
        /// <summary>Every piece of wall whose neighbours have changed gets its new shape.</summary>
        void Join() { if (holding || loose.Count == 0) return; foreach (var b in loose.ToList()) if (b && b.Alive) b.Bend(Links(b.Owner, Raster.At(b.transform.position))); loose.Clear(); }

        /// <summary>A wall, tower or castle of this people that a piece of wall can go on to. Of a gate only the towers at its ends.</summary>
        internal Building Joint(Player player, Vector2Int s) { var b = BuildingOn(s); return b is not null && b.Owner == player && (b.Info.Part switch { WallPart.None => b.Kind == BuildingKind.Castle, WallPart.Gate => b.EndsOn(s), _ => true }) ? b : null; }
        /// <summary>Which of its eight neighbours a piece of wall goes on to. Over a corner only when both squares beside it are free: otherwise the way goes around that corner, or it is closed anyway.</summary>
        /// <param name="plan">Squares where a wall is only planned.</param>
        internal int Links(Player player, Vector2Int s, HashSet<Vector2Int> plan = null)
        {
            bool Wall(Vector2Int t) => plan != null && plan.Contains(t) || Joint(player, t) is not null; bool Free(Vector2Int t) => !(plan != null && plan.Contains(t)) && !squares.ContainsKey(t); int links = 0;
            for (int k = 0; k < 8; k++) if (Wall(s + Raster.Around[k]) && ((k & 1) == 0 || Free(s + Raster.Around[k - 1]) && Free(s + Raster.Around[k + 1 & 7]))) links |= 1 << k; return links;
        }

        // ---------- wells ----------
        /// <summary>The squares around a well, seen from its south western one: two on each side, clockwise from the north, and then the four corners from the north east on.</summary>
        static readonly Vector2Int[] Rim = { new(0, 2), new(1, 2), new(2, 1), new(2, 0), new(1, -1), new(0, -1), new(-1, 0), new(-1, 1), new(2, 2), new(2, -1), new(-1, -1), new(-1, 2) };
        static Vector2Int CornerOf(Vector3 well) => new(Mathf.RoundToInt(well.x / Raster.Side) - 1, Mathf.RoundToInt(well.z / Raster.Side) - 1);
        bool Stands(Vector2Int s) => BuildingOn(s) is { } b && b.Foot.Solid;
        int Hemmed(Vector3 well) { int bits = 0; var c = CornerOf(well); for (int i = 0; i < Rim.Length; i++) if (Stands(c + Rim[i])) bits |= 1 << i; return bits; }
        IEnumerable<Building> WellsBeside(IEnumerable<Vector2Int> all) { var found = new HashSet<Building>(); foreach (var s in all) { if (BuildingOn(s) is { Kind: BuildingKind.Well } own) found.Add(own); foreach (var d in Raster.Around) if (BuildingOn(s + d) is { Kind: BuildingKind.Well } b) found.Add(b); } return found; }
        /// <summary>Would nobody get to a well any more, to this one or to one beside it?</summary>
        bool Smothers(BuildingKind kind, Vector3 p, Quaternion turn)
        {
            if (kind == BuildingKind.Farm) return false; var mine = Squares(kind, p, turn).ToHashSet(); bool Open(Vector3 well) { var c = CornerOf(well); for (int i = 0; i < 8; i++) if (c + Rim[i] is var s && !mine.Contains(s) && !Stands(s) && Map.Nav.OnLand(Raster.Middle(s))) return true; return false; }
            if (kind == BuildingKind.Well && !Open(p)) return true; foreach (var w in WellsBeside(mine)) if (!Open(w.transform.position)) return true; return false;
        }

        // ---------- may it stand there? ----------
        const string NoWayToWell = "People must still get to the well";
        const string InUse = "Another building is in the way";
        /// <summary>Why a building cannot have these squares, or nothing. Its neighbours may stand right beside it, as long as the ground of both is about equally high.</summary>
        string Crowded(BuildingKind kind, Vector3 p, Quaternion turn, Footprint foot)
        {
            foreach (var s in Squares(kind, p, turn)) if (squares.ContainsKey(s)) return InUse; else if (PierOn(s) is { } pier) return KeepFree(pier);
            bool yard = Balance.Buildings[kind].Yard > 0, open = false; foreach (var s in Lane(kind, p, turn)) if (squares.ContainsKey(s) || lanes.ContainsKey(s) && !yard) return yard ? "The yard needs free ground in front of it" : "The pier needs free water"; else open |= yard && Map.Nav.IsWalkable(Raster.Middle(s)); if (yard && !open) return "The yard needs free ground in front of it";
            return Cuts(foot) ? InUse : Smothers(kind, p, turn) ? NoWayToWell : null;
        }
        /// <summary>Gates at 45 degrees also cover parts of the squares beside them.</summary>
        bool Cuts(Footprint foot) { foreach (var o in Players) foreach (var b in o.Buildings) if (b.Info.Part == WallPart.Gate && Raster.Leans(b.transform.rotation) && foot.Overlaps(b.Foot, -.3f)) return true; return false; }
        /// <summary>So much higher or lower than its neighbour a building may stand: the foundations reach three metres down, so nothing hangs in the air.</summary>
        const float Step = 2.6f;
        /// <summary>How high the ground of a building will be. Close together they all stand on one level, so there are no steps between them. Where that is not possible it stands between its neighbours in height as well, so that a gap can be closed on a slope too.</summary>
        internal bool Level(BuildingKind kind, Vector3 p, Quaternion turn, out float level)
        {
            level = Balance.AtShore(kind) ? 1.6f : Mathf.Max(1.6f, Mathf.Round(Map.HeightAt(p) * 2) / 2); float own = level, best = 2.2f; if (Balance.AtShore(kind)) return true; bool alone = true; foreach (var b in Beside(FootOf(kind, p, turn))) { alone = false; float y = b.transform.position.y; if (Mathf.Abs(y - own) < best) { best = Mathf.Abs(y - own); level = y; } }
            if (alone) return true; float low = 99, high = -99; foreach (var b in Beside(FootOf(kind, p, turn))) { float y = b.transform.position.y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); } if (best < 2.2f && high - level <= 1.6f && level - low <= 1.6f) return true;
            float from = Mathf.Max(1.6f, high - Step), to = low + Step; if (from > to) return false; level = Mathf.Clamp(own, from, to); return Mathf.Abs(level - own) < 3;
        }
        /// <summary>Everything that stands less than a square away, without walls.</summary>
        IEnumerable<Building> Beside(Footprint foot) { foreach (var o in Players) foreach (var b in o.Buildings) if (!b.IsWall && Flat(b.Foot.Center, foot.Center) < b.Foot.X + b.Foot.Z + foot.X + foot.Z + 4 && foot.Overlaps(b.Foot, Raster.Side - .1f)) yield return b; }
        /// <summary>Between two others the ground may be steeper, because it goes from the level of one to that of the other.</summary>
        bool Wedged(Footprint foot) => Beside(foot).Skip(1).Any();
        /// <summary>Levels the ground below a building, and keeps that of its neighbours as it is.</summary>
        void Grade(BuildingKind kind, Vector3 p, Quaternion turn, float level)
        {
            var foot = FootOf(kind, p, turn); bool shore = Balance.AtShore(kind), gate = Balance.Buildings[kind].Part == WallPart.Gate; var t = new Terrace { At = new(p.x, 0, p.z), Half = new(Mathf.Max(foot.X, Raster.Side), Mathf.Max(foot.Z, Raster.Side)), Turn = Raster.Eighth(turn) * 45, Height = level, Edge = shore ? .5f : gate ? 1 : 2.4f, Rim = shore ? 2.5f : gate ? 3 : Mathf.Clamp(Mathf.Max(foot.X, foot.Z) * .5f, 3, 6) }; Map.Flatten(t);
            foreach (var b in Beside(new Footprint(foot, 0, foot.X + t.Edge + t.Rim, foot.Z + t.Edge + t.Rim, -1))) if (Mathf.Abs(b.transform.position.y - level) > .05f) Map.Flatten(new Terrace { At = b.Foot.Center, Half = new(b.Foot.X, b.Foot.Z), Turn = Raster.Quarter(b.transform.rotation) * 90, Height = b.transform.position.y, Edge = b.Kind == BuildingKind.Hearth ? 1 : .2f });
            World.Rebuild(p, t.Reach + 2); World.Paths.Yard(foot, gate ? .85f : .7f); foreach (var n in Nodes) if (!n.Owner && foot.Distance(n.Position) < t.Edge + t.Rim + 3) n.Settle();
        }
    }
}
