using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HearthAndDominion
{
    /// <summary>What the next left click means.</summary>
    public enum Aim { None, AttackMove, Land, Blessing }

    /// <summary>Turns mouse and keyboard into selections and commands for the human player.</summary>
    public sealed class Controls : MonoBehaviour
    {
        public Game Game; public RtsCamera Rig; public Hud Hud;
        public readonly List<Entity> Selection = new();
        public ResourceNode SelectedNode { get; private set; }
        public BuildingKind? Placing { get; private set; }
        public string PlacementHint { get; private set; }
        public Rect? DragBox { get; private set; }
        public string HoverText { get; private set; }
        public Aim Aiming { get; private set; } Blessing aimed; GameObject aimRing; readonly Entity[][] groups = new Entity[9][]; float lastClick; Entity lastClicked;

        Camera view; Vector2 pressedAt; bool pressed; GameObject ghost; Material good, bad, ring, enemyRing, nodeRing; Vector3 ghostPoint; float ghostTurn; bool ghostValid; HearthSite ghostSite; bool shoreFound; Vector3 shore; Quaternion shoreTurn; Vector3 lastSearch = Vector3.one * 9999; int cleared; float nextSearch, hoverTimer, markerAge = 9;
        readonly List<(GameObject go, Transform target)> rings = new(); GameObject marker; Transform rally;

        void Start()
        {
            view = Rig.GetComponent<Camera>(); Material Tint(Color c) { var m = new Material(Game.Assets.Overlay); m.SetColor("_Color", c); return m; }
            good = Tint(new Color(.35f, 1, .45f, .5f)); bad = Tint(new Color(1, .25f, .2f, .5f)); ring = Tint(new Color(1, .93f, .7f, .85f)); enemyRing = Tint(new Color(1, .3f, .2f, .85f)); nodeRing = Tint(new Color(.6f, .95f, 1, .8f));
            marker = Disc("Order Marker", 1.2f, .45f, ring); marker.SetActive(false); rally = Disc("Rally Point", 1f, .7f, good).transform; rally.gameObject.SetActive(false);
            if (Game.Running) Begin(); else Game.Started += Begin;
        }
        void OnDestroy() { if (Game) Game.Started -= Begin; }
        void Begin() { Selection.Clear(); Rig.Focus(Game.Human.Ship.transform.position, true); Select(Game.Human.Ship); }

        GameObject Disc(string name, float radius, float width, Material m) { var go = MeshKit.Object(name, transform, MeshKit.Ring(radius, width), Vector3.one, m); go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go; }

        // ---------- selection ----------
        public void Select(params Entity[] entities) { Selection.Clear(); Selection.AddRange(entities.Where(e => e.Here())); SelectedNode = null; StopAiming(); RefreshRings(); }
        public void Select(ResourceNode node) { Selection.Clear(); SelectedNode = node; StopAiming(); RefreshRings(); }
        public T Single<T>() where T : Entity => Selection.Count == 1 && Selection[0] is T t && t.Owner == Game.Human ? t : null;
        public IEnumerable<T> Own<T>() where T : Entity => Selection.OfType<T>().Where(e => e.Here() && e.Owner == Game.Human);
        public IEnumerable<Villager> SelectedVillagers => Own<Villager>();
        public void Keep(System.Func<Entity, bool> which) => Select(Selection.Where(which).ToArray());

        void RefreshRings()
        {
            foreach (var r in rings) if (r.go) Destroy(r.go); rings.Clear();
            foreach (var e in Selection) rings.Add((Disc("Selection", e.Size + .3f, Mathf.Clamp(e.Size * .07f, .25f, .7f), e.Owner == Game.Human ? ring : enemyRing), e.transform));
            if (SelectedNode) rings.Add((Disc("Selection", SelectedNode.Radius + 1f, .3f, nodeRing), SelectedNode.transform));
        }

        public void SelectIdleVillager()
        {
            var idle = Game.Human.Villagers.Where(v => v.IsIdle && !v.IsHunter).ToList(); if (idle.Count == 0) return;
            int i = Selection.Count == 1 && Selection[0] is Villager c ? idle.IndexOf(c) : -1; var next = idle[(i + 1) % idle.Count]; Select(next); Rig.Focus(next.transform.position);
        }
        public void SelectHearth() { Entity e = Game.Human.Home ? Game.Human.Home : Game.Human.Ship; if (e.Here()) { Select(e); Rig.Focus(e.transform.position); } }
        public void SelectArmy() { var all = Game.Human.Soldiers.Where(s => s.Present).Cast<Entity>().ToArray(); if (all.Length == 0) { Hud.Toast("You have no troops yet."); return; } Select(all); }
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
                case Aim.AttackMove: Pick(mouse, out var e, out _, true); if (e && e.Owner != Game.Human) Command(e, null, p, false, queue); else { March(Own<Fighter>().Cast<Unit>().ToList(), p, true, queue); ShowMarker(p); } break;
                case Aim.Land: LandTroops(Own<Ship>(), p, queue); break;
                case Aim.Blessing: if (!Game.Fog.IsExplored(p)) { Hud.Toast("Choose a place you have seen."); return; } if (Game.Cast(Game.Human, aimed, p)) Hud.Toast($"{Balance.Blessings[aimed].Name}!"); else if (Game.WhyNot(Game.Human, aimed) is { } why) Hud.Toast(why + "."); else return; break;
            }
            StopAiming();
        }

        // ---------- placement ----------
        public void StartPlacing(BuildingKind kind)
        {
            StopPlacing(); StopAiming(); if (Game.WhyNot(Game.Human, kind) is { } why && kind != BuildingKind.Hearth) { Hud.Toast(why + "."); return; } if (!Game.Human.Stock.Has(Balance.Buildings[kind].Cost)) { Hud.Toast("Not enough resources."); return; }
            Placing = kind; ghost = Game.Assets.Spawn(Building.ModelOf(kind, Game.Human.Civ, Game.Human.Age), transform); lastSearch = Vector3.one * 9999; Paint(false);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void StopPlacing() { Placing = null; PlacementHint = null; if (ghost) Destroy(ghost); }
        void PlaceShoreGhost(Vector3 point)
        {
            if ((point - lastSearch).sqrMagnitude > 1) { lastSearch = point; shoreFound = Game.Map.FindShoreSite(point, 18, out shore, out shoreTurn); }
            ghostPoint = shoreFound ? shore : Game.Map.OnGround(point); ghost.transform.SetPositionAndRotation(new Vector3(ghostPoint.x, 1.6f, ghostPoint.z), shoreFound ? shoreTurn : Quaternion.identity); string reason = "Must stand right at the shore"; bool valid = shoreFound && Game.CanPlace(Game.Human, Placing.Value, ghostPoint, out reason);
            if (valid != ghostValid) Paint(valid); PlacementHint = valid ? "Click to build at this shore" : reason;
        }
        void Paint(bool valid) { ghostValid = valid; foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => valid ? good : bad).ToArray(); }

        void UpdateGhost(bool hasPoint, Vector3 point)
        {
            if (!hasPoint) return;
            if (Placing == BuildingKind.Hearth)
            {
                if ((point - lastSearch).sqrMagnitude > 4)
                {
                    lastSearch = point; bool found = Game.Map.FindHearthSite(point, 26, out ghostSite) && Game.Fog.IsExplored(ghostSite.Position); bool near = found && Game.IsHearthNear(ghostSite.Position);
                    if (found) ghost.transform.SetPositionAndRotation(ghostSite.Position, ghostSite.Rotation); else ghost.transform.SetPositionAndRotation(new Vector3(point.x, Mathf.Max(1, point.y), point.z), Quaternion.LookRotation(Vector3.back));
                    Paint(found && !near); PlacementHint = near ? "Too close to another Hearth" : found ? "Click to send your ship and build the Hearth here" : "Find a gentle, explored shore with open water in front";
                }
                return;
            }
            if (Balance.AtShore(Placing.Value)) { PlaceShoreGhost(point); return; }
            if (Keyboard.current.rKey.wasPressedThisFrame) ghostTurn += 45;
            cleared = 0; var kind = Placing.Value; ghostPoint = Game.Map.OnGround(point); bool valid = Game.CanPlace(Game.Human, kind, ghostPoint, Turn(ghostPoint), out var reason);
            if (!valid && Game.WhyNot(Game.Human, kind) == null && Game.Human.Stock.Has(Balance.Buildings[kind].Cost)) // slide to the closest free place, a landmark further than a hut
            {
                if ((point - lastSearch).sqrMagnitude > .3f || Time.unscaledTime > nextSearch) { lastSearch = point; nextSearch = Time.unscaledTime + .3f; shoreFound = Slide(point, Balance.Buildings[kind].Landmark ? 16 : 5); }
                if (shoreFound && Game.CanPlace(Game.Human, kind, shore, Turn(shore), out _)) { valid = true; ghostPoint = shore; }
                else if (Balance.Buildings[kind].Landmark && Game.CanPlace(Game.Human, kind, ghostPoint, Turn(ghostPoint), out _, true)) { valid = true; cleared = Game.InTheWay(kind, ghostPoint, Turn(ghostPoint)); }
            }
            ghost.transform.SetPositionAndRotation(new Vector3(ghostPoint.x, Mathf.Max(1.6f, ghostPoint.y), ghostPoint.z), Turn(ghostPoint));
            Quaternion Turn(Vector3 p) { var home = Game.Human.Home ? Game.Human.Home.transform.position - p : Vector3.back; home.y = 0; return Quaternion.LookRotation(home.sqrMagnitude > 1 ? home : Vector3.back) * Quaternion.Euler(0, ghostTurn, 0); }
            bool Slide(Vector3 from, float far) { for (float r = 1.5f; r <= far; r += r < 6 ? 1.5f : 2.5f) for (int i = 0; i < 12; i++) { shore = Game.Map.OnGround(from + Quaternion.Euler(0, i * 30 + r * 10, 0) * Vector3.forward * r); if (Game.CanPlace(Game.Human, kind, shore, Turn(shore), out _)) return true; } return false; }
            if (valid != ghostValid) Paint(valid); PlacementHint = valid ? cleared > 0 ? $"Click to build. {(cleared == 1 ? "One bush or deposit is" : cleared + " bushes or deposits are")} lost here" : "Click to build, R to rotate, Shift to add it to the queue and place more" : reason;
        }

        void ConfirmPlacement(bool several)
        {
            if (!ghostValid) { if (PlacementHint != null) Hud.Toast(PlacementHint + "."); return; }
            if (Placing == BuildingKind.Hearth)
            {
                if (Game.Human.Ship.Here() && Game.Human.Ship.Found(ghostSite)) { Hud.Toast("Your ship is on its way to found the Hearth."); ShowMarker(ghostSite.Position); } else Hud.Toast("Your ship cannot reach that shore.");
                StopPlacing(); return;
            }
            var b = Game.PlaceBuilding(Game.Human, Placing.Value, ghostPoint, ghost.transform.rotation, cleared > 0); if (!b) return;
            var builders = SelectedVillagers.Where(v => !v.IsHunter).ToList(); if (builders.Count == 0) builders = Game.Human.Villagers.Where(v => v.Present && !v.IsHunter).OrderBy(v => v.IsIdle ? 0 : 1 + v.Errands.Count).ThenBy(v => Game.Flat(v.transform.position, ghostPoint)).Take(b.Info.Landmark ? 4 : 1).ToList();
            foreach (var v in builders) Give(v, several, b.transform.position, $"build {b.Title}", () => WorkAt(v, b));
            if (!several || !Game.Human.Stock.Has(b.Info.Cost)) StopPlacing();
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
        /// <summary>Starts an order now, or puts it at the end of the queue.</summary>
        static bool Give(Unit u, bool later, Vector3 at, string text, System.Func<bool> start) { if (later) { u.Later(at, text, start); return true; } u.Forget(); return start(); }
        /// <summary>Builds or repairs, and works there once it stands.</summary>
        static bool WorkAt(Villager v, Building b) { if (!b.Here()) return false; if (b.Complete && b.Life >= 1) return b.Source && v.Gather(b.Source); v.Build(b); return v.Task == VillagerTask.Building; }
        static string Verb(ResourceNode n) => n.Owner ? $"work at the {n.Owner.Title}" : n.Kind switch { ResourceKind.Wood => "cut wood", ResourceKind.Stone => "mine stone", ResourceKind.Gold => "mine gold", ResourceKind.Water => "draw water", _ => "gather food" };

        void Order(Vector2 screen, bool fight = false, bool queue = false)
        {
            Pick(screen, out var entity, out var node, true); bool ground = GroundPoint(screen, out var point); Command(entity, node, ground ? point : null, fight, queue);
        }

        /// <summary>Everything a right click can mean, depending on who is selected and what lies under the pointer. A queued order starts when everything before it is done.</summary>
        public void Command(Entity entity, ResourceNode node, Vector3? ground, bool fight = false, bool queue = false)
        {
            var me = Game.Human; var land = Own<Unit>().Where(u => u is not Ship).ToList(); var ships = Own<Ship>().ToList(); var building = entity as Building; bool enemy = entity && entity.Owner != me && !entity.Owner.IsWild; if (!node && building && building.Owner == me && building.Source) node = building.Source;
            if (land.Count == 0 && ships.Count == 0) { SetRally(entity, node, ground); return; }
            if (land.Count > 0 && entity is Ship boat && boat.Owner == me)
            {
                int room = boat.Room; var crew = new List<Unit>(); foreach (var u in land.OrderBy(u => Game.Flat(u.transform.position, boat.transform.position))) if (u.Info.People <= room) { room -= u.Info.People; crew.Add(u); }
                if (crew.Count == 0) { Hud.Toast("There is no room on this ship."); return; } if (!queue) { boat.Forget(); boat.Approach(crew.Aggregate(Vector3.zero, (s, u) => s + u.transform.position) / crew.Count); } foreach (var u in crew) Give(u, queue, boat.transform.position, "go on board", () => { if (!boat.Here() || !u.Board(boat)) return false; if (queue && boat.IsIdle) boat.Approach(u.transform.position); return true; }); if (crew.Count < land.Count) Hud.Toast($"Room for {crew.Count} of {land.Count}."); ShowMarker(boat.transform.position); return;
            }
            if (enemy || entity is Animal)
            {
                bool any = false; var at = entity.transform.position; string foe = entity.Title.ToLowerInvariant(); foreach (var f in Own<Fighter>()) if (f.Info.Attack > 0 && Game.CanFight(f, entity)) { Give(f, queue, at, $"attack the {foe}", () => { if (!entity.Here()) return false; f.Assault(entity); return true; }); any = true; }
                foreach (var v in SelectedVillagers) if (Game.CanFight(v, entity)) { Give(v, queue, at, entity is Animal ? $"hunt the {foe}" : $"fight the {foe}", () => { if (!entity || entity is not Animal && !entity.Here()) return false; if (entity is Animal a) v.Hunt(a); else v.Fight(entity); return true; }); any = true; } foreach (var m in Own<Monk>()) if (entity is Unit target && (queue ? Monk.CanConvert(target) : true) && Give(m, queue, at, $"preach to the {foe}", () => m.Convert(target))) any = true;
                if (any) ShowMarker(entity.transform.position); else Hud.Toast(entity is Animal || land.Count == 0 ? "They cannot do that." : "They cannot reach it. Bring them there by ship."); return;
            }
            if (ships.Count > 0 && land.Count == 0 && Ship.IsHarbour(building) && building.Owner == me && !ships.Exists(s => s.Passengers.Count > 0) && ships.Exists(s => s.Loaded > 0)) // goods go ashore at the Hearth or a Dock
            {
                bool any = false; foreach (var s in ships) if (s.Loaded > 0) any |= Give(s, queue, building.transform.position, $"unload at the {building.Title}", () => s.Unload(building)); if (any) ShowMarker(building.transform.position); else Hud.Toast("No ship can reach that harbour."); return;
            }
            if (ships.Count > 0 && ground is { } g)
            {
                if (ships.Exists(s => s.Passengers.Count > 0) && Game.Map.HeightAt(g) > .4f) { LandTroops(ships, g, queue); if (land.Count == 0) return; }
                else { March(ships.Cast<Unit>().ToList(), g, fight, queue); ShowMarker(queue ? g : ships[0].Destination); if (land.Count == 0) return; }
            }
            var monks = Own<Monk>().ToList(); var workers = SelectedVillagers.ToList(); var rest = new List<Unit>(land);
            if (monks.Count > 0)
            {
                Relic relic = null; if (ground is { } at) foreach (var r in Game.Relics) if (!r.Carrier && !r.Home && Game.Fog.IsExplored(r.transform.position) && Game.Flat(r.transform.position, at) < 5) relic = r;
                if (relic) { if (!Game.SameLand(relic.transform.position, monks[0].transform.position)) Hud.Toast("The relic lies on another island."); else { Give(monks[0], queue, relic.transform.position, "fetch the relic", () => { if (relic.Carrier || relic.Home) return false; monks[0].Fetch(relic); return true; }); ShowMarker(relic.transform.position); rest.Remove(monks[0]); if (land.Count == 1) return; } }
                else if (entity is Unit { Life: < 1 } hurt && hurt is not Ship) { foreach (var m in monks) if (m != hurt) { Give(m, queue, hurt.transform.position, $"heal the {hurt.Title.ToLowerInvariant()}", () => { if (!hurt.Here()) return false; m.HealUnit(hurt); return true; }); rest.Remove(m); } }
                else if (building && building.Info.Prayers && building.Complete) { foreach (var m in monks) if (Give(m, queue, building.transform.position, "pray", () => m.Carrying ? m.BringRelic(building) : m.Pray(building))) rest.Remove(m); if (rest.Count == monks.Count) Hud.Toast($"Only {Balance.PrayerPlaces} can pray here at once."); }
            }
            if (workers.Count > 0 && node) {
                var spot = node.transform.position; var sort = node.Kind; foreach (var v in workers) { rest.Remove(v); if (v.IsHunter && !node.IsCarcass) Hud.Toast("Hunters only hunt."); else Give(v, queue, spot, Verb(node), () => v.Gather(node ? node : Game.FindNode(me, sort, spot, 60, null, v.IsHunter))); } ShowMarker(spot);
            }
            else if (workers.Count > 0 && building && building.Owner == me && (building.Complete ? building.Life < 1 : building.Kind != BuildingKind.Hearth)) { foreach (var v in workers) if (!v.IsHunter) { Give(v, queue, building.transform.position, building.Complete ? $"repair {building.Title}" : $"build {building.Title}", () => WorkAt(v, building)); rest.Remove(v); } ShowMarker(building.transform.position); }
            else if (workers.Count > 0 && building && workers.Exists(v => v.Carrying > 0 && building.Accepts(v.CarryKind))) foreach (var v in workers) if (v.Carrying > 0) { Give(v, queue, building.transform.position, "bring the load home", () => { v.ReturnLoad(); return v.Carrying > 0; }); rest.Remove(v); }
            if (rest.Count == 0 || ground is not { } p) return;
            if (Game.Map.HeightAt(p) > .5f && !Game.SameLand(p, queue ? rest[0].PlanEnd : rest[0].transform.position) && Game.Map.Nav.IsWalkable(p)) { Hud.Toast("Another island. Take a ship: right click it to go on board."); return; } March(rest, p, fight, queue); ShowMarker(p);
        }

        /// <summary>Every selected ship brings its goods to the closest harbour.</summary>
        public void UnloadSelected() { bool any = false, goods = false; foreach (var s in Own<Ship>()) { if (s.Loaded <= 0) continue; goods = true; s.Forget(); any |= s.Unload(); } Hud.Toast(any ? "The goods go ashore at the closest harbour." : goods ? "There is no harbour to unload at." : "The hold is empty."); }

        void LandTroops(IEnumerable<Ship> ships, Vector3 p, bool queue = false)
        {
            bool any = false, full = false; foreach (var s in ships.ToList()) if (s.Passengers.Count > 0) { full = true; any |= Give(s, queue, p, "land the troops", () => s.Land(p)); } if (any) { ShowMarker(p); Hud.Toast("The ship sails to the closest shore and lands everyone."); } else Hud.Toast(full ? "No ship can land there." : "Nobody is on board.");
        }

        void SetRally(Entity entity, ResourceNode node, Vector3? ground)
        {
            bool any = false; foreach (var b in Own<Building>()) if (b.Trains.Any()) { any = true; b.RallyNode = b.Trains.Contains(UnitKind.Villager) ? node : null; b.RallyPoint = b.RallyNode ? null : ground; } if (any && node) Hud.Toast($"New villagers will gather {node.Kind.ToString().ToLowerInvariant()}."); else if (any && ground is { } p) ShowMarker(p);
        }

        /// <summary>Marches in ranks: shields in front, archers and monks behind, everyone at the same speed.</summary>
        public void March(List<Unit> units, Vector3 to, bool fight, bool queue = false)
        {
            if (units.Count == 0) return; if (units.Count == 1) { Send(units[0], to, null); return; }
            var mid = units.Aggregate(Vector3.zero, (s, u) => s + (queue ? u.PlanEnd : u.transform.position)) / units.Count; var front = to - mid; front.y = 0; front = front.sqrMagnitude > 4 ? front.normalized : Vector3.forward; var side = new Vector3(front.z, 0, -front.x); float gap = units[0] is Ship ? 17 : units.Exists(u => u.Info.Legs == 4) ? 3.4f : 2.5f, pace = units.Min(u => u.Info.Speed);
            int wide = Mathf.CeilToInt(Mathf.Sqrt(units.Count * 1.8f)); var order = units.OrderBy(u => u is Monk or Villager ? 2 : u.Class == UnitClass.Ranged ? 1 : 0).ToList();
            for (int row = 0; row * wide < order.Count; row++) { var line = order.Skip(row * wide).Take(wide).OrderBy(u => Vector3.Dot(u.transform.position - mid, side)).ToList(); for (int i = 0; i < line.Count; i++) { var p = to + side * ((i - (line.Count - 1) / 2f) * gap) - front * (row * gap); if (line[i] is not Ship && !Game.Map.Nav.IsWalkable(p)) p = to; Send(line[i], p, pace); } }
            void Send(Unit u, Vector3 p, float? speed) => Give(u, queue, p, u is Ship ? "sail" : fight && u is Fighter ? "march and attack" : "walk", () => { if (u is Fighter f) { if (fight) f.AttackMove(p); else f.MoveTo(p); } else if (u is Villager v) v.MoveTo(p); else if (u is Monk m) m.MoveTo(p); u.Pace = speed; return true; });
        }
        public void StopSelected() { foreach (var u in Own<Unit>()) u.Forget(); foreach (var u in Own<Unit>().ToList()) if (u is Fighter f) f.Stop(); else if (u is Villager v) v.Stop(); else if (u is Monk m) m.Stop(); }
        public void HoldSelected() { foreach (var f in Own<Soldier>()) { f.Forget(); f.Hold(); } Hud.Toast("They hold their ground."); }

        void ShowMarker(Vector3 p) { p.y = Mathf.Max(0, Game.Map.HeightAt(p)) + .5f; marker.transform.position = p; markerAge = 0; marker.SetActive(true); }

        void Update()
        {
            if (!Game.Running) return;
            if (Selection.RemoveAll(e => !e.Here()) > 0) RefreshRings(); UpdateMarks();
            var m = Mouse.current; var k = Keyboard.current; if (m == null || k == null) return;
            if (k.escapeKey.wasPressedThisFrame) { if (Hud.Blocking) Hud.ToggleMenu(); else if (Placing != null) StopPlacing(); else if (Aiming != Aim.None) StopAiming(); else if (Selection.Count > 0 || SelectedNode) Select(); else Hud.ToggleMenu(); }
            if (Hud.Blocking) { pressed = false; DragBox = null; return; }
            var mouse = m.position.ReadValue(); bool overUi = Hud.IsPointerOver(mouse), ctrl = k.ctrlKey.isPressed, alt = k.altKey.isPressed, shift = k.shiftKey.isPressed;
            if (k.hKey.wasPressedThisFrame) SelectHearth(); if (k.periodKey.wasPressedThisFrame) SelectIdleVillager(); if (k.tKey.wasPressedThisFrame) SelectArmy(); if (k.pKey.wasPressedThisFrame) Hud.TogglePause(); if (k.spaceKey.wasPressedThisFrame) { if (Selection.Count > 0) Rig.Focus(Selection[0].transform.position); else if (Game.LastAlarm is { } a) Rig.Focus(a); }
            if (k.zKey.wasPressedThisFrame && Game.LastAlarm is { } danger) Rig.Focus(danger); if (k.fKey.wasPressedThisFrame && Own<Fighter>().Any(f => f.Info.Attack > 0)) StartAiming(Aim.AttackMove); if (k.gKey.wasPressedThisFrame && Own<Soldier>().Any()) HoldSelected(); if (k.xKey.wasPressedThisFrame) StopSelected();
            for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) { if (ctrl) { groups[i] = Selection.Where(e => e.Owner == Game.Human).ToArray(); if (groups[i].Length > 0) Hud.Toast($"Group {i + 1} saved. Alt+{i + 1} selects it."); } else if (alt) { if (groups[i] is { } g && g.Any(e => e.Here())) { bool again = Selection.Count > 0 && Selection.All(g.Contains); Select(g); if (again) Rig.Focus(Selection[0].transform.position); } } else Hud.Trigger(shift ? i + 9 : i); }

            if (Aiming != Aim.None) { UpdateAim(mouse, overUi, m, shift); pressed = false; DragBox = null; return; }
            if (Placing != null)
            {
                bool hit = GroundPoint(mouse, out var p); UpdateGhost(hit && !overUi, p);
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
                    if (shift) inside.AddRange(Selection.Where(e => e is Unit && e.Owner == Game.Human && !inside.Contains(e))); if (inside.Count > 0) Select(inside.ToArray());
                }
                else
                {
                    Pick(mouse, out var e, out var n); bool twice = e && e == lastClicked && Time.unscaledTime - lastClick < .35f; lastClick = Time.unscaledTime; lastClicked = e;
                    if (e && twice && e.Owner == Game.Human) SelectAlike(e); else if (e && shift && e is Unit && e.Owner == Game.Human && Selection.All(o => o is Unit && o.Owner == Game.Human)) { if (!Selection.Remove(e)) Selection.Add(e); RefreshRings(); } else if (e) Select(e); else if (n) Select(n); else Select();
                }
                pressed = false; DragBox = null;
            }
            if (m.rightButton.wasPressedThisFrame && !overUi) Order(mouse, ctrl, shift);
            if ((hoverTimer -= Time.unscaledDeltaTime) < 0) { hoverTimer = .1f; HoverText = overUi || pressed ? null : Describe(mouse); }
        }

        string Describe(Vector2 mouse)
        {
            Pick(mouse, out var e, out var n);
            if (n) return n.Endless ? $"{n.Title}, {n.Workers}/{n.Slots} working" : $"{n.Title}, {(n.Growth < 1 ? "still growing" : Mathf.CeilToInt(n.Amount) + " " + Balance.NameOf(n.Kind))}";
            if (!e && GroundPoint(mouse, out var g)) foreach (var f in Game.Flotsam) if (f.Shown && Game.Flat(f.transform.position, g) < 6) return $"{f.Amount} {Balance.NameOf(f.Kind)} adrift. Sail there to take it on board";
            if (!e && GroundPoint(mouse, out var h)) foreach (var r in Game.Relics) if (!r.Carrier && !r.Home && Game.Fog.IsExplored(r.transform.position) && Game.Flat(r.transform.position, h) < 5) return "A relic of old times. A monk can carry it to a temple";
            return e ? e.Owner.IsWild ? $"{e.Title}{(e is Animal { Animal_: AnimalKind.Wolf } ? ", dangerous" : "")}" : e.Owner == Game.Human ? e.Title : $"{e.Owner.Name}: {e.Title}" : null;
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
            DrawPlans();
            foreach (var (go, target) in rings) { if (!target) { if (go) go.SetActive(false); continue; } var p = target.position; p.y = Mathf.Max(.45f, p.y + .35f); go.transform.position = p; }
            if ((markerAge += Time.unscaledDeltaTime) < .7f) marker.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, .6f, markerAge / .7f); else marker.SetActive(false);
            var h = Single<Building>(); Vector3? r = h && h.Trains.Any() ? h.RallyNode ? h.RallyNode.transform.position : h.RallyPoint : null; rally.gameObject.SetActive(r != null); if (r is { } q) rally.position = q + Vector3.up * .6f;
        }
    }
}
