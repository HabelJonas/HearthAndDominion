using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>One piece of a planned wall. Links: the neighbours it will go on to.</summary>
    public struct WallSpot { public Vector2Int Square; public Vector3 At; public int Links; public string Problem; /// <summary>There is such a wall already.</summary>
        public bool Stands; }

    /// <summary>Lines of walls on the squares, straight or at 45 degrees, with gates inside of them and towers in their place.</summary>
    public sealed partial class Game
    {
        const float Shallows = -1;
        static BuildingInfo InfoOf(BuildingKind k) => Balance.Buildings[k];

        /// <summary>Where a line should end that somebody draws by hand: slightly beside a straight line or 45 degrees means exactly that, unless there is a wall to join.</summary>
        public Vector3 Aimed(Player player, Vector3 a, Vector3 b) { Vector2Int from = Raster.At(a), to = Raster.At(b); return Raster.Middle(Joint(player, to) is null ? Raster.Tidy(from, to) : to); }
        /// <summary>The pieces of a wall from one place to another: straight, at 45 degrees, or with one bend between the two. Late: the straight part comes last.</summary>
        public List<WallSpot> WallLine(Player player, BuildingKind kind, Vector3 a, Vector3 b, bool late = false, bool clear = false)
        {
            var way = Raster.Way(Raster.At(a), Raster.At(b), late); if (way.Count > Balance.MostPieces) way.RemoveRange(Balance.MostPieces, way.Count - Balance.MostPieces);
            var list = new List<WallSpot>(way.Count); var plan = new HashSet<Vector2Int>(); foreach (var at in way) { var s = new WallSpot { Square = at, At = Raster.Middle(at), Stands = Standing(player, kind, at) }; if (!s.Stands) CanPlaceWall(player, kind, s.At, Quaternion.identity, out s.Problem, clear, false); if (!s.Stands && s.Problem == null) plan.Add(at); list.Add(s); }
            float last = 0; for (int i = 0; i < list.Count; i++) { var s = list[i]; s.Links = Links(player, s.Square, plan); s.At.y = last = s.Stands ? BuildingOn(s.Square).transform.position.y : Even(WallLevel(kind, s.At, Quaternion.identity), i > 0 ? last : 99); list[i] = s; } return list;
        }
        /// <summary>A wall of the same kind, or of a stronger one, is here already.</summary>
        bool Standing(Player player, BuildingKind kind, Vector2Int s) => BuildingOn(s) is { } b && b.Owner == player && (b.IsWall || b.Kind == BuildingKind.Castle) && !(b.Info.Closes && InfoOf(kind).Stone && !b.Info.Stone);

        /// <summary>Walls follow the ground: every piece stands on the highest spot below it, and its foundation reaches down to the lowest.</summary>
        public float WallLevel(BuildingKind kind, Vector3 at, Quaternion turn) { Ground(FootOf(kind, at, turn), out _, out float mean, out float max); return InfoOf(kind).Part == WallPart.Gate ? Mathf.Max(.4f, mean) : Mathf.Max(.25f, max - (InfoOf(kind).Stone ? .5f : .35f), mean); }
        void Ground(Footprint f, out float min, out float mean, out float max) { min = 99; max = -99; mean = 0; int n = Mathf.Max(2, Mathf.RoundToInt(f.X * 2 / Raster.Side)), m = 2; for (int i = 0; i <= n; i++) for (int k = 0; k <= m; k++) { float h = Map.HeightAt(f.World((2f * i / n - 1) * f.X, (2f * k / m - 1) * f.Z)); min = Mathf.Min(min, h); max = Mathf.Max(max, h); mean += h / ((n + 1) * (m + 1)); } }
        /// <summary>On ground that rises only a little a wall stays level instead of making a small step at every piece.</summary>
        static float Even(float own, float beside) => Mathf.Abs(own - beside) < .4f ? beside : own;

        /// <summary>Whether a piece, gate or tower may stand here. It has to be on its squares already.</summary>
        /// <param name="pay">Ask for the cost of this one piece as well.</param>
        public bool CanPlaceWall(Player player, BuildingKind kind, Vector3 p, Quaternion turn, out string reason, bool clear = false, bool pay = true)
        {
            var info = InfoOf(kind); reason = WhyNot(player, kind); if (reason != null) return false; if (pay && !player.Stock.Has(info.Cost)) reason = "Not enough resources"; else if (!Knows(player, p)) reason = "Unexplored"; else if (!Settled(player, p)) reason = "Bring villagers to this island first"; if (reason != null) return false;
            var foot = FootOf(kind, p, turn); Ground(foot, out float min, out _, out float max); if (info.Part == WallPart.Piece ? min < -3.4f || max < Shallows : min < (info.Part == WallPart.Gate ? .5f : Shallows)) { reason = "Too deep"; return false; } if (max - min > (info.Part == WallPart.Gate ? 4 : info.Stone ? 4.6f : 2.6f)) { reason = "Too steep"; return false; }
            var line = info.Part == WallPart.Gate ? Line(kind, p, turn).ToHashSet() : null; foreach (var s in Squares(kind, p, turn))
            {
                if (PierOn(s) is { } pier) { reason = KeepFree(pier); return false; } if (BuildingOn(s) is not { } b || Replaces(player, kind, b) && (line == null || line.Contains(s))) continue;
                reason = b.Owner == player && info.Closes && b.IsWall ? "Another wall is in the way" : InUse; return false;
            }
            if (info.Part != WallPart.Piece && Cuts(foot, player, kind)) { reason = InUse; return false; }
            if (!clear && WallObstacles(foot) > 0) { reason = "Resources are in the way"; return false; }
            if (Smothers(kind, p, turn)) { reason = NoWayToWell; return false; }
            foreach (var r in Relics) if (!r.Home && !r.Carrier && foot.Distance(r.transform.position) < 2.5f) { reason = "A holy place is in the way"; return false; } return true;
        }
        int WallObstacles(Footprint foot) { int count = 0; foreach (var n in Nodes) if (n.Kind != ResourceKind.Wood && !n.IsCarcass && !n.Owner && foot.Distance(n.Position) < n.Radius + .3f) count++; return count; }
        /// <summary>A gate at 45 degrees must not cut into the corner of a house, and nothing else into such a gate.</summary>
        bool Cuts(Footprint foot, Player player, BuildingKind kind) { bool leans = InfoOf(kind).Part == WallPart.Gate && Mathf.Abs(foot.Forward.x * foot.Forward.z) > .1f; foreach (var o in Players) foreach (var b in o.Buildings) if ((leans && b.Info.Part != WallPart.Piece || b.Info.Part == WallPart.Gate && Raster.Leans(b.transform.rotation)) && !Replaces(player, kind, b) && foot.Overlaps(b.Foot, -.3f)) return true; return false; }

        /// <summary>The squares on which a gate continues the wall, from one end to the other. Gates of stone also stand on those in front of them.</summary>
        internal static IEnumerable<Vector2Int> Line(BuildingKind kind, Vector3 p, Quaternion turn)
        {
            bool leans = Raster.Leans(turn); int n = leans ? Balance.GateCorners : Balance.GateSquares; float step = leans ? Raster.Slant : Raster.Side; Vector3 right = turn * Vector3.right, from = p - turn * Vector3.forward * ((InfoOf(kind).Plot.y - 1) * Raster.Side / 2); for (int i = 0; i < n; i++) yield return Raster.At(from + right * ((i - (n - 1) / 2f) * step));
        }
        /// <summary>Gates and towers take the place of the pieces they cover, and a wall or gate of stone that of a wooden one.</summary>
        static bool Replaces(Player player, BuildingKind kind, Building b)
        {
            if (b.Owner != player || !b.Info.Closes) return false; var info = InfoOf(kind); bool stronger = info.Stone && !b.Info.Stone; return b.Info.Part == WallPart.Piece ? info.Part != WallPart.Piece || stronger : info.Part == WallPart.Gate && stronger;
        }

        /// <summary>Puts a gate or tower on the squares near a point. Gates look for a wall there that they can become a part of. True when they found one.</summary>
        /// <param name="flip">With the front to the inside.</param>
        public bool SnapToWall(Player player, BuildingKind kind, ref Vector3 p, ref Quaternion turn, bool flip = false)
        {
            if (InfoOf(kind).Part != WallPart.Gate) { Fit(kind, ref p, ref turn); return Squares(kind, p, turn).Any(s => BuildingOn(s) is { Info: { Part: WallPart.Piece } } b && b.Owner == player); }
            var mouse = p; var here = Raster.At(p); Vector2Int? near = null; float bd = 7; for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++) { var s = here + new Vector2Int(x, z); float d = Flat(Raster.Middle(s), p); if (d < bd && Wooden(s)) { bd = d; near = s; } }
            if (near is { } first)
            {
                var ways = new List<(float worth, Vector3 at, Quaternion turn)>(); for (int e = 0; e < 8; e++) // the front looks in one of eight directions, and the wall runs across
                {
                    var q = Raster.Turn(e); int n = (e & 1) != 0 ? Balance.GateCorners : Balance.GateSquares; var along = Raster.Around[e + 2 & 7]; var ahead = q * Vector3.forward; for (int o = 0; o < n; o++)
                    {
                        Vector3 mid = default; int walls = 0; for (int i = 0; i < n; i++) { var s = first + along * (i - o); mid += Raster.Middle(s) / n; if (Wooden(s)) walls++; } if (walls < 2 && !(walls == 1 && n > 1 && Raster.Eighth(turn) == e)) continue;
                        ways.Add((walls * 10 - Flat(mid, mouse) + (player.Home && Vector3.Dot(ahead, mid - player.Home.transform.position) < 0 != flip ? 0 : 1.6f), mid + ahead * ((InfoOf(kind).Plot.y - 1) * Raster.Side / 2), q));
                    }
                }
                ways.Sort((a, b) => b.worth.CompareTo(a.worth)); foreach (var (_, at, q) in ways) if (CanPlaceWall(player, kind, at, q, out _, false, false)) { p = new(at.x, p.y, at.z); turn = q; return true; }
                if (ways.Count > 0) { p = new(ways[0].at.x, p.y, ways[0].at.z); turn = ways[0].turn; return true; }
            }
            Fit(kind, ref p, ref turn); return false; bool Wooden(Vector2Int s) => BuildingOn(s) is { } b && Replaces(player, kind, b);
        }

        /// <summary>Marks out a whole line, as much of it as there is stone or wood for. Pieces that cannot stand are left out.</summary>
        public List<Building> PlaceWall(Player player, BuildingKind kind, Vector3 a, Vector3 b, bool late = false, bool clear = false) => InfoOf(kind).Part != WallPart.Piece ? new() : PlaceWall(player, kind, WallLine(player, kind, a, b, late, clear));
        public List<Building> PlaceWall(Player player, BuildingKind kind, IEnumerable<WallSpot> line)
        {
            var made = new List<Building>(); holding = true; try { foreach (var s in line) if (!s.Stands && s.Problem == null && player.Stock.Pay(InfoOf(kind).Cost)) made.Add(RaiseWall(player, kind, s.At, Quaternion.identity, s.At.y)); } finally { holding = false; } Join(); return made;
        }
        /// <summary>One gate or tower, at the best place near a point.</summary>
        public Building PlaceGate(Player player, BuildingKind kind, Vector3 p, Quaternion turn, bool clear = false, bool flip = false) { SnapToWall(player, kind, ref p, ref turn, flip); return PutGate(player, kind, p, turn, clear); }
        /// <summary>The same exactly here.</summary>
        public Building PutGate(Player player, BuildingKind kind, Vector3 p, Quaternion turn, bool clear = false) { Fit(kind, ref p, ref turn); return InfoOf(kind).Part is WallPart.Gate or WallPart.Tower && CanPlaceWall(player, kind, p, turn, out _, clear) && player.Stock.Pay(InfoOf(kind).Cost) ? RaiseWall(player, kind, p, turn) : null; }

        /// <summary>Builds without asking for the cost. What it replaces goes away and gives back what it was worth.</summary>
        Building RaiseWall(Player player, BuildingKind kind, Vector3 p, Quaternion turn, float? at = null)
        {
            var info = InfoOf(kind); var foot = FootOf(kind, p, turn); float level = at ?? WallLevel(kind, p, turn); bool held = holding; holding = true; foreach (var b in Squares(kind, p, turn).Select(BuildingOn).Where(b => b is not null).Distinct().ToList())
                if (Replaces(player, kind, b)) { if (at == null && info.Part == WallPart.Tower) level = Mathf.Max(level, b.transform.position.y); player.Stock.Refund(b.Info.Cost * (b.Complete ? b.Life : 1)); Dissolve(b); }
            p.y = level; if (!IsReplica) for (int i = Nodes.Count - 1; i >= 0; i--) if (Nodes[i] is { } n && !n.Owner && foot.Distance(n.Position) < (n.Kind == ResourceKind.Wood || n.IsCarcass ? 1.6f : n.Radius + .3f)) n.Remove();
            ClearScenery(d => foot.Distance(d.Position) < .9f + d.Room); if (info.Part == WallPart.Gate) Grade(kind, p, turn, level);
            var made = Spawn<Building>(info.Name, player, p); made.transform.rotation = turn; made.Setup(kind); made.Block(true); holding = held; Join(); MakeRoom(made); Echo?.Born(made, level); return made;
        }
        /// <summary>A building goes away without a fight, because something else takes its place or nobody wants it any more.</summary>
        void Dissolve(Building b) { b.Owner.Entities.Remove(b); everyone.Remove(b.Id); b.Fall(); Echo?.Razed(b); b.Vanish(); Destroy(b.gameObject); }
        internal void Raze(Building b) { if (!b) return; Sounds.At(b.OfStone ? "fallstone" : "fallwood", b.transform.position, .6f); if (b.Shown) Effects.Dust(b.transform.position, b.Foot.X, 8, 1.8f); var owner = b.Owner; Dissolve(b); owner.Recount(); }
        /// <summary>Tears down one of your own buildings. Half of what it cost comes back, and more while it is still being built.</summary>
        public bool Demolish(Building b)
        {
            if (!b.Here() || b.Kind == BuildingKind.Hearth) return false; b.Owner.Stock.Refund(b.Info.Cost * (b.Complete ? b.Life * .5f : 1 - b.Progress * .5f)); Sounds.At(b.OfStone ? "fallstone" : "fallwood", b.transform.position, .6f); if (b.Shown) Effects.Dust(b.transform.position, b.Foot.X, 16, 2.4f); var owner = b.Owner; Dissolve(b); owner.Recount(); return true;
        }
        /// <summary>The wall or gate that a footprint belongs to.</summary>
        public Building WallOf(Footprint f) { if (f != null) foreach (var p in Players) if (f.Side == p.Index) foreach (var b in p.Buildings) if (b.Is(f)) return b; return null; }

        // ---------- walking on top ----------
        /// <summary>Pieces one can walk to from the top of this one. The way also leads through towers.</summary>
        IEnumerable<Building> TopsBeside(Building b)
        {
            if (!b.IsWall) yield break; foreach (var s in Squares(b.Kind, b.transform.position, b.transform.rotation)) if (Joint(b.Owner, s) == b) for (int k = 0; k < 8; k++) if (Joint(b.Owner, s + Raster.Around[k]) is { } o && o != b && o.Complete && (o.Info.Walk > 0 || o.Info.Part == WallPart.Tower) && Mathf.Abs(o.transform.position.y - b.transform.position.y) < 2.2f && Meet(s, k)) yield return o;
        }
        /// <summary>Where the ways on top of two neighbours meet.</summary>
        internal Vector3 Between(Building a, Building b) { foreach (var s in Squares(a.Kind, a.transform.position, a.transform.rotation)) if (Joint(a.Owner, s) == a) for (int k = 0; k < 8; k++) if (Joint(b.Owner, s + Raster.Around[k]) == b && Meet(s, k)) return (Raster.Middle(s) + Raster.Middle(s + Raster.Around[k])) / 2; return b.Foot.Center; }
        /// <summary>Does the wall go on from this square to that neighbour?</summary>
        bool Meet(Vector2Int s, int k) => (k & 1) == 0 || !squares.ContainsKey(s + Raster.Around[k - 1]) && !squares.ContainsKey(s + Raster.Around[k + 1 & 7]);
        [Unsaved] readonly Queue<Building> chain = new(); [Unsaved] readonly Dictionary<Building, Building> cameFrom = new();
        /// <summary>All pieces from one wall to another without coming down. Empty when there is no such way.</summary>
        public List<Building> AlongTheTop(Building from, Building to)
        {
            var way = new List<Building>(); chain.Clear(); cameFrom.Clear(); chain.Enqueue(from); cameFrom[from] = null; while (chain.Count > 0) { var b = chain.Dequeue(); if (b == to) { for (var x = to; x; x = cameFrom[x]) way.Add(x); way.Reverse(); break; } foreach (var o in TopsBeside(b)) if (cameFrom.TryAdd(o, b)) chain.Enqueue(o); } return way;
        }
        /// <summary>The closest piece with a free place, starting from the one that was asked for.</summary>
        public Building FreeWall(Unit u, Building near, Vector3 at, List<Building> without)
        {
            if (!without.Contains(near) && near.FreePost(u, at) >= 0) return near; Building best = null; float bd = 60; foreach (var b in near.Owner.Buildings) if (b.Info.Walk > 0 && b.Complete && Flat(b.Foot.Center, near.Foot.Center) is var d && d < bd && !without.Contains(b) && b.FreePost(u, at) >= 0) { bd = d; best = b; } return best;
        }
        public Entity TowerTarget(Building tower, TowerArm a)
        {
            Entity best = null; float bd = a.Range; foreach (var side in Sides) if (!side.Allied(tower.Owner)) foreach (var e in side.Entities) if (e is Unit { Present: true } u && (u is not Animal wild || wild.Dangerous)) { float d = Flat(u.transform.position, tower.transform.position); if (d > a.Range || d < a.Near) continue; d += (u.IsSoldier || u.Class is UnitClass.Siege or UnitClass.Ship ? 0 : 14) - (u.Class == a.BonusAgainst ? 18 : 0); if (d < bd) { bd = d; best = u; } } return best;
        }
    }
}
