using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The squares on the ground while something is placed: which ones it will cover, and what is in the way.</summary>
    public sealed partial class Controls
    {
        Material grid, free, taken, refused; Mesh squares; GameObject board; int boardLook; float nextBoard; readonly HashSet<Vector2Int> plot = new(), full = new();
        readonly List<Vector3> corners = new(); readonly List<Color32> strength = new(); readonly List<int>[] faces = { new(), new(), new(), new() };
        /// <summary>How many squares are drawn around what is placed.</summary>
        const int Margin = 6;
        /// <summary>The squares that would be covered, and all of those around that are not free.</summary>
        public IReadOnlyCollection<Vector2Int> Plot => plot; public IReadOnlyCollection<Vector2Int> Full => full;

        void DrawSquares()
        {
            bool shows = Placing is { } k && (k != BuildingKind.Hearth || ghost) && (Balance.Buildings[k].Part != WallPart.Piece || spots.Count > 0); if (board && board.activeSelf != shows) board.SetActive(shows); if (!shows) { plot.Clear(); full.Clear(); boardLook = 0; return; }
            var kind = Placing.Value; plot.Clear(); bool wall = Balance.Buildings[kind].Part == WallPart.Piece; if (wall) foreach (var s in spots) plot.Add(s.Square); else if (kind == BuildingKind.Hearth && !ghostValid) { board?.SetActive(false); return; } else { var t = ghost.transform; foreach (var s in Game.Squares(kind, t.position, t.rotation)) plot.Add(s); }
            int look = System.HashCode.Combine(kind, ghostValid, wall ? payable : 0, plot.Count); foreach (var s in plot) look = look * 31 + s.x * 7919 + s.y; if (look == boardLook && Time.unscaledTime < nextBoard) return; boardLook = look; nextBoard = Time.unscaledTime + .4f;
            if (!board)
            {
                Material Tone(Color c) { var m = new Material(Game.Assets.Zone); m.SetColor("_Color", c); m.SetFloat("_Wide", 0); return m; }
                grid = Tone(new Color(.96f, .93f, .80f, .30f)); free = Tone(new Color(.42f, .86f, .40f, .42f)); refused = Tone(new Color(.95f, .24f, .16f, .52f)); taken = Tone(new Color(.92f, .36f, .20f, .20f)); squares = new Mesh { name = "Squares", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; squares.MarkDynamic(); board = MeshKit.Object("Squares", transform, squares, Vector3.one, grid); var r = board.GetComponent<Renderer>(); r.sharedMaterials = new[] { grid, free, taken, refused }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Vector2Int low = new(int.MaxValue, int.MaxValue), high = new(int.MinValue, int.MinValue); foreach (var s in plot) { low = Vector2Int.Min(low, s); high = Vector2Int.Max(high, s); } if (wall && spots.Count > 0) low = high = spots[^1].Square; low -= Vector2Int.one * Margin; high += Vector2Int.one * Margin;
            full.Clear(); Game.Occupied(Placing.Value, low, high, full); corners.Clear(); strength.Clear(); foreach (var f in faces) f.Clear(); float span = (high.x - low.x + high.y - low.y) / 4f + .5f; var mid = (Raster.Middle(low) + Raster.Middle(high)) / 2; bool wrong = !ghostValid && !wall; if (wrong) foreach (var s in plot) if (full.Contains(s)) { wrong = false; break; } // nothing in the way, but something else is wrong with this place
            for (int z = low.y; z <= high.y; z++) for (int x = low.x; x <= high.x; x++)
            {
                var s = new Vector2Int(x, z); var p = Raster.Middle(s); if (!Game.Fog.IsExplored(p) || Game.Map.HeightAt(p) < -1.5f) continue; float rim = Mathf.Clamp01((1 - (p - mid).magnitude / (span * Raster.Side)) * 2.2f); bool mine = plot.Contains(s), no = full.Contains(s); if (rim > 0) Outline(p, rim);
                if (mine && !wall) Tile(p, wrong || no ? 3 : 1, 1); else if (no && !mine && rim > 0) Tile(p, 2, rim);
            }
            if (wall) { int left = payable; foreach (var s in spots) if (!s.Stands) Tile(Raster.Middle(s.Square), s.Problem != null || left-- <= 0 ? 3 : 1, 1); }
            squares.Clear(); squares.SetVertices(corners); squares.SetNormals(new Vector3[corners.Count]); squares.SetColors(strength); squares.subMeshCount = 4; for (int i = 0; i < 4; i++) squares.SetTriangles(faces[i], i); squares.RecalculateBounds(); if (!board.activeSelf) board.SetActive(true);
        }
        /// <summary>A filled square that follows the ground, in four parts.</summary>
        void Tile(Vector3 p, int face, float strong)
        {
            const float half = Raster.Side / 2 - .1f; for (int z = 0; z < 2; z++) for (int x = 0; x < 2; x++) Quad(p + new Vector3((x - 1) * half, 0, (z - 1) * half), new Vector3(half, 0, 0), new Vector3(0, 0, half), face, strong, .14f);
        }
        void Outline(Vector3 p, float strong)
        {
            const float half = Raster.Side / 2, wide = .06f; for (int i = 0; i < 4; i++) for (int part = 0; part < 2; part++) { Vector3 way = Raster.Turn(i * 2) * Vector3.forward, across = new(way.z, 0, -way.x); Quad(p + across * (half - wide) + way * ((part - 1) * half), across * wide, way * half, 0, strong, .12f); }
        }
        void Quad(Vector3 at, Vector3 right, Vector3 ahead, int face, float strong, float above)
        {
            int n = corners.Count; var c = new Color32(255, 255, 255, (byte)(255 * strong)); for (int i = 0; i < 4; i++) { var q = at + (i is 1 or 2 ? right : Vector3.zero) + (i > 1 ? ahead : Vector3.zero); q.y = Mathf.Max(0, Game.Map.HeightAt(q)) + above; corners.Add(q); strength.Add(c); }
            var f = faces[face]; f.Add(n); f.Add(n + 2); f.Add(n + 1); f.Add(n); f.Add(n + 3); f.Add(n + 2);
        }
    }

    public sealed partial class Game
    {
        /// <summary>All squares in a rectangle on which this cannot be built, because something stands there or because it is too low.</summary>
        internal void Occupied(BuildingKind kind, Vector2Int low, Vector2Int high, HashSet<Vector2Int> full)
        {
            bool wall = InfoOf(kind).Part != WallPart.None, shore = Balance.AtShore(kind) || kind == BuildingKind.Hearth; for (int z = low.y; z <= high.y; z++) for (int x = low.x; x <= high.x; x++) { var s = new Vector2Int(x, z); if (BuildingOn(s) is { } b ? !(wall && Replaces(Human, kind, b)) : PierOn(s) is not null || !shore && Map.HeightAt(Raster.Middle(s)) < (wall ? Shallows : 1)) full.Add(s); }
            Vector3 a = Raster.Middle(low), c = Raster.Middle(high); foreach (var n in Nodes) if (n.Kind != ResourceKind.Wood && !n.IsCarcass && !n.Owner && n.Position.x > a.x - 5 && n.Position.z > a.z - 5 && n.Position.x < c.x + 5 && n.Position.z < c.z + 5) { float far = n.Radius + (wall ? .3f : .6f); var at = Raster.At(n.Position); for (int z = -2; z <= 2; z++) for (int x = -2; x <= 2; x++) { var s = at + new Vector2Int(x, z); var d = n.Position - Raster.Middle(s); if (new Vector2(Mathf.Max(0, Mathf.Abs(d.x) - Raster.Side / 2), Mathf.Max(0, Mathf.Abs(d.z) - Raster.Side / 2)).magnitude < far) full.Add(s); } }
        }
    }
}
