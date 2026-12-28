using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HearthAndDominion
{
    /// <summary>What the next left click means.</summary>
    public enum Aim { None, AttackMove, Land, Blessing }

    /// <summary>Turns mouse and keyboard into selections and commands for the human player.</summary>
    public sealed partial class Controls : MonoBehaviour
    {
        public Game Game; public RtsCamera Rig; public Hud Hud;
        public readonly List<Entity> Selection = new();
        public ResourceNode SelectedNode { get; private set; }
        public BuildingKind? Placing { get; private set; }
        public string PlacementHint { get; private set; }
        public Rect? DragBox { get; private set; }
        public string HoverText { get; private set; }
        public Aim Aiming { get; private set; } Blessing aimed; GameObject aimRing; readonly Entity[][] groups = new Entity[9][]; float lastClick; Entity lastClicked;

        Camera view; Vector2 pressedAt; bool pressed; GameObject ghost; Material good, bad, ring, allyRing, enemyRing, nodeRing; Vector3 ghostPoint; int spin = -1; bool flips, late; bool ghostValid; HearthSite ghostSite; bool shoreFound; Vector3 shore; Quaternion shoreTurn; Vector3 lastSearch = Vector3.one * 9999; int cleared; float hoverTimer, markerAge = 9;
        readonly List<(GameObject go, Transform target)> rings = new(); GameObject marker;

        void Start()
        {
            view = Rig.GetComponent<Camera>(); Material Tint(Color c, Material of = null) { var m = new Material(of ? of : Game.Assets.Overlay); m.SetColor("_Color", c); return m; }
            good = Tint(new Color(.42f, .92f, .40f, .78f), Game.Assets.Ghost); bad = Tint(new Color(1, .20f, .13f, .78f), Game.Assets.Ghost); ring = Tint(new Color(.93f, .84f, .62f, .85f)); enemyRing = Tint(new Color(.92f, .24f, .16f, .85f)); allyRing = Tint(new Color(.50f, .80f, .56f, .85f)); wet = Tint(new Color(.16f, .58f, 1, .4f)); dry = Tint(new Color(1, .55f, .12f, .36f)); nodeRing = Tint(new Color(.66f, .84f, .86f, .8f));
            marker = Disc("Order Marker", 1.2f, .45f, ring); marker.SetActive(false);
            Game.Noting += Note; if (Game.Running) Begin(); else Game.Started += Begin;
        }
        void OnDestroy() { if (ground) Destroy(ground); if (Game) { Game.Started -= Begin; Game.Noting -= Note; } }
        void Begin()
        {
            Selection.Clear(); if (Game.Outlook is not { } o) { Entity first = Game.Human.Home ? Game.Human.Home : Game.Human.Ship ? Game.Human.Ship : Game.Human.Entities.FirstOrDefault(e => e.Here()); if (first) { Rig.Focus(first.transform.position, true); Select(first); } return; }
            Rig.Look(o.Yaw, o.Distance, o.Tilt); Rig.Focus(o.Pivot, true); for (int i = 0; i < groups.Length; i++) groups[i] = o.Groups?[i]?.Where(e => e).ToArray(); Select(o.Selection.ToArray());
        }
        /// <summary>For saved games: where the camera looks, who is selected, and the groups.</summary>
        void Note(Outlook o) { o.Pivot = Rig.Pivot; o.Yaw = Rig.Yaw; o.Distance = Rig.Distance; o.Tilt = Rig.Tilt; o.Selection.AddRange(Selection); o.Groups = groups; }

        GameObject Disc(string name, float radius, float width, Material m) { var go = MeshKit.Object(name, transform, MeshKit.Ring(radius, width), Vector3.one, m); go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go; }

        // ---------- selection ----------
        public void Select(params Entity[] entities) { Selection.Clear(); Selection.AddRange(entities.Where(e => e.Here())); SelectedNode = null; StopAiming(); RefreshRings(); }
        /// <summary>Whoever is gone is no longer selected. The display asks for this as well, because nothing says which of the two comes first in a picture.</summary>
        public void Tidy() { if (Selection.RemoveAll(e => !e.Here()) > 0) RefreshRings(); }
        public void Select(ResourceNode node) { Selection.Clear(); SelectedNode = node; StopAiming(); RefreshRings(); }
        public T Single<T>() where T : Entity => Selection.Count == 1 && Selection[0] is T t && t.Owner == Game.Human ? t : null;
        public IEnumerable<T> Own<T>() where T : Entity => Selection.OfType<T>().Where(e => e.Here() && e.Owner == Game.Human);
        public IEnumerable<Villager> SelectedVillagers => Own<Villager>();
        public void Keep(System.Func<Entity, bool> which) => Select(Selection.Where(which).ToArray());

        void RefreshRings()
        {
            foreach (var r in rings) if (r.go) Destroy(r.go); rings.Clear();
            foreach (var e in Selection) rings.Add((Disc("Selection", e.Size + .3f, Mathf.Clamp(e.Size * .07f, .25f, .7f), e.Owner == Game.Human ? ring : e.Owner.Allied(Game.Human) ? allyRing : enemyRing), e.transform));
            if (SelectedNode) rings.Add((Disc("Selection", SelectedNode.Radius + 1f, .3f, nodeRing), SelectedNode.transform));
        }

        public void SelectIdleVillager()
        {
            var idle = Game.Human.Villagers.Where(v => v.IsIdle && !v.IsHunter).ToList(); if (idle.Count == 0) return;
            int i = Selection.Count == 1 && Selection[0] is Villager c ? idle.IndexOf(c) : -1; var next = idle[(i + 1) % idle.Count]; Select(next); Sounds.Greet(Selection); Rig.Focus(next.transform.position);
        }
        public void SelectHearth() { Entity e = Game.Human.Home ? Game.Human.Home : Game.Human.Ship; if (e.Here()) { Select(e); Sounds.Greet(Selection); Rig.Focus(e.transform.position); } }
        public void SelectArmy() { var all = Game.Human.Soldiers.Where(s => s.Present).Cast<Entity>().ToArray(); if (all.Length == 0) { Hud.Refuse("You have no troops yet."); return; } Select(all); Sounds.Greet(Selection); }
        bool OnScreen(Entity e) { var s = view.WorldToScreenPoint(e.transform.position); return s.z > 0 && s.x > 0 && s.y > 0 && s.x < Screen.width && s.y < Screen.height; }
        void SelectAlike(Entity e) => Select(Game.Human.Entities.Where(o => o.Here() && OnScreen(o) && (e is Unit a ? o is Unit b && a.Kind == b.Kind : o is Building c && e is Building d && c.Kind == d.Kind)).ToArray());

        // ---------- aiming ----------
        public void StartAiming(Aim aim, Blessing blessing = default)
        {
            StopPlacing(); Aiming = aim; aimed = blessing; if (aimRing) Destroy(aimRing); float r = aim == Aim.Blessing ? Balance.Blessings[blessing].Radius : 1.6f; aimRing = Disc("Aim", r, Mathf.Clamp(r * .06f, .5f, 1.4f), aim == Aim.Land ? good : enemyRing); aimRing.SetActive(false);
        }
        public void StopAiming() { Aiming = Aim.None; if (aimRing) Destroy(aimRing); if (Placing == null) PlacementHint = null; }
        void UpdateAim(Vector2 mouse, bool overUi, Mouse m, bool queue)
        {
            bool hit = GroundPoint(mouse, out var p) && !overUi; aimRing.SetActive(hit); if (hit) { p.y = Mathf.Max(0, p.y) + .5f; aimRing.transform.position = p; } PlacementHint = Aiming switch { Aim.AttackMove => "Click where to march. Your troops attack everything on the way", Aim.Land => "Click on land where your troops go ashore", _ => $"Click where to call {Balance.Blessings[aimed].Name}" };
            if (m.rightButton.wasPressedThisFrame) { StopAiming(); return; } if (!m.leftButton.wasPressedThisFrame || !hit) return; p.y = 0;
            switch (Aiming)
            {
                case Aim.AttackMove: Pick(mouse, out var e, out _, true); if (e && !e.Owner.Allied(Game.Human)) Command(e, null, p, false, queue); else { March(Own<Fighter>().Cast<Unit>().ToList(), p, true, queue); ShowMarker(p); } break;
                case Aim.Land: LandTroops(Own<Ship>(), p, queue); break;
                case Aim.Blessing: if (!Game.Fog.IsExplored(p)) { Hud.Refuse("Choose a place you have seen."); return; } if (Game.Orders.Cast(aimed, p)) Hud.Toast($"{Balance.Blessings[aimed].Name}!"); else if (Game.WhyNot(Game.Human, aimed) is { } why) Hud.Refuse(why + "."); else return; break;
            }
            StopAiming();
        }

        // ---------- placement ----------
        public void StartPlacing(BuildingKind kind)
        {
            StopPlacing(); StopAiming(); if (Game.WhyNot(Game.Human, kind) is { } why && kind != BuildingKind.Hearth) { Hud.Refuse(why + "."); return; } if (!Game.Human.Stock.Has(Balance.Buildings[kind].Cost)) { Hud.Refuse("Not enough resources."); return; }
            Placing = kind; spots.Clear(); lineFrom = null; spin = -1; flips = late = false; lastSearch = Vector3.one * 9999; if (Balance.Buildings[kind].Part == WallPart.Piece) return; ghost = Game.Assets.Spawn(Building.ModelOf(kind, Game.Human.Civ, Game.Human.Age), transform); Paint(false);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void StopPlacing() { Placing = null; PlacementHint = null; if (ghost) Destroy(ghost); foreach (var g in fence) Destroy(g.go); fence.Clear(); foreach (var g in spare.Values) foreach (var (go, _) in g) Destroy(go); spare.Clear(); spots.Clear(); lineFrom = null; }
        /// <summary>Did somebody ask for another direction?</summary>
        static bool Turns => Keyboard.current.rKey.wasPressedThisFrame;

        // ---------- lines of walls ----------
        readonly List<(GameObject go, Renderer[] parts, string look)> fence = new(); readonly Dictionary<string, Stack<(GameObject go, Renderer[] parts)>> spare = new(); List<WallSpot> spots = new(); Vector3? lineFrom; Vector2 lineAt; Vector2Int lineTo; float nextLine; int payable;
        /// <summary>The pieces of the wall that is being drawn right now.</summary>
        public IReadOnlyList<WallSpot> Line => spots;
        /// <summary>Press where the wall begins and let go where it ends, or click both places. It goes straight or at 45 degrees, and when it needs both, R chooses what comes first.</summary>
        void UpdateWall(bool hit, Vector3 p, Vector2 mouse, Mouse m, bool later)
        {
            var kind = Placing.Value; var me = Game.Human; if (m.rightButton.wasPressedThisFrame) { if (lineFrom != null) lineFrom = null; else { StopPlacing(); return; } } bool turned = Turns; if (turned) late = !late; if (!hit) return;
            bool begins = m.leftButton.wasPressedThisFrame && lineFrom == null, ends = lineFrom != null && (m.leftButton.wasPressedThisFrame || m.leftButton.wasReleasedThisFrame && (mouse - lineAt).magnitude > 24); if (begins) { lineFrom = Raster.Middle(Raster.At(p)); lineAt = mouse; }
            var from = lineFrom ?? p; ghostPoint = p; p = Game.Aimed(me, from, p); if (Raster.At(p) != lineTo || Time.unscaledTime > nextLine || begins || ends || turned) { lineTo = Raster.At(p); nextLine = Time.unscaledTime + .25f; spots = Game.WallLine(me, kind, from, p, late); ShowFence(kind); }
            var cost = Balance.Buildings[kind].Cost; int wanted = spots.Count(s => !s.Stands), good = spots.Count(s => !s.Stands && s.Problem == null); string problem = spots.FirstOrDefault(s => s.Problem != null).Problem; var sum = cost * good; string price = string.Join(", ", new[] { (sum.Wood, "wood"), (sum.Stone, "stone"), (sum.Gold, "gold") }.Where(x => x.Item1 > 0).Select(x => $"{x.Item1:0} {x.Item2}"));
            PlacementHint = lineFrom == null ? "Press where the wall begins and drag to where it ends. Right click when you are done" : wanted == 0 ? "A wall stands here already" : good == 0 ? problem : payable < good ? $"{good} pieces, {price}. You can pay for {payable}" : $"{good} {(good == 1 ? "piece" : "pieces")}, {price}{(Bends() ? ". R to bend it the other way" : "")}{(problem != null ? $". Red: {problem.ToLowerInvariant()}" : "")}{Uncovered(p)}";
            if (!ends) return; if (good == 0 || payable == 0) { Hud.Refuse((payable == 0 && good > 0 ? "Not enough resources" : PlacementHint) + "."); lineFrom = null; return; }
            var builders = Builders(p, 1 + good / 10); if (Game.Orders.Wall(kind, from, p, late, builders, later)) { Sounds.Here("place"); Sounds.Told(builders, "build"); if (!gateHint && me.Buildings.Count(b => b.Info.Part == WallPart.Piece) > 16 && !me.Buildings.Any(b => b.Info.Part == WallPart.Gate)) { gateHint = true; Hud.Toast("Remember a gate. Place it on the wall, and it opens for your people."); } } lineFrom = null; nextLine = 0; if (!me.Stock.Has(cost)) StopPlacing();
        }
        bool Bends() { for (int i = 2; i < spots.Count; i++) if (spots[i].Square - spots[i - 1].Square != spots[1].Square - spots[0].Square) return true; return false; }
        bool gateHint;
        void ShowFence(BuildingKind kind)
        {
            var me = Game.Human; var cost = Balance.Buildings[kind].Cost; payable = 999; foreach (var r in Balance.Resources) if (cost[r] > 0) payable = Mathf.Min(payable, Mathf.FloorToInt(me.Stock[r] / cost[r])); int left = payable; string name = Building.ModelOf(kind, me.Civ, me.Age);
            foreach (var (go, parts, look) in fence) { if (!spare.TryGetValue(look, out var kept)) spare[look] = kept = new(); kept.Push((go, parts)); } fence.Clear(); foreach (var s in spots)
            {
                if (s.Stands) continue; string look = name + Building.Look(kind, s.Links, s.Square); if (!spare.TryGetValue(look, out var kept) || kept.Count == 0) { var g = Game.Assets.Spawn(look, transform); var all = g.GetComponentsInChildren<Renderer>(); foreach (var r in all) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; if (kept == null) spare[look] = kept = new(); kept.Push((g, all)); }
                var (go, parts) = kept.Pop(); fence.Add((go, parts, look)); if (!go.activeSelf) go.SetActive(true); Building.Stand(s.Links, s.At, me.Home, out _, out int facing); go.transform.SetPositionAndRotation(s.At, Raster.Turn(facing)); bool fine = s.Problem == null && left-- > 0; foreach (var r in parts) r.sharedMaterials = Enumerable.Repeat(fine ? good : bad, r.sharedMaterials.Length).ToArray();
            }
            foreach (var kept in spare.Values) foreach (var (go, _) in kept) if (go.activeSelf) go.SetActive(false);
        }
        /// <summary>Those who are selected, or the ones closest by who have the least to do.</summary>
        List<Villager> Builders(Vector3 near, int count) { var men = SelectedVillagers.Where(v => !v.IsHunter).ToList(); return men.Count > 0 ? men : Game.Human.Villagers.Where(v => v.Present && !v.IsHunter).OrderBy(v => v.IsIdle ? 0 : 1 + v.Errands.Count).ThenBy(v => Game.Flat(v.transform.position, near)).Take(count).ToList(); }

        /// <summary>Gates become a part of the wall below the mouse, whether it is straight or at 45 degrees. Towers stand in its line.</summary>
        void UpdateGate(Vector3 point)
        {
            var me = Game.Human; var kind = Placing.Value; bool gate = Balance.Buildings[kind].Part == WallPart.Gate; ghostPoint = Game.Map.OnGround(point); var away = me.Home ? ghostPoint - me.Home.transform.position : Vector3.forward; away.y = 0; var turn = spin >= 0 ? Raster.Turn(spin) : Raster.Turn(Raster.Quarter(Quaternion.LookRotation(away.sqrMagnitude > 1 ? away : Vector3.forward)) * 2);
            if (Turns) { flips = !flips; if (!snapped) { spin = Raster.Eighth(turn) + (gate ? 1 : 2) & 7; turn = Raster.Turn(spin); } } snapped = Game.SnapToWall(me, kind, ref ghostPoint, ref turn, flips); bool valid = Game.CanPlaceWall(me, kind, ghostPoint, turn, out var reason); ghostPoint.y = Game.WallLevel(kind, ghostPoint, turn); ghost.transform.SetPositionAndRotation(ghostPoint, turn); ghost.transform.localScale = new Vector3(gate && Raster.Leans(turn) ? Balance.GateCorners * Raster.Slant / (Balance.GateSquares * Raster.Side) : 1, 1, 1);
            if (valid != ghostValid) Paint(valid); PlacementHint = !valid ? reason : (gate ? snapped ? "Click to put the gate into this wall. R to turn it around" : "Click to build. On a wall it becomes a part of it. R to rotate" : snapped ? "Click to build the tower into this wall" : "Click to build. It can also stand in the line of a wall") + Uncovered(ghostPoint);
        }
        bool snapped;
        void PlaceShoreGhost(Vector3 point)
        {
            var kind = Placing.Value; var me = Game.Human; if ((point - lastSearch).sqrMagnitude > 1) { lastSearch = point; shoreFound = Game.Map.FindShoreSite(kind, point, 18, out shore, out shoreTurn, (p, q) => Game.CanPlace(me, kind, p, q, out _)) || Game.Map.FindShoreSite(kind, point, 18, out shore, out shoreTurn); }
            ghostPoint = shoreFound ? shore : Game.Map.OnGround(point); if (!shoreFound) Game.Fit(kind, ref ghostPoint, ref shoreTurn); ghost.transform.SetPositionAndRotation(new Vector3(ghostPoint.x, 1.6f, ghostPoint.z), shoreFound ? shoreTurn : Quaternion.identity); string reason = "Must stand right at the shore"; bool valid = shoreFound && Game.CanPlace(me, kind, ghostPoint, shoreTurn, out reason);
            if (valid != ghostValid) Paint(valid); PlacementHint = valid ? "Click to build at this shore" + Uncovered(ghostPoint) : reason;
        }
        void Paint(bool valid) { ghostValid = valid; foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => valid ? good : bad).ToArray(); }

        void UpdateGhost(bool hasPoint, Vector3 point)
        {
            if (!hasPoint) return;
            if (Placing == BuildingKind.Hearth)
            {
                if ((point - lastSearch).sqrMagnitude > 2)
                {
                    lastSearch = point; bool found = Game.Map.FindHearthSite(point, 26, out ghostSite) && Game.Fog.IsExplored(ghostSite.Position); bool near = found && Game.IsHearthNear(ghostSite.Position);
                    if (found) ghost.transform.SetPositionAndRotation(ghostSite.Position, ghostSite.Rotation); else ghost.transform.SetPositionAndRotation(new Vector3(point.x, Mathf.Max(1, point.y), point.z), Quaternion.LookRotation(Vector3.back));
                    Paint(found && !near); PlacementHint = near ? "Too close to another Hearth" : found ? "Click to send your ship and build the Hearth here" : "Find a gentle, explored shore with open water in front";
                }
                return;
            }
            if (Balance.AtShore(Placing.Value)) { PlaceShoreGhost(point); return; } if (Balance.Buildings[Placing.Value].Part != WallPart.None) { UpdateGate(point); return; }
            var kind = Placing.Value; var me = Game.Human; cleared = 0; ghostPoint = Game.Map.OnGround(point); var home = me.Home ? me.Home.transform.position - ghostPoint : Vector3.back; home.y = 0; var turn = Raster.Turn(spin >= 0 ? spin : Raster.Quarter(Quaternion.LookRotation(home.sqrMagnitude > 1 ? home : Vector3.back)) * 2); if (Turns) { spin = Raster.Eighth(turn) + 2 & 7; turn = Raster.Turn(spin); }
            Game.Fit(kind, ref ghostPoint, ref turn); ghostPoint = Game.Map.OnGround(ghostPoint); bool valid = Game.CanPlace(me, kind, ghostPoint, turn, out var reason); if (!valid && Balance.Buildings[kind].Landmark && Game.CanPlace(me, kind, ghostPoint, turn, out _, true)) { valid = true; cleared = Game.InTheWay(kind, ghostPoint, turn); }
            Game.Level(kind, ghostPoint, turn, out float level); ghost.transform.SetPositionAndRotation(new Vector3(ghostPoint.x, level, ghostPoint.z), turn);
            if (valid != ghostValid) Paint(valid); PlacementHint = valid ? cleared > 0 ? $"Click to build. {(cleared == 1 ? "One bush or deposit is" : cleared + " bushes or deposits are")} lost here" : Game.Map.Nav.Seals(Game.FootOf(kind, ghostPoint, turn)) ? "Click to build. It closes the way through here, like a wall" : "Click to build, R to rotate, Shift to add it to the queue and place more" + (kind == BuildingKind.Well ? "." + Hud.WaterHere(Game.Map.WellAt(ghostPoint)) : Uncovered(ghostPoint)) : reason;
        }

        void ConfirmPlacement(bool several)
        {
            if (!ghostValid) { if (PlacementHint != null) Hud.Refuse(PlacementHint + "."); return; }
            if (Placing == BuildingKind.Hearth)
            {
                if (Game.Human.Ship.Here() && Game.Orders.Found(Game.Human.Ship, ghostSite)) { Hud.Toast("Your ship is on its way to found the Hearth."); Sounds.Here("place"); Sounds.Told(new[] { Game.Human.Ship }, "land"); ShowMarker(ghostSite.Position); } else Hud.Refuse("Your ship cannot reach that shore.");
                StopPlacing(); return;
            }
            var info = Balance.Buildings[Placing.Value]; var builders = SelectedVillagers.Where(v => !v.IsHunter).ToList(); if (builders.Count == 0) builders = Game.Human.Villagers.Where(v => v.Present && !v.IsHunter).OrderBy(v => v.IsIdle ? 0 : 1 + v.Errands.Count).ThenBy(v => Game.Flat(v.transform.position, ghostPoint)).Take(info.Landmark ? 4 : 1).ToList();
            if (!Game.Orders.Place(Placing.Value, ghostPoint, ghost.transform.rotation, cleared > 0, builders, several)) return; Sounds.Here("place"); Sounds.Told(builders, "build");
            if (!several || !Game.Human.Stock.Has(info.Cost)) StopPlacing();
        }

        // ---------- picking ----------
        public bool GroundPoint(Vector2 screen, out Vector3 point)
        {
            var ray = view.ScreenPointToRay(screen); point = default; if (ray.direction.y > -.02f) return false;
            float t = Mathf.Max(0, (70 - ray.origin.y) / ray.direction.y), last = t;
            for (int i = 0; i < 400; i++)
            {
                var p = ray.GetPoint(t); float h = Mathf.Max(0, Game.Fog.IsExplored(p) ? Game.Map.HeightAt(p) : 0);
                if (p.y <= h) { for (int k = 0; k < 8; k++) { float mid = (last + t) / 2; var q = ray.GetPoint(mid); if (q.y <= Mathf.Max(0, Game.Map.HeightAt(q))) t = mid; else last = mid; } point = ray.GetPoint(t); return Mathf.Abs(point.x) < IslandMap.Half && Mathf.Abs(point.z) < IslandMap.Half; }
                last = t; t += Mathf.Max(.8f, (p.y - h) * .5f);
            }
            return false;
        }

        void Pick(Vector2 screen, out Entity entity, out ResourceNode node, bool forOrder = false)
        {
            var ray = view.ScreenPointToRay(screen); entity = null; node = null; float best = float.MaxValue;
            foreach (var p in Game.Players.Append(Game.Wild)) foreach (var e in p.Entities)
            {
                if (!e.Shown || !e.Present || (forOrder && e is Unit and not Ship && p == Game.Human && !Own<Monk>().Any()) || !e.Hit(ray, out float d)) continue; // orders go to what stands behind your own people
                if (e is Unit and not Ship) d -= 25; // people win over the tree or house in front of them
                if (d < best) { best = d; entity = e; }
            }
            foreach (var n in Game.Nodes) if (n.TryBounds(out var b)) { b.size = Vector3.Scale(b.size, new Vector3(.7f, .92f, .7f)); if (b.IntersectRay(ray, out float d) && d < best) { best = d; entity = null; node = n; } }
        }

        // ---------- orders ----------
        static string Verb(ResourceNode n) => n.Owner ? $"work at the {n.Owner.Title}" : n.Kind switch { ResourceKind.Wood => "cut wood", ResourceKind.Stone => "mine stone", ResourceKind.Gold => "mine gold", ResourceKind.Water => "draw water", _ => "gather food" };

        void Order(Vector2 screen, bool fight = false, bool queue = false)
        {
            Pick(screen, out var entity, out var node, true); bool ground = GroundPoint(screen, out var point); Command(entity, node, ground ? point : null, fight, queue);
        }

        /// <summary>Everything a right click can mean, depending on who is selected and what lies under the pointer. A queued order starts when everything before it is done.</summary>
        public void Command(Entity entity, ResourceNode node, Vector3? ground, bool fight = false, bool queue = false)
        {
            var me = Game.Human; var land = Own<Unit>().Where(u => u is not Ship).ToList(); var ships = Own<Ship>().ToList(); var building = entity as Building; bool enemy = entity && !entity.Owner.Allied(me) && !entity.Owner.IsWild; if (!node && building && building.Owner == me && building.Source) node = building.Source;
            if (land.Count == 0 && ships.Count == 0) { SetRally(entity, node, ground); return; }
            if (land.Count > 0 && entity is Ship boat && boat.Owner == me)
            {
                int room = boat.Room; var crew = new List<Unit>(); foreach (var u in land.OrderBy(u => Game.Flat(u.transform.position, boat.transform.position))) if (u.Info.People <= room) { room -= u.Info.People; crew.Add(u); }
                if (crew.Count == 0) { Hud.Refuse("There is no room on this ship."); return; } if (!queue) Game.Orders.Approach(boat, crew.Aggregate(Vector3.zero, (s, u) => s + u.transform.position) / crew.Count); foreach (var u in crew) Game.Orders.Give(u, new Errand { Deed = Deed.Board, Who = boat, At = boat.transform.position, Text = "go on board" }, queue); if (crew.Count < land.Count) Hud.Toast($"Room for {crew.Count} of {land.Count}."); ShowMarker(boat.transform.position); return;
            }
            if (enemy || entity is Animal)
            {
                bool any = false; var at = entity.transform.position; string foe = entity.Title.ToLowerInvariant(); foreach (var f in Own<Fighter>()) if (f.Info.Attack > 0 && Game.CanFight(f, entity) || f.Info.Docks && building && building.Info.Walk > 0) { Game.Orders.Give(f, new Errand { Deed = Deed.Attack, Who = entity, At = at, Text = $"attack the {foe}" }, queue); any = true; }
                foreach (var v in SelectedVillagers) if (Game.CanFight(v, entity)) { Game.Orders.Give(v, new Errand { Deed = Deed.Attack, Who = entity, At = at, Text = entity is Animal ? $"hunt the {foe}" : $"fight the {foe}" }, queue); any = true; } foreach (var m in Own<Monk>()) if (entity is Unit target && (queue ? Monk.CanConvert(target) : true) && Game.Orders.Give(m, new Errand { Deed = Deed.Attack, Who = target, At = at, Text = $"preach to the {foe}" }, queue)) any = true;
                if (any) ShowMarker(entity.transform.position); else Hud.Refuse(land.Exists(u => u.Info.Breaks) && !building ? "Rams only break walls and buildings." : land.Exists(u => u.Info.Docks) ? "A siege tower needs a wall of stone to lean on." : land.Exists(u => u.Info.Near > 0 && entity.Distance(u.transform.position) < u.Info.Near) ? "Too close to shoot." : entity is Animal || land.Count == 0 ? "They cannot do that." : "They cannot reach it. Bring them there by ship."); return;
            }
            if (ships.Count > 0 && land.Count == 0 && Ship.IsHarbour(building) && building.Owner == me && !ships.Exists(s => s.Passengers.Count > 0) && ships.Exists(s => s.Loaded > 0)) // goods go ashore at the Hearth or a Dock
            {
                bool any = false; foreach (var s in ships) if (s.Loaded > 0) any |= Game.Orders.Give(s, new Errand { Deed = Deed.Unload, Who = building, At = building.transform.position, Text = $"unload at the {building.Title}" }, queue); if (any) ShowMarker(building.transform.position); else Hud.Refuse(Game.Map.Nav.Frozen ? "The harbour is frozen." : "No ship can reach that harbour."); return;
            }
            if (ships.Count > 0 && ground is { } g)
            {
                if (ships.Exists(s => s.Passengers.Count > 0) && (Game.Map.HeightAt(g) > .4f || Game.Map.Nav.IsIce(g))) { LandTroops(ships, g, queue); if (land.Count == 0) return; }
                else if (ships.TrueForAll(s => s.Stuck)) { Hud.Refuse(Game.Year.Great ? "The ice holds the ship, and it will not melt any more." : "The ice holds the ship until spring."); if (land.Count == 0) return; }
                else { March(ships.Cast<Unit>().ToList(), g, fight, queue); ShowMarker(queue ? g : ships[0].Destination); if (land.Count == 0) return; }
            }
            if (building && building.Owner == me && building.Burning && land.Exists(u => u.CanDouse))
            {
                if (!Game.HasWater(me)) { Hud.Refuse("You need a finished well to put out a fire."); return; } foreach (var u in land) if (u.CanDouse) Game.Orders.Give(u, new Errand { Deed = Deed.Douse, Who = building, At = building.transform.position, Text = "put out the fire" }, queue); land.RemoveAll(u => u.CanDouse); ShowMarker(building.transform.position); if (land.Count == 0) return;
            }
            var monks = Own<Monk>().ToList(); var workers = land.OfType<Villager>().ToList(); var rest = new List<Unit>(land);
            if (monks.Count > 0)
            {
                Relic relic = null; if (ground is { } at) foreach (var r in Game.Relics) if (!r.Carrier && !r.Home && Game.Fog.IsExplored(r.transform.position) && Game.Flat(r.transform.position, at) < 5) relic = r;
                if (relic) { if (!Game.SameLand(relic.transform.position, monks[0].transform.position)) Hud.Refuse("The relic lies on another island."); else { Game.Orders.Give(monks[0], new Errand { Deed = Deed.Fetch, Relic = relic, At = relic.transform.position, Text = "fetch the relic" }, queue); ShowMarker(relic.transform.position); rest.Remove(monks[0]); if (land.Count == 1) return; } }
                else if (entity is Unit { Life: < 1 } hurt && hurt is not Ship) { foreach (var m in monks) if (m != hurt) { Game.Orders.Give(m, new Errand { Deed = Deed.Heal, Who = hurt, At = hurt.transform.position, Text = $"heal the {hurt.Title.ToLowerInvariant()}" }, queue); rest.Remove(m); } }
            }
            if (building && building.Owner == me && building.OpensForPrayer) // monks and villagers pray here, but first a damaged temple is repaired
            {
                int room = Balance.PrayerPlaces - building.Praying, called = 0; bool torn = building.Life < .995f && workers.Exists(v => !v.IsHunter); foreach (var u in land.Where(u => u is Monk or Villager { IsHunter: false }).OrderBy(u => u is Monk ? 0 : 1).ThenBy(u => Game.Flat(u.transform.position, building.transform.position)).ToList())
                {
                    if (!rest.Contains(u)) continue; bool mends = torn && u is Villager; if (mends) Game.Orders.Give(u, new Errand { Deed = Deed.Work, Who = building, At = building.transform.position, Text = $"repair {building.Title}" }, queue);
                    if (building.Congregation.Contains(u) || (called < room || u is Monk { Carrying: not null }) && Game.Orders.Give(u, new Errand { Deed = Deed.Pray, Who = building, At = building.transform.position, Text = "pray" }, queue || mends)) { if (!building.Congregation.Contains(u)) called++; rest.Remove(u); workers.Remove(u as Villager); } else if (mends) { rest.Remove(u); workers.Remove(u as Villager); }
                }
                if (rest.RemoveAll(u => u is Monk or Villager { IsHunter: false }) > 0) { workers.RemoveAll(v => !v.IsHunter); Hud.Refuse($"No more than {Balance.PrayerPlaces} can pray here at once."); } if (rest.Count < land.Count) ShowMarker(building.transform.position); if (rest.Count == 0) return;
            }
            if (building && building.Owner == me && building.Complete && building.Info.Walk > 0) { foreach (var u in land) if (u.CanMan) { Send(u, building); rest.Remove(u); workers.Remove(u as Villager); } if (rest.Count == 0) { ShowMarker(building.transform.position); return; } void Send(Unit u, Building wall) => Game.Orders.Give(u, new Errand { Deed = Deed.Man, Who = wall, At = wall.transform.position, Text = "climb the wall" }, queue); }
            if (workers.Count > 0 && node) {
                if (node.Rests) Hud.Toast(Game.Year.Great ? "This field will not wake up any more." : "The field rests under the snow. They will work here in spring.");
                var spot = node.transform.position; var sort = node.Kind; foreach (var v in workers) { rest.Remove(v); if (v.IsHunter && !node.IsCarcass) Hud.Refuse("Hunters only hunt."); else Game.Orders.Give(v, new Errand { Deed = Deed.Gather, Node = node, Kind = sort, At = spot, Text = Verb(node) }, queue); } ShowMarker(spot);
            }
            else if (workers.Count > 0 && building && building.Owner == me && (building.Complete ? building.Life < 1 : building.Kind != BuildingKind.Hearth)) { foreach (var v in workers) if (!v.IsHunter) { Game.Orders.Give(v, new Errand { Deed = Deed.Work, Who = building, At = building.transform.position, Text = building.Complete ? $"repair {building.Title}" : $"build {building.Title}" }, queue); rest.Remove(v); } ShowMarker(building.transform.position); }
            else if (workers.Exists(v => !v.IsHunter) && building && building.Owner == me && building.Kind == BuildingKind.ForesterLodge) { foreach (var v in workers) if (!v.IsHunter) { Game.Orders.Give(v, new Errand { Deed = Deed.Work, Who = building, At = building.transform.position, Text = "plant and fell trees" }, queue); rest.Remove(v); } ShowMarker(building.transform.position); }
            else if (workers.Count > 0 && building && workers.Exists(v => v.Carrying > 0 && building.Accepts(v.CarryKind))) foreach (var v in workers) if (v.Carrying > 0) { Game.Orders.Give(v, new Errand { Deed = Deed.Return, At = building.transform.position, Text = "bring the load home" }, queue); rest.Remove(v); }
            if (rest.Count == 0 || ground is not { } p) return;
            if ((Game.Map.HeightAt(p) > .5f || Game.Map.Nav.IsIce(p)) && !Game.SameLand(p, queue ? rest[0].PlanEnd : rest[0].transform.position) && Game.Map.Nav.IsWalkable(p)) { Hud.Refuse("Another island. Take a ship: right click it to go on board."); return; } March(rest, p, fight, queue); ShowMarker(p);
        }

        /// <summary>Everyone who is selected runs to the fire that needs help most.</summary>
        public void DouseFires()
        {
            var coming = new Dictionary<Building, int>(); bool any = false; foreach (var u in Own<Unit>().Where(u => u.CanDouse).ToList())
            {
                Building best = null; float bd = float.MaxValue; foreach (var b in Game.Human.Buildings) { if (!b.Burning || !Game.SameShore(b.transform.position, u.transform.position)) continue; float d = Game.Flat(b.transform.position, u.transform.position) + 14 * (b.Helpers.Count + coming.GetValueOrDefault(b)); if (d < bd) { bd = d; best = b; } } if (!best) continue;
                coming[best] = coming.GetValueOrDefault(best) + 1; any |= Game.Orders.Give(u, new Errand { Deed = Deed.Douse, Who = best, At = best.transform.position, Text = "put out the fire" }, false);
            }
            if (!any) Hud.Refuse("They cannot get to the fire.");
        }
        /// <summary>The closest villagers leave their work and come to pray, as many as this patron (1 to 3) still wants. They remember what they did.</summary>
        public void CallToPrayer(Building temple, int patron)
        {
            var me = Game.Human; var who = me.Civ.Patrons[patron - 1]; int missing = Balance.PrayersFor(patron, me.People) - me.Prayers(true), room = Balance.PrayerPlaces - temple.Praying; if (missing <= 0) { Hud.Toast(me.Patrons >= patron ? $"{who.Name} helps you already." : $"Enough people pray. {who.Name} will hear them soon."); return; }
            if (room <= 0) { Hud.Refuse($"No more than {Balance.PrayerPlaces} can pray here at once. Train monks, whose prayers count three times, or build another {me.Civ.NameOf(BuildingKind.Temple)}."); return; }
            var men = me.Villagers.Where(v => v.Present && !v.IsHunter && !v.IsBoarding && v.Errands.Count == 0 && v.Task is VillagerTask.Idle or VillagerTask.Gathering && Game.SameShore(v.transform.position, temple.transform.position)).OrderBy(v => Game.Flat(v.transform.position, temple.transform.position) + v.Carrying - (v.IsIdle ? 200 : 0)).Take(Mathf.Min(missing, room)).ToList(); int n = 0;
            foreach (var v in men) if (Game.Orders.Give(v, new Errand { Deed = Deed.Pray, Who = temple, At = temple.transform.position, Text = "pray" }, false)) n++; if (n == 0) Hud.Refuse("Nobody is free to pray."); else Hud.Toast($"{(n == 1 ? "One villager comes" : n + " villagers come")} to pray for the help of {who.Name}.");
        }
        /// <summary>All villagers who pray here take up their work again. Monks stay.</summary>
        public void EndPrayer(Building temple) { foreach (var v in temple.Congregation.OfType<Villager>().ToList()) Game.Orders.Give(v, new Errand { Deed = Deed.Resume, At = temple.transform.position, Text = "back to work" }, false); }

        /// <summary>All selected archers climb the closest walls.</summary>
        public void ManWalls()
        {
            int sent = 0; var walls = Game.Human.Buildings.Where(b => b.Complete && b.Info.Walk > 0).ToList(); if (walls.Count == 0) { Hud.Refuse("You have no wall of stone to stand on."); return; } foreach (var u in Own<Unit>().Where(u => u.CanMan && !u.Bound).ToList()) { Building best = null; float bd = 220; foreach (var w in walls) { float d = Game.Flat(w.transform.position, u.transform.position); if (d < bd && Game.SameShore(w.transform.position, u.transform.position)) { bd = d; best = w; } } if (best) { sent++; Game.Orders.Give(u, new Errand { Deed = Deed.Man, Who = best, At = best.transform.position, Text = "climb the wall" }, false); } } if (sent > 0) Hud.Toast("They climb the walls."); else Hud.Refuse("There is no wall close by.");
        }
        float razeAt = -9; int razing;
        /// <summary>Asks once, and tears down on the second time.</summary>
        public void RazeSelected() { var mine = Own<Building>().Where(b => b.Kind != BuildingKind.Hearth).ToList(); if (mine.Count == 0) return; if (Time.unscaledTime - razeAt > 3.5f || razing != mine[0].Id) { razeAt = Time.unscaledTime; razing = mine[0].Id; Sounds.Here("notice"); Hud.Toast($"Press again to tear down {(mine.Count > 1 ? mine.Count + " buildings" : "the " + mine[0].Title)}."); return; } razeAt = -9; foreach (var b in mine) Game.Orders.Raze(b); }

        /// <summary>Every selected ship brings its goods to the closest harbour.</summary>
        public void UnloadSelected() { bool any = false, goods = false; foreach (var s in Own<Ship>()) { if (s.Loaded <= 0) continue; goods = true; any |= Game.Orders.Unload(s); } if (any) { Hud.Toast("The goods go ashore at the closest harbour."); Sounds.Told(Own<Ship>().Where(s => s.Loaded > 0), "move"); } else Hud.Refuse(goods ? Game.Map.Nav.Frozen ? "The harbours are frozen." : "There is no harbour to unload at." : "The hold is empty."); }

        void LandTroops(IEnumerable<Ship> ships, Vector3 p, bool queue = false)
        {
            bool any = false, full = false; foreach (var s in ships.ToList()) if (s.Passengers.Count > 0) { full = true; any |= Game.Orders.Give(s, new Errand { Deed = Deed.Land, At = p, Text = "land the troops" }, queue); } if (any) { ShowMarker(p); Hud.Toast(ships.All(s => s.Stuck) ? "They climb down onto the ice." : "The ship sails to the closest shore and lands everyone."); } else Hud.Refuse(full ? "No ship can land there." : "Nobody is on board.");
        }

        void SetRally(Entity entity, ResourceNode node, Vector3? ground)
        {
            var to = entity is Building { Alive: true } b && b.Owner == Game.Human ? b : null; bool any = false; string news = null; foreach (var s in Own<Building>()) if (s.Trains.Any())
            {
                any = true; bool folk = s.Trains.Contains(UnitKind.Villager); if (to == s) { Game.Orders.Rally(s, null, null); news ??= "New people wait at the door again."; continue; } // a click on the building itself takes the flag down
                if (folk && node) { Game.Orders.Rally(s, node, null); news ??= $"New villagers will gather {node.Kind.ToString().ToLowerInvariant()}."; continue; } Game.Orders.Rally(s, null, to ? to.Doorstep : ground, to); if (to && FlagNews(s, to) is { } words) news ??= $"New {(folk ? "villagers" : s.Trains.Contains(UnitKind.Monk) ? "monks" : "troops")} will {words}.";
            }
            if (!any) return; Sounds.Here("place", .6f); if (news != null) Hud.Toast(news); if ((to ? FlagSpot(Own<Building>().First(s => s.Trains.Any())) : node ? null : ground) is { } spot) ShowMarker(spot);
        }

        /// <summary>Marches in ranks: shields in front, archers and monks behind, everyone at the same speed.</summary>
        public void March(List<Unit> units, Vector3 to, bool fight, bool queue = false)
        {
            if (units.Count == 0) return; if (units.Count == 1) { Send(units[0], to, null); return; }
            var mid = units.Aggregate(Vector3.zero, (s, u) => s + (queue ? u.PlanEnd : u.transform.position)) / units.Count; var front = to - mid; front.y = 0; front = front.sqrMagnitude > 4 ? front.normalized : Vector3.forward; var side = new Vector3(front.z, 0, -front.x); float gap = units[0] is Ship ? 17 : units.Exists(u => u.Class == UnitClass.Siege) ? 5.5f : units.Exists(u => u.Info.Legs == 4) ? 3.4f : 2.5f, pace = units.Min(u => u.Info.Speed);
            int wide = Mathf.CeilToInt(Mathf.Sqrt(units.Count * 1.8f)); var order = units.OrderBy(u => u.Class == UnitClass.Siege ? 3 : u is Monk or Villager ? 2 : u.Class == UnitClass.Ranged ? 1 : 0).ToList();
            for (int row = 0; row * wide < order.Count; row++) { var line = order.Skip(row * wide).Take(wide).OrderBy(u => Vector3.Dot(u.transform.position - mid, side)).ToList(); for (int i = 0; i < line.Count; i++) { var p = to + side * ((i - (line.Count - 1) / 2f) * gap) - front * (row * gap); if (line[i] is not Ship && !Game.Map.Nav.IsWalkable(p)) p = to; Send(line[i], p, pace); } }
            void Send(Unit u, Vector3 p, float? speed) => Game.Orders.Give(u, new Errand { Deed = Deed.Walk, At = p, Fight = fight, Pace = speed, Text = u is Ship ? "sail" : fight && u is Fighter ? "march and attack" : "walk" }, queue);
        }
        public void StopSelected() => Game.Orders.Stop(Own<Unit>().ToList());
        public void HoldSelected() { Game.Orders.Hold(Own<Soldier>().ToList()); Sounds.Told(Own<Soldier>(), "hold"); Hud.Toast("They hold their ground."); }

        void ShowMarker(Vector3 p) { p.y = Mathf.Max(0, Game.Map.HeightAt(p)) + .5f; marker.transform.position = p; markerAge = 0; marker.SetActive(true); }

        void Update()
        {
            if (!Game.Running) return;
            Tidy(); UpdateMarks();
            var m = Mouse.current; var k = Keyboard.current; if (m == null || k == null) return;
            if (k.escapeKey.wasPressedThisFrame) { if (Hud.Blocking) Hud.ToggleMenu(); else if (Placing != null) StopPlacing(); else if (Aiming != Aim.None) StopAiming(); else if (Selection.Count > 0 || SelectedNode) Select(); else Hud.ToggleMenu(); }
            if (Hud.Blocking) { pressed = false; DragBox = null; return; }
            var mouse = m.position.ReadValue(); bool overUi = Hud.IsPointerOver(mouse), ctrl = k.ctrlKey.isPressed, alt = k.altKey.isPressed, shift = k.shiftKey.isPressed;
            if (k.hKey.wasPressedThisFrame) SelectHearth(); if (k.periodKey.wasPressedThisFrame) SelectIdleVillager(); if (k.tKey.wasPressedThisFrame) SelectArmy(); if (k.pKey.wasPressedThisFrame) Hud.TogglePause(); if (k.spaceKey.wasPressedThisFrame) { if (Selection.Count > 0) Rig.Focus(Selection[0].transform.position); else if (Game.LastAlarm is { } a) Rig.Focus(a); }
            if (k.vKey.wasPressedThisFrame) { Settings.Ranges = !Settings.Ranges; Settings.Save(); Hud.Toast(Settings.Ranges ? "The range of every building is shown." : "Ranges are shown for what you select or point at."); } if (k.zKey.wasPressedThisFrame && Game.LastAlarm is { } danger) Rig.Focus(danger); if (k.fKey.wasPressedThisFrame && Own<Fighter>().Any(f => f.Info.Attack > 0)) StartAiming(Aim.AttackMove); if (k.gKey.wasPressedThisFrame && Own<Soldier>().Any()) HoldSelected(); if (k.xKey.wasPressedThisFrame) StopSelected(); if (k.deleteKey.wasPressedThisFrame) RazeSelected(); if (k.tabKey.wasPressedThisFrame && !alt) Hud.TurnPage();
            for (int i = 0; i < 10; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) { if (i == 9 && (ctrl || alt)) continue; if (ctrl) { groups[i] = Selection.Where(e => e.Owner == Game.Human).ToArray(); if (groups[i].Length > 0) Hud.Toast($"Group {i + 1} saved. Alt+{i + 1} selects it."); } else if (alt) { if (groups[i] is { } g && g.Any(e => e.Here())) { bool again = Selection.Count > 0 && Selection.All(g.Contains); Select(g); Sounds.Greet(Selection); if (again) Rig.Focus(Selection[0].transform.position); } } else Hud.Trigger(shift ? i + 10 : i); } // the key 0 comes after 9

            if (Aiming != Aim.None) { UpdateAim(mouse, overUi, m, shift); pressed = false; DragBox = null; return; }
            if (Placing != null)
            {
                bool hit = GroundPoint(mouse, out var p); if (Balance.Buildings[Placing.Value].Part == WallPart.Piece) { UpdateWall(hit && !overUi, p, mouse, m, shift); pressed = false; DragBox = null; return; } UpdateGhost(hit && !overUi, p);
                if (m.rightButton.wasPressedThisFrame) StopPlacing(); else if (m.leftButton.wasPressedThisFrame && !overUi) ConfirmPlacement(shift);
                pressed = false; DragBox = null; return;
            }
            if (m.leftButton.wasPressedThisFrame && !overUi) { pressed = true; pressedAt = mouse; }
            if (pressed && (mouse - pressedAt).magnitude > 9) DragBox = Rect.MinMaxRect(Mathf.Min(mouse.x, pressedAt.x), Mathf.Min(mouse.y, pressedAt.y), Mathf.Max(mouse.x, pressedAt.x), Mathf.Max(mouse.y, pressedAt.y));
            if (pressed && !m.leftButton.isPressed)
            {
                if (DragBox is { } box)
                {
                    var inside = Game.Human.Entities.Where(v => v is Unit && v.Here() && view.WorldToScreenPoint(v.transform.position + Vector3.up) is { z: > 0 } s && box.Contains(new Vector2(s.x, s.y))).ToList();
                    if (inside.Exists(e => e is Soldier)) inside.RemoveAll(e => e is Villager); if (inside.Exists(e => e is not Ship)) inside.RemoveAll(e => e is Ship); // troops before workers, people before ships
                    if (shift) inside.AddRange(Selection.Where(e => e is Unit && e.Owner == Game.Human && !inside.Contains(e))); if (inside.Count > 0) { Select(inside.ToArray()); Sounds.Greet(Selection); }
                }
                else
                {
                    Pick(mouse, out var e, out var n); bool twice = e && e == lastClicked && Time.unscaledTime - lastClick < .35f; lastClick = Time.unscaledTime; lastClicked = e;
                    if (e && twice && e.Owner == Game.Human) SelectAlike(e); else if (e && shift && e is Unit && e.Owner == Game.Human && Selection.All(o => o is Unit && o.Owner == Game.Human)) { if (!Selection.Remove(e)) Selection.Add(e); RefreshRings(); } else if (e) Select(e); else if (n) Select(n); else Select(); if (n && !e) Sounds.Greet(n); else if (e) Sounds.Greet(Selection);
                }
                pressed = false; DragBox = null;
            }
            if (m.rightButton.wasPressedThisFrame && !overUi) Order(mouse, ctrl, shift);
            if ((hoverTimer -= Time.unscaledDeltaTime) < 0) { hoverTimer = .1f; HoverText = overUi || pressed ? null : Describe(mouse); if (HoverText == null) Notice(null); }
        }

        string Describe(Vector2 mouse)
        {
            Pick(mouse, out var e, out var n); Notice(e);
            if (n) return n.Endless ? $"{n.Title}, {n.Workers}/{n.Slots} working" : $"{n.Title}, {(n.Growth < 1 ? "still growing" : Mathf.CeilToInt(n.Amount) + " " + Balance.NameOf(n.Kind))}";
            if (!e && GroundPoint(mouse, out var g)) foreach (var f in Game.Flotsam) if (f.Shown && Game.Flat(f.transform.position, g) < 6) return $"{f.Amount} {Balance.NameOf(f.Kind)} {(Game.Map.Nav.IsIce(f.transform.position) ? "in the ice. Whoever gets there first can take it home" : "adrift. Sail there to take it on board")}";
            if (!e && GroundPoint(mouse, out var h)) foreach (var r in Game.Relics) if (!r.Carrier && !r.Home && Game.Fog.IsExplored(r.transform.position) && Game.Flat(r.transform.position, h) < 5) return "A relic of old times. A monk can carry it to a temple";
            return e ? e.Owner.IsWild ? $"{e.Title}{(e is Animal { Animal_: AnimalKind.Wolf } ? ", dangerous" : "")}" : e.Owner == Game.Human ? e is Building { Kind: BuildingKind.ForesterLodge, Complete: true } && SelectedVillagers.Any(v => !v.IsHunter) ? $"{e.Title}. Right click: plant and fell trees here" : e.Title : $"{e.Owner.Name}{(e.Owner.Allied(Game.Human) ? ", your ally" : "")}: {e.Title}" : null;
        }

        // ---------- the queue on the ground ----------
        readonly List<LineRenderer> lines = new(); readonly List<GameObject> stops = new(); readonly HashSet<string> drawn = new(); readonly List<Vector3> bends = new(); float planTimer;
        /// <summary>Draws the way through all orders of the queue for the selected people and ships.</summary>
        void DrawPlans()
        {
            if ((planTimer -= Time.unscaledDeltaTime) > 0) return; planTimer = .08f; int line = 0, stop = 0; drawn.Clear();
            foreach (var u in Own<Unit>())
            {
                if (u.Errands.Count == 0 || line >= 12 || !drawn.Add(string.Join("|", u.Errands.Select(e => $"{Mathf.RoundToInt(e.At.x / 16)},{Mathf.RoundToInt(e.At.z / 16)}")))) continue; bends.Clear(); var from = u.transform.position; if (u.IsMoving) Leg(ref from, u.Destination);
                foreach (var e in u.Errands) { Leg(ref from, e.At); if (stop == stops.Count) stops.Add(Disc("Queued Order", .75f, .5f, good)); stops[stop].SetActive(true); stops[stop++].transform.position = Above(e.At); }
                if (line == lines.Count) { var l = new GameObject("Queue").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = good; l.widthMultiplier = .3f; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lines.Add(l); }
                lines[line].gameObject.SetActive(true); lines[line].positionCount = bends.Count; lines[line++].SetPositions(bends.ToArray());
            }
            for (int i = line; i < lines.Count; i++) lines[i].gameObject.SetActive(false); for (int i = stop; i < stops.Count; i++) stops[i].SetActive(false);
            Vector3 Above(Vector3 p) { p.y = Mathf.Max(0, Game.Map.HeightAt(p)) + .6f; return p; }
            void Leg(ref Vector3 a, Vector3 b) { int n = Mathf.Clamp(Mathf.CeilToInt(Game.Flat(a, b) / 4), 1, 80); for (int i = bends.Count == 0 ? 0 : 1; i <= n; i++) bends.Add(Above(Vector3.Lerp(a, b, i / (float)n))); a = b; }
        }

        void UpdateMarks()
        {
            DrawPlans(); DrawRanges(); DrawFlag();
            foreach (var (go, target) in rings) { if (!target) { if (go) go.SetActive(false); continue; } var p = target.position; p.y = Mathf.Max(.45f, p.y + .35f); go.transform.position = p; }
            if ((markerAge += Time.unscaledDeltaTime) < .7f) marker.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, .6f, markerAge / .7f); else marker.SetActive(false);
        }
    }
}
