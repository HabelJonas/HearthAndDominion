using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>One piece of a planned wall.</summary>
    public struct WallSpot { public Vector3 At; public Quaternion Turn; public float Length; public string Problem; /// <summary>There is such a wall already.</summary>
        public bool Stands; }

    /// <summary>Lines of walls, gates inside of them, and towers where they meet.</summary>
    public sealed partial class Game
    {
        const float Snap = 3.6f, Shallows = -1, JointEnd = 1.6f;
        static BuildingInfo InfoOf(BuildingKind k) => Balance.Buildings[k];
        /// <summary>Corners of a castle, ends of walls and gates, and towers: where a wall can go on.</summary>
        public static IEnumerable<Vector3> JointsOf(Building b)
        {
            if (b.Info.Closes) { yield return b.Joint(0); yield return b.Joint(1); } else if (b.Info.Part == WallPart.Tower) yield return b.Foot.Center; else if (b.Kind == BuildingKind.Castle) for (int i = 0; i < 4; i++) yield return b.Foot.World((i < 2 ? -1 : 1) * (b.Foot.X - 1), (i % 2 == 0 ? -1 : 1) * (b.Foot.Z - 1));
        }
        /// <summary>The joint of this people's walls that is closest to a point.</summary>
        public bool NearJoint(Player player, Vector3 p, float range, out Vector3 joint) { joint = p; bool any = false; foreach (var b in player.Buildings) if (b.IsWall || b.Kind == BuildingKind.Castle) foreach (var j in JointsOf(b)) { float d = Flat(j, p); if (d < range) { range = d; joint = j; any = true; } } joint.y = 0; return any; }

        /// <summary>Divides a line into pieces of about 6 m. Its ends snap to what stands there already.</summary>
        public List<WallSpot> WallLine(Player player, BuildingKind kind, Vector3 a, Vector3 b, bool clear = false)
        {
            a.y = b.y = 0; NearJoint(player, a, Snap, out a); if (NearJoint(player, b, Snap, out var end) && Flat(a, end) > 3) b = end; float d = Flat(a, b); var list = new List<WallSpot>(); if (d < 1) { b = a + Vector3.right * Balance.WallPiece; d = Balance.WallPiece; } var way = (b - a) / d; if (d < 4 && !(end == b && d > 3)) { d = 4; b = a + way * d; }
            int n = Mathf.Clamp(Mathf.RoundToInt(d / Balance.WallPiece), 1, Balance.MostPieces); float l = Mathf.Min(d / n, Balance.WallPiece * 1.5f); var turn = Quaternion.LookRotation(new Vector3(-way.z, 0, way.x)); for (int i = 0; i < n; i++)
            {
                var s = new WallSpot { At = a + way * (l * (i + .5f)), Turn = turn, Length = l }; s.At.y = WallLevel(kind, s.At, turn, l); s.Stands = Standing(player, kind, s); if (!s.Stands && !CanPlaceWall(player, kind, s.At, turn, l, out s.Problem, clear, false)) { } list.Add(s);
            }
            return list;
        }
        /// <summary>A wall of the same kind, or of a stronger one, is here already.</summary>
        static bool Standing(Player player, BuildingKind kind, WallSpot s) { foreach (var b in player.Buildings) if (b.Info.Closes && (b.Kind == kind || !(InfoOf(kind).Stone && !b.Info.Stone)) && Covers(b, s.At, s.Turn, s.Length)) return true; return false; }
        /// <summary>Does this wall stand on the same line, so that a new piece would only repeat it?</summary>
        static bool Covers(Building b, Vector3 at, Quaternion turn, float length) { var l = b.Foot.Inside(at); return Mathf.Abs(l.y) < 1.2f && Mathf.Abs(l.x) < b.Foot.X - length * .2f && Mathf.Abs(Vector3.Dot(b.Foot.Forward, turn * Vector3.forward)) > .95f; }

        /// <summary>Walls follow the ground: every piece stands on the highest spot below it, and its foundation reaches down to the lowest.</summary>
        public float WallLevel(BuildingKind kind, Vector3 at, Quaternion turn, float length) { Ground(at, turn * Vector3.right, length, out _, out float mean, out float max); return Mathf.Max(.25f, max - (InfoOf(kind).Stone ? .5f : .35f), mean); }
        void Ground(Vector3 at, Vector3 along, float length, out float min, out float mean, out float max) { min = 99; max = -99; mean = 0; for (int i = 0; i < 5; i++) { float h = Map.HeightAt(at + along * ((i / 4f - .5f) * length)); min = Mathf.Min(min, h); max = Mathf.Max(max, h); mean += h / 5; } }

        /// <summary>Whether a piece, gate or tower may stand here.</summary>
        /// <param name="pay">Ask for the cost of this one piece as well.</param>
        public bool CanPlaceWall(Player player, BuildingKind kind, Vector3 p, Quaternion turn, float length, out string reason, bool clear = false, bool pay = true)
        {
            var info = InfoOf(kind); if (length <= 0) length = info.Foot.x * 2; reason = WhyNot(player, kind); if (reason != null) return false; if (pay && !player.Stock.Has(info.Cost)) reason = "Not enough resources"; else if (!Knows(player, p)) reason = "Unexplored"; else if (!Settled(player, p)) reason = "Bring villagers to this island first"; if (reason != null) return false;
            Ground(p, turn * Vector3.right, length, out float min, out _, out float max); if (info.Part == WallPart.Piece ? min < -3.4f || max < Shallows : min < (info.Part == WallPart.Gate ? .5f : Shallows)) { reason = "Too deep"; return false; } if (max - min > (info.Part == WallPart.Gate ? 2.4f : info.Stone ? 4.6f : 2.6f)) { reason = "Too steep"; return false; }
            var foot = new Footprint(p, turn, info, true, info.Closes ? length : 0); foreach (var o in Players) foreach (var b in o.Buildings) if (Flat(b.transform.position, p) < b.Info.Radius * 1.6f + length + 4 && Collides(player, kind, foot, b) is { } why) { reason = why; return false; }
            if (!clear && WallObstacles(foot) > 0) { reason = "Resources are in the way"; return false; }
            foreach (var r in Relics) if (!r.Home && !r.Carrier && foot.Distance(r.transform.position) < 2.5f) { reason = "A holy place is in the way"; return false; } return true;
        }
        int WallObstacles(Footprint foot) { int count = 0; foreach (var n in Nodes) if (n.Kind != ResourceKind.Wood && !n.IsCarcass && !n.Owner && foot.Distance(n.Position) < n.Radius + .3f) count++; return count; }

        string Collides(Player player, BuildingKind kind, Footprint foot, Building b)
        {
            const string close = "Too close to another building"; var part = InfoOf(kind).Part; var their = b.Info.Part; bool mine = b.Owner == player; if (b.Kind == BuildingKind.Hearth && Flat(b.transform.position + b.transform.forward * 24, foot.Center) < 14) return "The landing of your Hearth must stay free";
            if (mine && b.Info.Closes && Replaces(kind, foot, b)) return null; if (!foot.Overlaps(b.Foot, their == WallPart.None ? .35f : 0)) return null; if (b.Kind == BuildingKind.Castle && part == WallPart.Piece) return foot.Overlaps(b.Foot, 0, 2.4f) ? close : null; if (their == WallPart.None) return close;
            if (part == WallPart.Tower && their == WallPart.Tower) return close; if (part == WallPart.Tower || their == WallPart.Tower) { var (line, spot) = part == WallPart.Tower ? (b.Foot, foot.Center) : (foot, b.Foot.Center); var l = line.Inside(spot); return Mathf.Abs(l.y) < 1.3f && Mathf.Abs(Mathf.Abs(l.x) - line.X) < 1.3f ? null : close; } // towers belong on the joints
            Ends(foot, out var a1, out var a2); Ends(b.Foot, out var b1, out var b2); return Apart(a1, a2, b1, b2) < .75f ? "Another wall is in the way" : null;
        }
        /// <summary>The line in the middle of a wall, without the parts where it may touch others.</summary>
        static void Ends(Footprint f, out Vector2 a, out Vector2 b) { float x = Mathf.Max(.2f, f.X - JointEnd); Vector3 p = f.World(-x, 0), q = f.World(x, 0); a = new(p.x, p.z); b = new(q.x, q.z); }
        static float Apart(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            static float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x); static float To(Vector2 p, Vector2 q, Vector2 r) => (r - (p + (q - p) * Mathf.Clamp01(Vector2.Dot(r - p, q - p) / Mathf.Max(1e-5f, (q - p).sqrMagnitude)))).magnitude;
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0 ? 0 : Mathf.Min(To(a, b, c), To(a, b, d), To(c, d, a), To(c, d, b));
        }
        /// <summary>Gates take the place of the pieces they cover, and a wall of stone that of a palisade.</summary>
        static bool Replaces(BuildingKind kind, Footprint foot, Building b)
        {
            var part = InfoOf(kind).Part; if (b.Info.Part != WallPart.Piece && !(part == WallPart.Gate && b.Info.Part == WallPart.Gate && InfoOf(kind).Stone && !b.Info.Stone)) return false; if (part == WallPart.Tower || part == WallPart.Piece && !(InfoOf(kind).Stone && !b.Info.Stone)) return false;
            var l = foot.Inside(b.Foot.Center); return Mathf.Abs(l.y) < 1.3f && Mathf.Abs(l.x) < foot.X - .3f && Mathf.Abs(Vector3.Dot(b.Foot.Forward, foot.Forward)) > .96f;
        }

        /// <summary>Finds the best place for a gate or tower near a point: gates fill two pieces of a straight wall, towers stand on the joints.</summary>
        public bool SnapToWall(Player player, BuildingKind kind, ref Vector3 p, ref Quaternion turn, out float length)
        {
            var part = InfoOf(kind).Part; length = 0; if (part == WallPart.Tower)
            {
                if (!NearJoint(player, p, 5, out var j)) return false; Vector3 along = default; foreach (var b in player.Buildings) if (b.Info.Closes) for (int i = 0; i < 2; i++) if (Flat(b.Joint(i), j) < 1.2f) along += Vector3.Dot(along, b.Foot.Right) < 0 ? -b.Foot.Right : b.Foot.Right; p = j; if (along.sqrMagnitude > .1f) turn = Facing(player, p, along); return true;
            }
            if (part != WallPart.Gate) return false; Building one = null; float bd = 7; foreach (var b in player.Buildings) if (b.Info.Part == WallPart.Piece && b.Foot.Distance(p) is var d && d < bd) { bd = d; one = b; } if (!one) return false;
            float lean = one.Foot.Inside(p).x; for (int pass = 0; pass < 2; pass++)
            {
                int end = lean > 0 == (pass == 0) ? 1 : 0; foreach (var b in player.Buildings) if (b != one && b.Info.Part == WallPart.Piece && Mathf.Abs(Vector3.Dot(b.Foot.Right, one.Foot.Right)) > .985f) for (int i = 0; i < 2; i++) if (Flat(b.Joint(i), one.Joint(end)) < .8f)
                        {
                            Vector3 from = one.Joint(1 - end), to = b.Joint(1 - i); length = Flat(from, to); if (length is < 9 or > 16) continue; p = (from + to) / 2; turn = Facing(player, p, to - from); return true;
                        }
            }
            length = 0; return false;
        }
        /// <summary>The front looks away from home.</summary>
        static Quaternion Facing(Player player, Vector3 p, Vector3 along) { var f = new Vector3(-along.z, 0, along.x).normalized; if (player.Home && Vector3.Dot(f, p - player.Home.transform.position) < 0) f = -f; return Quaternion.LookRotation(f); }

        /// <summary>Marks out a whole line, as much of it as there is stone or wood for. Pieces that cannot stand are left out.</summary>
        public List<Building> PlaceWall(Player player, BuildingKind kind, Vector3 a, Vector3 b, bool clear = false)
        {
            var made = new List<Building>(); if (InfoOf(kind).Part != WallPart.Piece) return made; foreach (var s in WallLine(player, kind, a, b, clear)) if (!s.Stands && s.Problem == null && CanPlaceWall(player, kind, s.At, s.Turn, s.Length, out _, clear) && player.Stock.Pay(InfoOf(kind).Cost)) made.Add(RaiseWall(player, kind, s.At, s.Turn, s.Length)); return made;
        }
        /// <summary>One gate or tower, at the best place near a point.</summary>
        public Building PlaceGate(Player player, BuildingKind kind, Vector3 p, Quaternion turn, bool clear = false) { SnapToWall(player, kind, ref p, ref turn, out float length); return InfoOf(kind).Part is WallPart.Gate or WallPart.Tower && CanPlaceWall(player, kind, p, turn, length, out _, clear) && player.Stock.Pay(InfoOf(kind).Cost) ? RaiseWall(player, kind, p, turn, length) : null; }

        /// <summary>Builds without asking for the cost. What it replaces goes away and gives back what it was worth.</summary>
        Building RaiseWall(Player player, BuildingKind kind, Vector3 p, Quaternion turn, float length, float? at = null)
        {
            var info = InfoOf(kind); float l = length > 0 ? length : info.Foot.x * 2, level = at ?? WallLevel(kind, p, turn, l); if (info.Part == WallPart.Tower && at == null) foreach (var b in player.Buildings) if (b.Info.Closes && b.Foot.Distance(p) < 1.5f) level = Mathf.Max(level, b.transform.position.y); p.y = level; var foot = new Footprint(p, turn, info, true, info.Closes ? l : 0);
            foreach (var b in player.Buildings.ToList()) if (b.Info.Closes && Replaces(kind, foot, b)) { player.Stock.Refund(b.Info.Cost * (b.Complete ? b.Life : 1)); Dissolve(b); }
            for (int i = Nodes.Count - 1; i >= 0; i--) if (Nodes[i] is { } n && !n.Owner && foot.Distance(n.Position) < (n.Kind == ResourceKind.Wood || n.IsCarcass ? 1.6f : n.Radius + .3f)) n.Remove();
            for (int i = decor.Count - 1; i >= 0; i--) if (foot.Distance(decor[i].what.Position) < .9f) { World.Forest.Remove(decor[i].handle); decor.RemoveAt(i); }
            var made = Spawn<Building>(info.Name, player, p); made.transform.rotation = turn; made.Setup(kind, length); made.Block(true); MakeRoom(made); Echo?.Born(made, level); return made;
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
        /// <summary>Pieces one can walk to from the top of this one.</summary>
        IEnumerable<Building> TopsBeside(Building b) { foreach (var o in b.Owner.Buildings) if (o != b && o.Complete && o.Info.Walk > 0 && Flat(o.Foot.Center, b.Foot.Center) < o.Foot.X + b.Foot.X + 1 && Mathf.Abs(o.transform.position.y - b.transform.position.y) < 2.2f) for (int i = 0; i < 4; i++) if (Flat(o.Joint(i & 1), b.Joint(i >> 1)) < 1) { yield return o; break; } }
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
            Entity best = null; float bd = a.Range; foreach (var side in Sides) if (side != tower.Owner) foreach (var e in side.Entities) if (e is Unit { Present: true } u && (u is not Animal wild || wild.Dangerous)) { float d = Flat(u.transform.position, tower.transform.position); if (d > a.Range || d < a.Near) continue; d += (u.IsSoldier || u.Class is UnitClass.Siege or UnitClass.Ship ? 0 : 14) - (u.Class == a.BonusAgainst ? 18 : 0); if (d < bd) { bd = d; best = u; } } return best;
        }
    }
}
