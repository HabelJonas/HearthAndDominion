using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>How the rival fortifies its home, puts archers on the walls, and gets through yours.</summary>
    public sealed partial class ComputerPlayer
    {
        /// <summary>The stretches of the wall. Doors: where the gate of a stretch stands, zero for a stretch without one. Bounds: how far out the wall runs, in 16 directions.</summary>
        readonly List<Vector3> from = new(), to = new(), doors = new(), holes = new(); readonly List<float> bounds = new(); Vector3 middle; bool planned; int lap, quiet, check; float mason;
        static BuildingInfo InfoOf(BuildingKind k) => Balance.Buildings[k];
        public string Fortress => $"{from.Count} stretches with {doors.Count(d => d != default)} gates, round {(from.Count == 0 ? 0 : lap / from.Count)}";

        // ---------- the best line around the home ----------
        const int Ways = 16, Wide = 74; const float Grain = 3; static readonly float[] Reaches = { 50, 56, 62, 68, 74, 80, 88 };
        Vector3 Spot(int i, float r) => middle + Quaternion.Euler(0, i * 360f / Ways, 0) * Vector3.forward * r;

        /// <summary>Everything a wall has to go around: buildings, stone, gold, holy places and the landing of the Hearth.</summary>
        bool[] Obstacles()
        {
            var bad = new bool[Wide * Wide]; void Mark(Vector3 at, float reach, Footprint foot) { int r = Mathf.CeilToInt(reach / Grain) + 1, cx = Slot(at.x - middle.x), cz = Slot(at.z - middle.z); for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(Wide - 1, cz + r); z++) for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(Wide - 1, cx + r); x++) { var p = middle + new Vector3((x + .5f) * Grain - Wide * Grain / 2, 0, (z + .5f) * Grain - Wide * Grain / 2); if (foot != null ? foot.Distance(p) < 3.4f : Game.Flat(p, at) < reach) bad[z * Wide + x] = true; } }
            foreach (var n in game.Nodes) if (n.Kind != ResourceKind.Wood && !n.IsCarcass && !n.Owner && Game.Flat(n.Position, middle) < 115) Mark(n.Position, n.Radius + 2.6f, null); foreach (var r in game.Relics) if (!r.Home && !r.Carrier) Mark(r.transform.position, 5, null);
            foreach (var p in game.Players) foreach (var b in p.Buildings) if (!b.IsWall) Mark(b.Foot.Center, b.Foot.X + b.Foot.Z + 4, b.Foot); Mark(Me.Home.transform.position + Me.Home.transform.forward * 24, 17, null); return bad;
        }
        static int Slot(float d) => Mathf.FloorToInt((d + Wide * Grain / 2) / Grain);
        bool Blocked(bool[] bad, Vector3 p) { int x = Slot(p.x - middle.x), z = Slot(p.z - middle.z); return x >= 0 && z >= 0 && x < Wide && z < Wide && bad[z * Wide + x]; }

        /// <summary>
        /// In every direction the wall can run at different distances, or end in the sea where it is close. Of all closed lines this takes the one that is short, has the fewest holes and leaves the fewest buildings outside.
        /// </summary>
        void PlanRing()
        {
            planned = true; from.Clear(); to.Clear(); doors.Clear(); bounds.Clear(); var home = Me.Home; var inland = home.Doorstep - home.transform.position; inland.y = 0; middle = home.Doorstep + inland.normalized * 16; middle.y = 0; var map = game.Map; var bad = Obstacles(); var far = new List<float>[Ways]; var left = new float[Ways][];
            for (int i = 0; i < Ways; i++)
            {
                float land = 96; int wet = 0; for (float r = 8; r < 96; r += 2) if (map.HeightAt(Spot(i, r)) > .3f) wet = 0; else if (++wet == 3) { land = r - 4; break; }
                far[i] = Reaches.Where(r => r < land - 4 && !Blocked(bad, Spot(i, r)) && map.Nav.OnLand(Spot(i, r))).ToList(); if (land < 96) far[i].Add(-land - 3); if (far[i].Count == 0) far[i].Add(0); // below zero: ends in the sea, zero: nothing fits here
                left[i] = far[i].Select(r => r == 0 ? 6 : Me.Buildings.Count(b => !b.IsWall && !Balance.AtShore(b.Kind) && Game.Flat(b.transform.position, middle) > Mathf.Abs(r) - 4 && Quaternion.Angle(Quaternion.LookRotation(Flat(b.transform.position - middle)), Quaternion.Euler(0, i * 360f / Ways, 0)) <= 180f / Ways) * 1.3f).ToArray();
            }
            float Cost(int i, float r, float s)
            {
                if (r == 0 || s == 0) return 4; Vector3 a = Spot(i, Mathf.Abs(r)), b = Spot((i + 1) % Ways, Mathf.Abs(s)); int k = Mathf.CeilToInt(Game.Flat(a, b) / Grain); float sum = Mathf.Abs(Mathf.Abs(r) - Mathf.Abs(s)) * .05f, last = map.HeightAt(a);
                for (int j = 0; j <= k; j++) { var p = Vector3.Lerp(a, b, j / (float)k); float h = map.HeightAt(p); if (map.Nav.OnLand(p)) sum += .3f + (Blocked(bad, p) ? 3 : 0) + (Mathf.Abs(h - last) > 2.2f ? 2 : 0); last = h; } return sum;
            }
            var step = new float[Ways][,]; for (int i = 0; i < Ways; i++) { var a = far[i]; var b = far[(i + 1) % Ways]; step[i] = new float[a.Count, b.Count]; for (int x = 0; x < a.Count; x++) for (int y = 0; y < b.Count; y++) step[i][x, y] = Cost(i, a[x], b[y]); }
            float least = float.MaxValue; var pick = new int[Ways]; for (int start = 0; start < far[0].Count; start++) // the line has to end where it started
            {
                var cost = Enumerable.Repeat(float.MaxValue, far[0].Count).ToArray(); cost[start] = left[0][start]; var back = new int[Ways + 1][]; for (int i = 1; i <= Ways; i++)
                {
                    int k = i % Ways; var next = Enumerable.Repeat(float.MaxValue, far[k].Count).ToArray(); back[i] = new int[next.Length]; for (int y = 0; y < next.Length; y++) for (int x = 0; x < cost.Length; x++) if (cost[x] < float.MaxValue && cost[x] + step[i - 1][x, y] + (k == 0 ? 0 : left[k][y]) is var c && c < next[y]) { next[y] = c; back[i][y] = x; } cost = next;
                }
                if (cost[start] >= least) continue; least = cost[start]; for (int i = Ways, y = start; i > 0; i--) { y = back[i][y]; pick[i - 1] = y; }
            }
            Divide(Enumerable.Range(0, Ways).Select(i => far[i][pick[i]]).ToArray());
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > .01f ? v : Vector3.forward; }

        /// <summary>Makes stretches out of the line, leaves out the sea, and gives every part of the wall its gates.</summary>
        void Divide(float[] line)
        {
            foreach (float r in line) bounds.Add(r == 0 ? 64 : Mathf.Abs(r)); int first = System.Array.FindIndex(line, r => r <= 0); if (first < 0) first = 0; var part = new List<int>(); void Close() { if (part.Count > 0) Doors(part); part.Clear(); }
            for (int k = 0; k < Ways; k++)
            {
                int i = (first + k) % Ways, j = (i + 1) % Ways; if (line[i] <= 0) Close(); if (line[i] == 0 || line[j] == 0) { Close(); continue; } Vector3 a = Spot(i, Mathf.Abs(line[i])), b = Spot(j, Mathf.Abs(line[j])); float length = Game.Flat(a, b), begin = -1, end = 0; for (float d = 0; d <= length; d += 1) if (game.Map.HeightAt(Vector3.Lerp(a, b, d / length)) > .3f) { if (begin < 0) begin = d; end = d; }
                if (begin < 0) { Close(); continue; } begin = Mathf.Max(0, begin - 4); end = Mathf.Min(length, end + 4); if (end - begin < 4) { Close(); continue; } if (begin > 1) Close(); part.Add(from.Count); from.Add(Vector3.Lerp(a, b, begin / length)); to.Add(Vector3.Lerp(a, b, end / length)); doors.Add(default); if (end < length - 1) Close();
            }
            Close(); for (int i = from.Count - 1; i >= 0; i--) if (doors[i] == Vector3.one) { from.RemoveAt(i); to.RemoveAt(i); doors.RemoveAt(i); }
        }
        /// <summary>About every fourth stretch gets a gate. When none fits anywhere, one stretch stays open, so that nobody is shut out.</summary>
        void Doors(List<int> part)
        {
            int count = 1 + (part.Count - 1) / 4, made = 0; for (int g = 0; g < count; g++) { float want = (g + .5f) * part.Count / count - .5f; foreach (int i in part.OrderBy(i => Mathf.Abs(part.IndexOf(i) - want))) { if (doors[i] != default || part.Any(o => doors[o] != default && Mathf.Abs(part.IndexOf(o) - part.IndexOf(i)) < 2) || !Door(i, out var at)) continue; doors[i] = at; made++; break; } }
            if (made == 0) doors[part[part.Count / 2]] = Vector3.one; // marks it as left open
        }
        /// <summary>A place for a gate on this stretch: level ground, free on both sides, and room for whole pieces of wall beside it.</summary>
        bool Door(int i, out Vector3 at)
        {
            at = default; float l = Game.Flat(from[i], to[i]), half = Balance.GateLength / 2; var way = (to[i] - from[i]) / Mathf.Max(1, l); var across = new Vector3(-way.z, 0, way.x); var spots = new List<float> { half, l - half }; for (float x = half + 4.2f; x <= l - half - 4.2f; x += 1.5f) spots.Add(x); if (l >= 2 * half + 8.4f) spots.Add(l / 2);
            foreach (float x in spots.Where(x => x >= half && x <= l - half).OrderBy(x => Mathf.Abs(x - l / 2))) { var p = from[i] + way * x; if (!game.CanPlaceWall(Me, BuildingKind.Gate, p, Quaternion.LookRotation(across), Balance.GateLength, out _, false, false) || !Free(p + across * 7) || !Free(p - across * 7)) continue; at = p; return true; } return false;
        }
        bool Free(Vector3 p) => game.Map.Nav.IsWalkable(p, Me.Index);
        Quaternion Outward(Vector3 p) => Quaternion.LookRotation(Flat(p - middle));

        /// <summary>Lies this inside of the ring? Without a ring everything does.</summary>
        public bool Within(Vector3 p) { if (bounds.Count < Ways || from.Count == 0) return true; var d = p - middle; d.y = 0; float a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg * Ways / 360, Ways); int i = (int)a % Ways; return d.magnitude < Mathf.Lerp(bounds[i], bounds[(i + 1) % Ways], a - (int)a) - 6; }
        /// <summary>Would a building here stand where the wall is going to be?</summary>
        bool OnRing(Vector3 p, float room) { p.y = 0; for (int i = 0; i < from.Count; i++) { var v = to[i] - from[i]; var q = from[i] + v * Mathf.Clamp01(Vector3.Dot(p - from[i], v) / Mathf.Max(1, v.sqrMagnitude)); if (Game.Flat(p, q) < room + 3) return true; } return false; }

        // ---------- building it ----------
        bool Fortifies => level != Difficulty.Easy && Me.Age >= Age.Stronghold && (!planned || from.Count > 0 && lap < from.Count);
        Building GateOf(int i) => Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Gate && Game.Flat(b.transform.position, doors[i]) < 5);
        /// <summary>First the gates, so that nobody is shut out, then one stretch of wall after the other. Later rounds close what was broken.</summary>
        void Fortify()
        {
            if (level == Difficulty.Easy || Me.Age < Age.Stronghold || Me.VillagerCount < 14 || (mason -= 1) > 0) return; mason = 2; if (!planned) PlanRing(); if (from.Count == 0 || alarmed) return; Reconnect(); if ( Me.Buildings.Count(b => b.IsWall && !b.Complete) > 8) return;
            for (int i = 0; i < from.Count; i++)
            {
                if (doors[i] == default || GateOf(i)) continue; if (!Affords(InfoOf(BuildingKind.Gate).Cost)) return; var a = to[i] - from[i]; var turn = Quaternion.LookRotation(new Vector3(-a.z, 0, a.x)); if (Vector3.Dot(turn * Vector3.forward, doors[i] - middle) < 0) turn *= Quaternion.Euler(0, 180, 0);
                var g = game.PlaceGate(Me, BuildingKind.Gate, doors[i], turn); if (g) Send(g, 3); else { from.RemoveAt(i); to.RemoveAt(i); doors.RemoveAt(i); } return;
            }
            if (!Affords(InfoOf(BuildingKind.Wall).Cost * 6, 1.1f)) return; var made = Stretch(lap++ % from.Count); if (made.Count > 0) { quiet = 0; Send(made[0], 2); } else if (++quiet >= from.Count) mason = 12;
        }
        List<Building> Stretch(int i)
        {
            Vector3 a = from[i], b = to[i]; var gate = doors[i] == default ? null : GateOf(i); if (!gate) return Raise(a, b); Vector3 j = gate.Joint(0), k = gate.Joint(1); if (Game.Flat(a, j) > Game.Flat(a, k)) (j, k) = (k, j);
            var made = new List<Building>(); if (Game.Flat(a, j) > 2) made.AddRange(Raise(j, a)); if (Game.Flat(k, b) > 2) made.AddRange(Raise(k, b)); return made;
        }
        /// <summary>Places a line of walls, but leaves the holes open that are there on purpose.</summary>
        List<Building> Raise(Vector3 a, Vector3 b)
        {
            var way = b - a; if (!holes.Exists(h => Game.Flat(h, a + way * Mathf.Clamp01(Vector3.Dot(h - a, way) / Mathf.Max(1, way.sqrMagnitude))) < 4)) return game.PlaceWall(Me, BuildingKind.Wall, a, b);
            var made = new List<Building>(); foreach (var s in game.WallLine(Me, BuildingKind.Wall, a, b)) { if (s.Stands || s.Problem != null || holes.Exists(h => Game.Flat(h, s.At) < 4)) continue; var half = s.Turn * Vector3.right * (s.Length / 2); made.AddRange(game.PlaceWall(Me, BuildingKind.Wall, s.At - half, s.At + half)); } return made;
        }
        void Leave(Building wall) { var p = wall.Foot.Center; p.y = 0; holes.Add(p); game.Demolish(wall); }
        /// <summary>Nobody may be shut out by the own walls. This looks at one building or one person after the other, and where there is no way home, the wall gets another gate or a hole.</summary>
        void Reconnect()
        {
            var stuck = Me.Buildings.FirstOrDefault(b => b.Info.Part == WallPart.Piece && !b.Complete && b.CutOff); if (stuck) { Leave(stuck); return; } // where no villager gets to, no enemy does either
            var home = Me.Home.Doorstep; Vector3 lost; System.Func<Vector3, bool> meets; int turn = check++ / 2; if (check % 2 == 0)
            {
                var all = Me.Buildings.Where(b => b.Complete && !b.IsWall && b != Me.Home && game.SameLand(b.transform.position, home)).ToList(); if (all.Count == 0) return; var house = all[turn % all.Count]; if (Open(home, house)) return; lost = house.transform.position; meets = p => Open(p, house);
            }
            else { var all = Me.Entities.OfType<Unit>().Where(u => u.Present && u is not Ship && !u.OnTop && !u.Climbs && game.SameLand(u.transform.position, home)).ToList(); if (all.Count == 0) return; lost = all[turn % all.Count].transform.position; if (Way(lost, home)) return; meets = p => Way(lost, p); }
            foreach (var w in Me.Buildings.Where(b => b.Info.Part == WallPart.Piece).OrderBy(b => b.Foot.Distance(lost)).Take(14).ToList())
            {
                Vector3 p = w.Foot.Center + w.Foot.Forward * 5, q = w.Foot.Center - w.Foot.Forward * 5; if (!Free(p) || !Free(q)) continue; bool inside = Way(p, home); if (inside == Way(q, home) || !meets(inside ? q : p)) continue;
                var gate = Affords(InfoOf(BuildingKind.Gate).Cost) ? game.PlaceGate(Me, BuildingKind.Gate, w.transform.position, Outward(w.transform.position)) : null; if (gate) Send(gate, 3); else Leave(w); return;
            }
        }
        void Send(Building site, int count) { foreach (var v in Me.Villagers.Where(v => v.Present && !v.IsHunter && v.Task is VillagerTask.Idle or VillagerTask.Gathering && game.SameLand(v.transform.position, site.transform.position)).OrderBy(v => Game.Flat(v.transform.position, site.transform.position) + v.Carrying * 2).Take(count).ToList()) v.Build(site); }

        /// <summary>Towers stand where two stretches of the wall meet, or around the home as long as there is none.</summary>
        bool Towers()
        {
            if (level == Difficulty.Easy && Me.Age < Age.Kingdom) return false; int age = (int)Me.Age - (int)Age.Stronghold; if (age < 0) return false; foreach (var (kind, count) in new[] { (BuildingKind.ArrowTower, 2 + age), (BuildingKind.BallistaTower, 1 + age), (BuildingKind.FireTower, age), (BuildingKind.CatapultTower, age) })
            {
                if (Count(kind) >= count || game.WhyNot(Me, kind) != null || !Affords(InfoOf(kind).Cost, 1.2f)) continue; if (from.Count == 0) { if (level == Difficulty.Easy || planned) return Place(kind, 34, 70, true); return false; }
                float Room(Vector3 p) => Me.Buildings.Where(b => b.Info.Part == WallPart.Tower).Select(b => Game.Flat(b.transform.position, p)).DefaultIfEmpty(99).Min(); foreach (var p in from.Concat(to).OrderByDescending(p => Mathf.Min(Room(p), 60) + Range(0, 20)).Take(6)) { if (Room(p) < 12 || !Way(Me.Home.Doorstep, p + Flat(middle - p).normalized * 6)) continue; var tower = game.PlaceGate(Me, kind, p, Outward(p)); if (tower) { Send(tower, 2); return true; } }
            }
            return false;
        }

        // ---------- people on the walls ----------
        readonly Dictionary<int, float> grounded = new();
        /// <summary>Some archers always keep watch over the gates. In danger more of them go up where the enemy is. Whoever finds no way up is not asked again for a while.</summary>
        void Garrison()
        {
            if (Me.Age < Age.Stronghold) return; int want = (level == Difficulty.Easy ? 2 : (int)Me.Age * 2) * (alarmed ? 2 : 1); if (Me.Soldiers.Count(s => s.Bound) >= want) return; var archer = Me.Soldiers.FirstOrDefault(s => s.CanMan && s.Present && !s.Bound && (s.IsIdle || alarmed && !s.IsAttacking) && !force.Contains(s) && grounded.GetValueOrDefault(s.Id) <= game.Clock && game.SameLand(s.transform.position, Me.Home.Doorstep)); if (!archer) return;
            Building best = null; float bd = float.MaxValue; foreach (var b in Me.Buildings) { if (!b.Complete || b.Info.Walk <= 0 || b.Guards.Count >= b.Posts) continue; float d = b.Guards.Count * 9 + (alarmed ? Game.Flat(b.transform.position, alarmAt) : (b.Kind == BuildingKind.Gate ? 0 : 30) + Game.Flat(b.transform.position, archer.transform.position) * .2f); if (d < bd) { bd = d; best = b; } } if (best && (!alarmed || bd < 90) && !(Way(archer.transform.position, Me.Home.Doorstep) && archer.Man(best))) grounded[archer.Id] = game.Clock + 30;
        }

        // ---------- siege weapons ----------
        int FoeWalls => Foe.Buildings.Count(b => b.Info.Stone && (b.IsWall || b.Kind == BuildingKind.Castle));
        /// <summary>The more walls the enemy has, the more siege weapons are needed.</summary>
        void Arm()
        {
            if (level == Difficulty.Peaceful) return; var shop = Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.SiegeWorkshop && b.Complete && b.Queued == 0); if (!shop) return; int walls = FoeWalls; bool easy = level == Difficulty.Easy;
            foreach (var (kind, count) in new[] { (UnitKind.Ram, walls > 6 ? 3 : walls > 0 ? 2 : 1), (UnitKind.Catapult, easy ? 0 : Foe.Buildings.Count(b => b.Info.Arm != null) > 1 ? 3 : walls > 4 ? 2 : 1), (UnitKind.SiegeTower, walls > 6 && !easy ? 1 : 0), (UnitKind.Ballista, easy ? 0 : 1) }) if (Me.CountOf(kind) < count && shop.WhyNot(kind) == null && Affords(Me.CostOf(kind)) && shop.Train(kind)) { shop.RallyPoint ??= Muster(); return; }
        }
        /// <summary>Nobody marches against a fortress without rams or catapults, as long as there is hope to get some.</summary>
        bool Unarmed(List<Soldier> ready) => FoeWalls > 6 && since < 330 && Count(BuildingKind.SiegeWorkshop) > 0 && ready.Count(s => s.Kind is UnitKind.Ram or UnitKind.Catapult) < 2;

        readonly List<Vector3> route = new(); Building gap; Vector3 camp, foot; float stormed, waited; bool gathered; readonly List<Soldier> wave = new();
        /// <summary>Is there a way from here to a building without breaking anything?</summary>
        bool Open(Vector3 a, Building b) => game.Map.Nav.FindPath(a, b.transform.position, false, route, b.Foot, .8f, Me.Index) && game.Map.Nav.Arrives;

        /// <summary>How far a building shoots. 0 when it does not.</summary>
        static float Shoots(Building b) => !b.Complete ? 0 : b.Info.Arm != null ? b.Info.Arm.Range : b.Arrows > 0 ? Balance.ArrowRange : 0;
        /// <summary>
        /// The piece of wall where it is easiest to get in: few towers around, level ground, not far, and behind it a way to the goal.
        /// </summary>
        Building Weakest(Vector3 here, Building next)
        {
            var guns = Foe.Buildings.Where(b => Shoots(b) > 0).ToList(); Vector3 Side(Building b, float d) => b.Foot.Center + b.Foot.Forward * (d * (Vector3.Dot(b.Foot.Forward, b.Foot.Center - next.Foot.Center) < 0 ? -1 : 1));
            float Hard(Building b) { var p = Side(b, 7); return guns.Sum(g => Game.Flat(g.Foot.Center, p) < Shoots(g) + 2 ? g.Info.Arm != null ? 1.4f : 1 : 0) + b.Guards.Count * .3f + game.Map.SlopeAt(p.x, p.z) * 5 + Game.Flat(p, here) / 45 + (b.Info.Part == WallPart.Gate ? .8f : 0) + (Free(p) ? 0 : 20); }
            Building best = null; float least = float.MaxValue; foreach (var b in Foe.Buildings.Where(b => b.Info.Closes && game.SameLand(Side(b, 7), here)).OrderBy(Hard).Take(14))
            {
                if (!Way(here, Side(b, 7))) continue; float risk = Hard(b); Along(here, 8, x => { risk += guns.Count(g => Game.Flat(g.Foot.Center, x) < Shoots(g)) * .13f; return true; }); // marching along the towers is dangerous
                if (risk < least && Free(Side(b, -6)) && Open(Side(b, -6), next)) { least = risk; best = b; }
            }
            return best ? best : game.WallOf(game.Map.Nav.FindBreach(here, next.transform.position, next.Foot, Me.Index));
        }
        bool Way(Vector3 a, Vector3 b) => game.Map.Nav.FindPath(a, b, false, route, null, .8f, Me.Index) && game.Map.Nav.Arrives;
        /// <summary>Goes along the route that was found last, step by step, until told to stop.</summary>
        void Along(Vector3 from, float step, System.Func<Vector3, bool> see) { var p = from; foreach (var q in route) { float d = Game.Flat(p, q); for (float t = 0; t < d; t += step) if (!see(Vector3.Lerp(p, q, t / d))) return; p = q; } }
        /// <summary>Where the army gathers: the last place on the way to the breach that no tower can reach.</summary>
        Vector3 Camp(Vector3 here, Vector3 front)
        {
            var guns = Foe.Buildings.Where(b => Shoots(b) > 0).ToList(); bool Safe(Vector3 p) => !guns.Exists(g => Game.Flat(g.Foot.Center, p) < Shoots(g) + 7); var end = gap.Foot.Center + front * 7;
            foreach (var start in ByLand ? new[] { Muster(), here } : new[] { here }) { if (!Safe(start) || !Way(start, end)) continue; var last = start; Along(start, 4, x => { if (!Safe(x) || Game.Flat(x, end) < 32) return false; last = x; return true; }); return game.Map.OnGround(last); }
            var p = gap.Foot.Center; for (float d = 46; d <= 94; d += 8) { if (!game.Map.Nav.NearestOn(gap.Foot.Center + front * d, here, 30, out var q, Me.Index)) continue; p = q; if (Safe(q)) break; } return p;
        }

        /// <summary>
        /// When walls close every way: everyone gathers out of reach of the towers. Catapults shoot at the towers first, then rams break one piece of the wall and the siege tower lets down its bridge beside it, and when the wall is about to fall, all the others come running.
        /// If too few are left, the rest goes back and waits for new ones.
        /// </summary>
        /// <returns>False when the way is open.</returns>
        bool Besiege(List<Soldier> active, Building next, Vector3 mid)
        {
            var lead = active.OrderBy(s => Game.Flat(s.transform.position, mid)).First(s => !s.Climbs || active.TrueForAll(o => o.Climbs)); var here = lead.transform.position; if (lead.Climbs || Open(here, next)) { if (gap is not null) { wave.Clear(); wave.AddRange(active.Where(s => Game.Flat(s.transform.position, foot) < Game.Flat(camp, foot) + 24)); } gap = null; return false; }
            if (!gap.Here()) { gap = Weakest(here, next); if (!gap) return false; var away = Flat(gap.Foot.Center - next.Foot.Center); var front = gap.Foot.Forward * (Vector3.Dot(gap.Foot.Forward, away) < 0 ? -1 : 1); camp = Camp(here, front); foot = game.Map.OnGround(gap.Foot.Center + front * 9); stormed = Mathf.Min(stormed, 60); }
            bool shop = Count(BuildingKind.SiegeWorkshop) > 0, bridge = active.Exists(s => s.Docked), throwers = active.Exists(s => s.Kind == UnitKind.Catapult), rams = active.Exists(s => s.Kind == UnitKind.Ram), engines = rams || throwers || active.Exists(s => s.Docks); float apart = Game.Flat(camp, foot); int near = active.Count(s => Game.Flat(s.transform.position, camp) < 30);
            if (!gathered) { waited += 3; if (near >= active.Count * .7f && (engines || !shop || waited > 160) || waited > 260 && near >= 6) { gathered = true; stormed = 0; } }
            else { stormed += 3; int ahead = active.Count(s => Game.Flat(s.transform.position, foot) < apart + 24); if (ahead < 5 || !engines && !bridge && shop && ahead < 12) { gathered = false; waited = 0; } }
            bool push = gathered && !(throwers && stormed < 130 && Foe.Buildings.Any(b => b.Info.Arm != null && b.Complete && Game.Flat(b.Foot.Center, foot) < b.Info.Arm.Range)), charge = push && (bridge || !rams || gap.Life < .55f || stormed > 200); float pace = active.Min(s => s.Info.Speed);
            foreach (var s in active)
            {
                if (s.Climbs || s.Docks) continue; bool go = s.Kind switch { UnitKind.Catapult => gathered, UnitKind.Ram or UnitKind.SiegeTower => push, _ => charge }; if (go && Game.Flat(s.transform.position, foot) > apart + 24 && Game.Flat(s.transform.position, camp) > 32) go = false; // whoever comes later meets the others at the camp first
                if (!go) { if (Game.Flat(s.transform.position, camp) > 18 && (s.IsIdle || Game.Flat(s.Goal, camp) > 30 && !s.IsAttacking)) { s.AttackMove(camp); s.Passes = true; s.Pace = gathered ? null : pace; } continue; }
                switch (s.Kind)
                {
                    case UnitKind.SiegeTower: var wall = Foe.Buildings.Where(b => b.Complete && b != gap && b.Info.Walk > 0 && b.Info.Part == WallPart.Piece && Game.Flat(b.Foot.Center, gap.Foot.Center) is > 10 and < 50).OrderBy(b => Game.Flat(b.Foot.Center, gap.Foot.Center)).FirstOrDefault(); if (wall) s.Dock(wall); break;
                    case UnitKind.Ram: if (s.Foe != gap) s.Assault(gap); break;
                    case UnitKind.Catapult: if (!Throws(s) && s.IsIdle) s.Assault(gap); break;
                    default:
                        if (bridge && s.Class is UnitClass.Infantry or UnitClass.Ranged) { if (s.IsIdle || !s.IsAttacking && !s.IsMoving) s.AttackMove(next.Foot.Edge(s.transform.position, 3)); }
                        else if (s.IsSiege || s.Class == UnitClass.Ranged || rams && gap.Life < .55f) { if (s.IsIdle && Game.Flat(s.transform.position, foot) > 9) s.AttackMove(foot); } else if (s.Foe != gap && !s.IsAttacking) s.Assault(gap); break;
                }
            }
            return true;
        }
        /// <summary>Behind the walls of a fortress, small groups would fall one after the other. Whoever comes later waits at the camp until there are enough for the next wave.</summary>
        List<Soldier> Together(List<Soldier> active)
        {
            if (!ByLand || camp == default || FoeWalls < 6) return active; wave.RemoveAll(s => !s.Here()); var late = active.Where(s => !wave.Contains(s)).ToList(); var there = late.Where(s => Game.Flat(s.transform.position, camp) < 30).ToList();
            if (there.Count >= 12 || there.Count > 3 && (waited += 3) > 90) { wave.AddRange(there); waited = 0; } foreach (var s in late) if (!wave.Contains(s) && !s.IsAttacking && Game.Flat(s.transform.position, camp) > 18 && (s.IsIdle || Game.Flat(s.Goal, camp) > 30)) { s.AttackMove(camp); s.Passes = true; } return active.Where(wave.Contains).ToList();
        }
        /// <summary>Catapults first shoot at what shoots back, then at the wall that has to fall, then at everything in reach.</summary>
        bool Throws(Soldier s) { if (s.IsAttacking && s.Foe is Building) return true; var target = Foe.Buildings.Where(b => b.Foot.Distance(s.transform.position) is < 78 and > 17).OrderBy(b => b.Foot.Distance(s.transform.position) - (b.Info.Arm != null || b.Arrows > 0 ? 40 : 0) - (b == gap ? 25 : 0) + (b.Info.Closes ? 12 : 0)).FirstOrDefault(); if (!target) return false; s.Assault(target); return true; }
        /// <summary>What siege weapons do when nothing is in the way. True when the others do not have to care for them.</summary>
        bool Engines(Soldier s, Vector3 mid)
        {
            if (s.Kind == UnitKind.SiegeTower) { if (!s.IsMoving && Game.Flat(s.transform.position, mid) > 16) s.MoveTo(mid); return true; } return s.Kind == UnitKind.Catapult && Throws(s);
        }
    }
}
