using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What is drawn on the ground around buildings: how far they shoot, heal, plant, protect and see, and the flag that shows where new people go.</summary>
    public sealed partial class Controls
    {
        // ---------- how far everything reaches ----------
        static Color Tone(Zone z) => z switch { Zone.Arrows => new(.90f, .47f, .24f), Zone.Weapon => new(.93f, .33f, .18f), Zone.Healing => new(.72f, .88f, .62f), Zone.Repairs => new(.80f, .77f, .70f), Zone.Trees => new(.60f, .80f, .34f), Zone.Water => new(.42f, .70f, .84f), Zone.Hunting => new(.86f, .69f, .40f), Zone.Tavern => new(.88f, .64f, .30f), _ => new(.92f, .90f, .78f) };
        readonly Dictionary<(Zone, bool), Material> tones = new(); readonly List<RangeRing> reach = new(); readonly List<Area> areas = new(), planned = new(); readonly List<(Zone zone, Vector3 at, float far, bool strong)> shown = new(); Entity pointed; float pointedAt; readonly List<(Zone zone, Reach of, bool hole, bool strong, bool joins)> edges = new(); readonly List<Building> bright = new(); readonly List<Reach>[] faint = System.Array.ConvertAll((Zone[])System.Enum.GetValues(typeof(Zone)), _ => new List<Reach>()); readonly int[] crowd = new int[System.Enum.GetValues(typeof(Zone)).Length];
        /// <summary>Every circle that is drawn right now.</summary>
        public IReadOnlyList<(Zone zone, Vector3 at, float far, bool strong)> Ranges => shown;
        void Notice(Entity e) { if (e == pointed) return; pointed = e; pointedAt = Time.unscaledTime; }

        /// <summary>Circles for what is selected, what the mouse rests on and what is just being placed, there together with all others of its sort. The wells are always shown while something is placed, because nothing should stand outside. The circles of the whole town are always there, but faint, unless the player hides them with V.</summary>
        void DrawRanges()
        {
            var me = Game.Human; shown.Clear(); edges.Clear(); bool places = Placing is { } k && k != BuildingKind.Hearth, digs = Placing == BuildingKind.Well;
            if (places)
            {
                Building.AreasOf(Placing.Value, me, null, planned); if (Balance.Buildings[Placing.Value].Part != WallPart.Piece) { var foot = new Footprint(ghostPoint, ghost ? ghost.transform.rotation : Quaternion.identity, Balance.Buildings[Placing.Value], false); foreach (var a in planned) Ring(a, ghostPoint, foot, true, false); }
                foreach (var b in me.Buildings) { Building.AreasOf(b.Kind, me, b, areas); foreach (var a in areas) if (a.Zone == Zone.Water || planned.Exists(p => p.Zone == a.Zone || a.Zone is Zone.Arrows or Zone.Weapon && p.Zone is Zone.Arrows or Zone.Weapon)) Ring(a, b.transform.position, b.Foot, false, true); }
            }
            else
            {
                bright.Clear(); foreach (var e in Selection) if (e is Building b) bright.Add(b); if (pointed is Building h && h.Here() && h.Shown && !bright.Contains(h) && Time.unscaledTime - pointedAt > .3f) bright.Add(h);
                foreach (var b in me.Buildings) { bool strong = bright.Contains(b); if (strong || Settings.Ranges) Around(b, strong); } foreach (var b in bright) if (b.Owner != me) Around(b, true); // always in the same order, so nothing has to be drawn anew that stays the same
                if (Selection.Count == 1 && Selection[0] is Unit { Present: true, Reach: > 6 } u && u.Info.Attack > 0) Ring(new Area(u.Class == UnitClass.Siege ? Zone.Weapon : Zone.Arrows, u.Reach, u.Info.Near), u.transform.position, null, true, false);
            }
            DrawLines(); if (soil && soil.activeSelf != digs) soil.SetActive(digs); if (digs) DrawSoil();
            void Around(Building b, bool strong) { Building.AreasOf(b.Kind, b.Owner, b, areas); foreach (var a in areas) if ((b.Owner == me || a.Zone is Zone.Arrows or Zone.Weapon) && (strong || a.Far < 100)) Ring(a, b.transform.position, b.Foot, strong, Settings.Ranges && b.Owner == me && a.Far < 100); }
        }
        /// <summary>Joins: belongs to the outline of the whole town.</summary>
        void Ring(Area a, Vector3 at, Footprint foot, bool strong, bool joins)
        {
            bool walls = a.Walls && foot != null; var mid = walls ? foot.Center : at; mid.y = 0; var of = new Reach(mid, walls ? foot.Right : Vector3.right, walls ? foot.X : 0, walls ? foot.Z : 0, a.Far, a.Near); One(a.Far, false); if (a.Near > 0) One(a.Near, true); void One(float far, bool hole) { edges.Add((a.Zone, of, hole, strong, joins)); shown.Add((a.Zone, at, far, strong)); }
        }
        /// <summary>Faint circles of one kind that overlap become one outline, so a large town stays easy to read. A strong one belongs to it as well and is drawn on top in full.</summary>
        void DrawLines()
        {
            for (int z = 0; z < faint.Length; z++) { faint[z].Clear(); crowd[z] = 17; } foreach (var l in edges) if (l.joins && !l.hole) { faint[(int)l.zone].Add(l.of); crowd[(int)l.zone] += System.HashCode.Combine(l.of.At, l.of.Right, l.of.X, l.of.Z, l.of.Far, l.of.Near); }
            for (int i = 0; i < edges.Count; i++)
            {
                var (zone, of, hole, strong, _) = edges[i]; if (!tones.TryGetValue((zone, strong), out var paint)) { var c = Tone(zone); c.a = strong ? .92f : .34f; tones[(zone, strong)] = paint = new Material(Game.Assets.Zone); paint.SetColor("_Color", c); if (!strong) paint.SetFloat("_Wide", .065f); }
                if (i == reach.Count) reach.Add(new RangeRing(transform)); reach[i].Show(Game.Map, of, hole, paint, strong ? null : faint[(int)zone], strong ? 0 : crowd[(int)zone]);
            }
            for (int i = edges.Count; i < reach.Count; i++) reach[i].Hide();
        }

        // ---------- where new people go ----------
        Transform flag; LineRenderer trail; Vector3 trailTo, trailFrom;
        /// <summary>At a building the flag stands on the side that looks towards those who come.</summary>
        static Vector3? FlagSpot(Building b) => b.RallyTo.Here() ? b.RallyTo.Foot.Edge(b.transform.position, 1.4f) : b.Flag;
        /// <summary>What new people do there, for the message on the screen.</summary>
        static string FlagNews(Building from, Building to) { var (node, was, at) = (from.RallyNode, from.RallyTo, from.RallyPoint); from.PlantFlag(null, null, to); string s = from.FlagText; from.PlantFlag(node, at, was); return s; }
        /// <summary>The banner of the own people stands where those go who are trained in the selected building, with a line that leads there.</summary>
        void DrawFlag()
        {
            var b = Single<Building>(); Vector3? goal = b && b.Trains.Any() && b.Complete ? FlagSpot(b) : null; if (goal is not { } p) { if (flag && flag.gameObject.activeSelf) { flag.gameObject.SetActive(false); trail.gameObject.SetActive(false); } return; }
            if (!flag) { flag = Game.Assets.Spawn(Game.Human.Civ.Prefix + "Banner", transform, Game.Human).transform; flag.name = "Flag"; flag.localScale = Vector3.one * 1.2f; trail = new GameObject("Way to the flag").AddComponent<LineRenderer>(); trail.transform.SetParent(transform, false); trail.sharedMaterial = good; trail.widthMultiplier = .3f; trail.numCornerVertices = 2; trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trailTo = Vector3.one * 9999; }
            if (!flag.gameObject.activeSelf) { flag.gameObject.SetActive(true); trail.gameObject.SetActive(true); } p.y = Mathf.Max(0, Game.Map.HeightAt(p)); float t = Time.unscaledTime; flag.SetPositionAndRotation(p, Quaternion.Euler(Mathf.Sin(t * 1.3f) * 1.6f, Rig.Yaw + 180 + Mathf.Sin(t * .9f) * 5, Mathf.Sin(t * 1.9f) * 1.8f));
            var from = b.Foot.Edge(p, 1); if (Game.Flat(p, trailTo) < .05f && Game.Flat(from, trailFrom) < .05f) return; trailTo = p; trailFrom = from; int n = Mathf.Clamp(Mathf.CeilToInt(Game.Flat(from, p) / 3), 1, 90); trail.positionCount = n + 1; for (int i = 0; i <= n; i++) { var q = Vector3.Lerp(from, p, i / (float)n); q.y = Mathf.Max(0, Game.Map.HeightAt(q)) + .55f; trail.SetPosition(i, q); }
        }

        // ---------- water in the ground ----------
        Material wet, dry; Mesh ground; GameObject soil; Vector3 soilAt;
        /// <summary>Said while something is placed that no well protects.</summary>
        string Uncovered(Vector3 at) => Game.HasWell(Game.Human, at) ? "" : ". No well nearby";
        /// <summary>While a well is placed, tiles on the ground around it show where there is much water (blue) and where there is little (orange).</summary>
        void DrawSoil()
        {
            const float cell = 3, far = 44; var mid = new Vector3(Mathf.Round(ghostPoint.x / cell) * cell, 0, Mathf.Round(ghostPoint.z / cell) * cell); if (soil && soilAt == mid) return; soilAt = mid;
            if (!soil) { ground = new Mesh { name = "Soil" }; ground.MarkDynamic(); soil = MeshKit.Object("Soil", transform, ground, Vector3.one, wet); var r = soil.GetComponent<Renderer>(); r.sharedMaterials = new[] { wet, dry }; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var v = new List<Vector3>(); var tiles = new[] { new List<int>(), new List<int>() }; int around = Mathf.CeilToInt(far / cell); for (int z = -around; z <= around; z++) for (int x = -around; x <= around; x++)
            {
                var p = mid + new Vector3(x, 0, z) * cell; float rim = Mathf.InverseLerp(far, far * .55f, Game.Flat(p, mid)); if (rim <= 0) continue; p.y = Game.Map.HeightAt(p); if (p.y < .4f || !Game.Fog.IsExplored(p)) continue; float gives = Game.Map.WellAt(p); if (gives == 1) continue; float s = cell * .46f * rim; int i = v.Count;
                for (int c = 0; c < 4; c++) { var q = p + new Vector3(c is 1 or 2 ? s : -s, 0, c > 1 ? s : -s); q.y = Game.Map.HeightAt(q) + .22f; v.Add(q); } tiles[gives > 1 ? 0 : 1].AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            ground.Clear(); ground.SetVertices(v); ground.subMeshCount = 2; ground.SetTriangles(tiles[0], 0); ground.SetTriangles(tiles[1], 1); ground.RecalculateBounds();
        }
    }
}
