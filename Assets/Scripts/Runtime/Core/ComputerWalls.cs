using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>How the rival fortifies its home, puts archers on the walls, and gets through yours.</summary>
    public sealed partial class ComputerPlayer
    {
        /// <summary>The stretches of the wall, from the middle of one square to that of another. Doors: where the gate of a stretch stands, zero for a stretch without one. Bent: which part of a stretch comes last, the straight one or the one at 45 degrees. Bounds: how far out the wall runs, in 16 directions.</summary>
        readonly List<Vector3> from = new(), to = new(), doors = new(), holes = new(); readonly List<bool> bent = new(); readonly List<float> bounds = new(); Vector3 middle; bool planned; int lap, quiet, check; float mason;
        static BuildingInfo InfoOf(BuildingKind k) => Balance.Buildings[k];
        public string Fortress => $"{from.Count} stretches with {doors.Count(d => d != default)} gates, round {(from.Count == 0 ? 0 : lap / from.Count)}";
        internal Vector3 Middle => middle;
        /// <summary>The stretches of the ring, for tests.</summary>
        internal IEnumerable<(Vector3 from, Vector3 to, bool late, Vector3 door)> Ring => from.Select((f, i) => (f, to[i], bent[i], doors[i]));

        // ---------- the best line around the home ----------
        const int Ways = 16, Wide = 74; static readonly float[] Reaches = { 50, 56, 62, 68, 74, 80, 88 };
        /// <summary>The square in one of 16 directions. All of those with the same distance lie on an octagon, whose sides are straight or at exactly 45 degrees.</summary>
        Vector2Int Post(int i, float r)
        {
            int far = Mathf.RoundToInt(r / Raster.Side), side = Mathf.RoundToInt(far * .4142f); if ((side + far & 1) != 0) side += side < far * .4142f ? 1 : -1; int half = (side + far) / 2; var p = (i & 3) switch { 0 => new Vector2Int(0, far), 1 => new(side, far), 2 => new(half, half), _ => new(far, side) }; for (int q = i / 4 & 3; q > 0; q--) p = new(p.y, -p.x); return Raster.At(middle) + p;
        }
        Vector3 Spot(int i, float r) => Raster.Middle(Post(i, r));

        /// <summary>Everything a wall has to go around: buildings, stone, gold, holy places and the landing of the Hearth.</summary>
        bool[] Obstacles()
        {
            var bad = new bool[Wide * Wide]; var mid = Raster.At(middle); void Mark(Vector3 at, float reach, Footprint foot) { int r = Mathf.CeilToInt(reach / Raster.Side) + 1; var c = Raster.At(at); for (int z = -r; z <= r; z++) for (int x = -r; x <= r; x++) { var s = c + new Vector2Int(x, z); int k = Slot(s); if (k < 0) continue; var p = Raster.Middle(s); if (foot != null ? foot.Distance(p) < 4 : Game.Flat(p, at) < reach) bad[k] = true; } }
            foreach (var n in game.Nodes) if (n.Kind != ResourceKind.Wood && !n.IsCarcass && !n.Owner && Game.Flat(n.Position, middle) < 115) Mark(n.Position, n.Radius + 2.6f, null); foreach (var r in game.Relics) if (!r.Home && !r.Carrier) Mark(r.transform.position, 5, null);
            foreach (var p in game.Players) foreach (var b in p.Buildings) if (!b.IsWall) Mark(b.Foot.Center, b.Foot.X + b.Foot.Z + 4, b.Foot); Mark(Me.Home.transform.position + Me.Home.transform.forward * 24, 17, null); return bad;
        }
        int Slot(Vector2Int s) { s -= Raster.At(middle) - new Vector2Int(Wide / 2, Wide / 2); return s.x >= 0 && s.y >= 0 && s.x < Wide && s.y < Wide ? s.y * Wide + s.x : -1; }
        bool Blocked(bool[] bad, Vector2Int s) => Slot(s) is >= 0 and var k && bad[k];

        /// <summary>
        /// In every direction the wall can run at different distances, or end in the sea where it is close. Of all closed lines this takes the one that is short, has the fewest holes and leaves the fewest buildings outside.
        /// </summary>
        void PlanRing()
        {
            planned = true; from.Clear(); to.Clear(); doors.Clear(); bent.Clear(); bounds.Clear(); ring = null; var home = Me.Home; var inland = home.Doorstep - home.transform.position; inland.y = 0; middle = Raster.Middle(Raster.At(home.Doorstep + inland.normalized * 16)); var map = game.Map; var bad = Obstacles(); var far = new List<float>[Ways]; var left = new float[Ways][];
            for (int i = 0; i < Ways; i++)
            {
                float land = 96; int wet = 0; for (float r = 9; r < 96; r += Raster.Side) if (map.HeightAt(Spot(i, r)) > .3f) wet = 0; else if (++wet == 2) { land = r - 3; break; }
                far[i] = Reaches.Where(r => r < land - 4 && !Blocked(bad, Post(i, r)) && map.Nav.OnLand(Spot(i, r))).ToList(); if (land < 96) far[i].Add(-land - 3); if (far[i].Count == 0) far[i].Add(0); // below zero: ends in the sea, zero: nothing fits here
                left[i] = far[i].Select(r => r == 0 ? 6 : Me.Buildings.Count(b => !b.IsWall && !Balance.AtShore(b.Kind) && Game.Flat(b.transform.position, middle) > Mathf.Abs(r) - 4 && Quaternion.Angle(Quaternion.LookRotation(Flat(b.transform.position - middle)), Quaternion.Euler(0, i * 360f / Ways, 0)) <= 180f / Ways) * 1.3f).ToArray();
            }
            float Cost(int i, float r, float s, out bool late)
            {
                late = false; if (r == 0 || s == 0) return 4; float least = float.MaxValue; for (int k = 0; k < 2; k++)
                {
                    var way = Raster.Way(Post(i, Mathf.Abs(r)), Post((i + 1) % Ways, Mathf.Abs(s)), k > 0); float sum = Mathf.Abs(Mathf.Abs(r) - Mathf.Abs(s)) * .05f, last = map.HeightAt(Raster.Middle(way[0])); bool bends = false; for (int j = 0; j < way.Count; j++)
                    {
                        var p = Raster.Middle(way[j]); float h = map.HeightAt(p); if (map.Nav.OnLand(p)) sum += .3f + (Blocked(bad, way[j]) ? 3 : 0) + (Mathf.Abs(h - last) > 2.2f ? 2 : 0); last = h; if (j > 1 && way[j] - way[j - 1] != way[j - 1] - way[j - 2]) bends = true;
                    }
                    if (bends) sum += .5f; if (sum < least) { least = sum; late = k > 0; }
                }
                return least;
            }
            var step = new float[Ways][,]; for (int i = 0; i < Ways; i++) { var a = far[i]; var b = far[(i + 1) % Ways]; step[i] = new float[a.Count, b.Count]; for (int x = 0; x < a.Count; x++) for (int y = 0; y < b.Count; y++) step[i][x, y] = Cost(i, a[x], b[y], out _); }
            float least = float.MaxValue; var pick = new int[Ways]; for (int start = 0; start < far[0].Count; start++) // the line has to end where it started
            {
                var cost = Enumerable.Repeat(float.MaxValue, far[0].Count).ToArray(); cost[start] = left[0][start]; var back = new int[Ways + 1][]; for (int i = 1; i <= Ways; i++)
                {
                    int k = i % Ways; var next = Enumerable.Repeat(float.MaxValue, far[k].Count).ToArray(); back[i] = new int[next.Length]; for (int y = 0; y < next.Length; y++) for (int x = 0; x < cost.Length; x++) if (cost[x] < float.MaxValue && cost[x] + step[i - 1][x, y] + (k == 0 ? 0 : left[k][y]) is var c && c < next[y]) { next[y] = c; back[i][y] = x; } cost = next;
                }
                if (cost[start] >= least) continue; least = cost[start]; for (int i = Ways, y = start; i > 0; i--) { y = back[i][y]; pick[i - 1] = y; }
            }
            var line = Enumerable.Range(0, Ways).Select(i => far[i][pick[i]]).ToArray(); Divide(line, Enumerable.Range(0, Ways).Select(i => { Cost(i, line[i], line[(i + 1) % Ways], out bool late); return late; }).ToArray());
        }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude > .01f ? v : Vector3.forward; }

        /// <summary>Makes stretches out of the line, leaves out the sea, and gives every part of the wall its gates.</summary>
        void Divide(float[] line, bool[] late)
        {
            for (int i = 0; i < Ways; i++) bounds.Add(line[i] == 0 ? 64 : Game.Flat(Spot(i, Mathf.Abs(line[i])), middle)); int first = System.Array.FindIndex(line, r => r <= 0); if (first < 0) first = 0; var part = new List<int>(); void Close() { if (part.Count > 0) Doors(part); part.Clear(); }
            for (int k = 0; k < Ways; k++)
            {
                int i = (first + k) % Ways, j = (i + 1) % Ways; if (line[i] <= 0) Close(); if (line[i] == 0 || line[j] == 0) { Close(); continue; } var way = Raster.Way(Post(i, Mathf.Abs(line[i])), Post(j, Mathf.Abs(line[j])), late[i]); bool Land(Vector2Int s) => game.Map.HeightAt(Raster.Middle(s)) > .3f; int begin = way.FindIndex(Land), end = way.FindLastIndex(Land);
                if (begin < 0) { Close(); continue; } begin = Mathf.Max(0, begin - 2); end = Mathf.Min(way.Count - 1, end + 2); if (end - begin < 2) { Close(); continue; } if (begin > 0) Close(); part.Add(from.Count); from.Add(Raster.Middle(way[begin])); to.Add(Raster.Middle(way[end])); bent.Add(late[i]); doors.Add(default); if (end < way.Count - 1) Close();
            }
            Close(); for (int i = from.Count - 1; i >= 0; i--) if (doors[i] == Vector3.one) Forget(i);
        }
        void Forget(int i) { from.RemoveAt(i); to.RemoveAt(i); doors.RemoveAt(i); bent.RemoveAt(i); ring = null; }
        /// <summary>About every fourth stretch gets a gate. When none fits anywhere, one stretch stays open, so that nobody is shut out.</summary>
        void Doors(List<int> part)
        {
            int count = 1 + (part.Count - 1) / 4, made = 0; for (int g = 0; g < count; g++) { float want = (g + .5f) * part.Count / count - .5f; foreach (int i in part.OrderBy(i => Mathf.Abs(part.IndexOf(i) - want))) { if (doors[i] != default || part.Any(o => doors[o] != default && Mathf.Abs(part.IndexOf(o) - part.IndexOf(i)) < 2) || !Door(i, out var at)) continue; doors[i] = at; made++; break; } }
            if (made == 0) doors[part[part.Count / 2]] = Vector3.one; // marks it as left open
        }
        List<Vector2Int> WayOf(int i) => Raster.Way(Raster.At(from[i]), Raster.At(to[i]), bent[i]);
        /// <summary>A place for a gate on this stretch: enough squares in one line, level ground, and free on both sides.</summary>
        bool Door(int i, out Vector3 at)
        {
            at = default; var way = WayOf(i); var fits = new List<(float off, Vector3 p, Vector3 mid)>(); for (int k = 0; k + 1 < way.Count; k++)
            {
                var d = way[k + 1] - way[k]; int n = d.x != 0 && d.y != 0 ? Balance.GateCorners : Balance.GateSquares, last = k + n - 1; if (last >= way.Count) continue; bool even = true; for (int j = k; j < last; j++) even &= way[j + 1] - way[j] == d; if (!even) continue; var mid = (Raster.Middle(way[k]) + Raster.Middle(way[last])) / 2; fits.Add((Mathf.Abs(k + last - way.Count + 1) + (k == 0 || last == way.Count - 1 ? 3 : 0), Gatehouse(mid, d, out _), mid));
            }
            foreach (var (_, p, mid) in fits.OrderBy(f => f.off)) { var turn = Facing(mid, way); if (!game.CanPlaceWall(Me, BuildingKind.Gate, p, turn, out _, false, false)) continue; var f = turn * Vector3.forward; if (!Free(mid + f * 9) || !Free(mid - f * 5)) continue; at = p; return true; } return false;
        }
        /// <summary>The middle of a gate whose line has this middle and runs in this direction, with its front to the outside.</summary>
        Vector3 Gatehouse(Vector3 mid, Vector2Int along, out Quaternion turn) { turn = Raster.Turn(Raster.Eighth(Quaternion.LookRotation(new Vector3(-along.y, 0, along.x)))); if (Vector3.Dot(turn * Vector3.forward, mid - middle) < 0) turn *= Quaternion.Euler(0, 180, 0); return mid + turn * Vector3.forward * ((InfoOf(BuildingKind.Gate).Plot.y - 1) * Raster.Side / 2); }
        /// <summary>Which way a gate at this place of a stretch looks.</summary>
        Quaternion Facing(Vector3 p, List<Vector2Int> way) { int k = 0; float bd = float.MaxValue; for (int j = 0; j + 1 < way.Count; j++) { float d = Game.Flat((Raster.Middle(way[j]) + Raster.Middle(way[j + 1])) / 2, p); if (d < bd) { bd = d; k = j; } } Gatehouse(Raster.Middle(way[k]), way[k + 1] - way[k], out var turn); return turn; }
        bool Free(Vector3 p) => game.Map.Nav.IsWalkable(p, Me.Index);
        Quaternion Outward(Vector3 p) => Quaternion.LookRotation(Flat(p - middle));

        /// <summary>Lies this inside of the ring? Without a ring everything does.</summary>
        public bool Within(Vector3 p) { if (bounds.Count < Ways || from.Count == 0) return true; var d = p - middle; d.y = 0; float a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg * Ways / 360, Ways); int i = (int)a % Ways; return d.magnitude < Mathf.Lerp(bounds[i], bounds[(i + 1) % Ways], a - (int)a) - 6; }
        [Unsaved] HashSet<Vector2Int> ring;
        /// <summary>Would a building here stand where the wall is going to be, or right beside it?</summary>
        bool OnRing(BuildingKind kind, Vector3 p, Quaternion turn)
        {
            if (ring == null) { ring = new(); for (int i = 0; i < from.Count; i++) foreach (var s in WayOf(i)) for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++) ring.Add(s + new Vector2Int(x, z)); } return ring.Count > 0 && Game.Squares(kind, p, turn).Any(ring.Contains);
        }

        // ---------- building it ----------
        bool Fortifies => level != Difficulty.Easy && Me.Age >= Age.Stronghold && (!planned || from.Count > 0 && lap < from.Count);
        Building GateOf(int i) => Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Gate && Game.Flat(b.transform.position, doors[i]) < 5);
        /// <summary>First the gates, so that nobody is shut out, then one stretch of wall after the other. Later rounds close what was broken.</summary>
        void Fortify()
        {
            if (level == Difficulty.Easy || Me.Age < Age.Stronghold || Me.VillagerCount < 14 || (mason -= 1) > 0) return; mason = 2; if (!planned) PlanRing(); if (from.Count == 0 || alarmed) return; Reconnect(); if (Me.Buildings.Count(b => b.IsWall && !b.Complete) > 16) return;
            for (int i = 0; i < from.Count; i++)
            {
                if (doors[i] == default || GateOf(i)) continue; if (!Affords(InfoOf(BuildingKind.Gate).Cost)) return; 
                var g = game.PutGate(Me, BuildingKind.Gate, doors[i], Facing(doors[i], WayOf(i))); if (g) Send(g, 3); else Forget(i); return;
            }
            if (!Affords(InfoOf(BuildingKind.Wall).Cost * 12, 1.1f)) return; int next = lap++ % from.Count; var made = Raise(from[next], to[next], bent[next]); if (made.Count > 0) { quiet = 0; Send(made[0], 2); } else if (++quiet >= from.Count) mason = 12;
        }
        /// <summary>Places a line of walls, but leaves the holes open that are there on purpose. Gates that stand in it already stay as they are.</summary>
        List<Building> Raise(Vector3 a, Vector3 b, bool late) => game.PlaceWall(Me, BuildingKind.Wall, game.WallLine(Me, BuildingKind.Wall, a, b, late).Where(s => !IsHole(s.At, 2)));
        void Leave(Building wall) { var p = wall.Foot.Center; p.y = 0; holes.Add(p); game.Demolish(wall); }
        /// <summary>No house may be shut out by the own walls. This looks at one after the other, and where there is no way to it, the wall gets another gate or a hole.</summary>
        void Reconnect()
        {
            var stuck = Me.Buildings.FirstOrDefault(b => b.Info.Part is WallPart.Piece or WallPart.Gate && !b.Complete && b.CutOff); if (stuck) { Leave(stuck); return; } // where no villager gets to, no enemy does either
            var home = Me.Home.Doorstep; var all = Me.Buildings.Where(b => b.Complete && !b.IsWall && b != Me.Home && game.SameShore(b.transform.position, home)).ToList(); if (all.Count == 0) return; var house = all[check++ % all.Count]; if (!Open(home, house)) OpenWall(house.transform.position, home, p => Open(p, house));
        }
        void Send(Building site, int count) { foreach (var v in Me.Villagers.Where(v => v.Present && !v.IsHunter && v.Task is VillagerTask.Idle or VillagerTask.Gathering && game.SameShore(v.transform.position, site.transform.position)).OrderBy(v => Game.Flat(v.transform.position, site.transform.position) + v.Carrying * 2).Take(count).ToList()) v.Build(site); }

        /// <summary>Towers stand where two stretches of the wall meet, or around the home as long as there is none.</summary>
        bool Towers()
        {
            if (level == Difficulty.Easy && Me.Age < Age.Kingdom) return false; int age = (int)Me.Age - (int)Age.Stronghold; if (age < 0) return false; foreach (var (kind, count) in new[] { (BuildingKind.ArrowTower, 2 + age), (BuildingKind.BallistaTower, 1 + age), (BuildingKind.FireTower, age), (BuildingKind.CatapultTower, age) })
            {
                if (Count(kind) >= count || game.WhyNot(Me, kind) != null || !Affords(InfoOf(kind).Cost, 1.2f)) continue; if (from.Count == 0) { if (level == Difficulty.Easy || planned) return Place(kind, 34, 70, true); return false; }
                float Room(Vector3 p) => Me.Buildings.Where(b => b.Info.Part == WallPart.Tower).Select(b => Game.Flat(b.transform.position, p)).DefaultIfEmpty(99).Min(); foreach (var p in from.Concat(to).OrderByDescending(p => Mathf.Min(Room(p), 60) + Range(0, 20)).Take(6)) { if (Room(p) < 12 || IsHole(p, 8) || !Way(Me.Home.Doorstep, p + Flat(middle - p).normalized * 6)) continue; var tower = game.PlaceGate(Me, kind, p, Outward(p)); if (tower) { Send(tower, 2); return true; } }
            }
            return false;
        }

        // ---------- people on the walls ----------
        readonly Dictionary<int, float> grounded = new();
        /// <summary>Some archers always keep watch over the gates. In danger more of them go up where the enemy is. Whoever finds no way up is not asked again for a while.</summary>
        void Garrison()
        {
            if (Me.Age < Age.Stronghold) return; int want = (level == Difficulty.Easy ? 2 : (int)Me.Age * 2) * (alarmed ? 2 : 1); if (Me.Soldiers.Count(s => s.Bound) >= want) return; var archer = Me.Soldiers.FirstOrDefault(s => s.CanMan && s.Present && !s.Bound && (s.IsIdle || alarmed && !s.IsAttacking) && !force.Contains(s) && grounded.GetValueOrDefault(s.Id) <= game.Clock && AtHome(s.transform.position)); if (!archer) return;
            Building best = null; float bd = float.MaxValue; foreach (var b in Me.Buildings) { if (!b.Complete || b.Info.Walk <= 0 || b.Guards.Count >= b.Posts) continue; float d = b.Guards.Count * 9 + (alarmed ? Game.Flat(b.transform.position, alarmAt) : (b.Kind == BuildingKind.Gate ? 0 : 30) + Game.Flat(b.transform.position, archer.transform.position) * .2f); if (d < bd) { bd = d; best = b; } } if (best && (!alarmed || bd < 90) && !(Way(archer.transform.position, Me.Home.Doorstep) && archer.Man(best))) grounded[archer.Id] = game.Clock + 30;
        }

        // ---------- siege weapons ----------
        /// <summary>How strong the walls of the enemy are, in stretches of 6 m.</summary>
        int FoeWalls => (Foe.Buildings.Sum(b => b.Info.Stone && b.Info.Part == WallPart.Piece ? 1 : b.Info.Stone && b.IsWall || b.Kind == BuildingKind.Castle ? 2 : 0) + 1) / 2;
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
            Building best = null; float least = float.MaxValue; foreach (var b in Foe.Buildings.Where(b => b.Info.Closes && game.SameLand(Side(b, 7), here)).OrderBy(Hard).Take(20))
            {
                if (!Way(here, Side(b, 7))) continue; float risk = Hard(b); Along(here, 8, x => { risk += guns.Count(g => Game.Flat(g.Foot.Center, x) < Shoots(g)) * .13f; return true; }); // marching along the towers is dangerous
                if (risk < least && Free(Side(b, -6)) && Open(Side(b, -6), next)) { least = risk; best = b; }
            }
            return best ? best : game.WallOf(game.Map.Nav.FindBreach(here, next.transform.position, next.Foot, Me.Index));
        }
        bool Way(Vector3 a, Vector3 b) => game.Map.Nav.FindPath(a, b, false, route, null, .8f, Me.Index) && game.Map.Nav.Arrives;
        /// <summary>Goes along the route that was found last, step by step, until told to stop.</summary>
        void Along(Vector3 from, float step, System.Func<Vector3, bool> see) { var p = from; foreach (var q in route) { float d = Game.Flat(p, q); for (float t = 0; t < d; t += step) if (!see(Vector3.Lerp(p, q, t / d))) return; p = q; } }
        /// <summary>The side of a wall that looks away from the goal. Houses that stand side by side close a town as well: of those it is the side the army can get to.</summary>
        Vector3 Front(Building b, Vector3 here, Vector3 away, out float deep)
        {
            var f = b.Foot; if (!b.Info.Closes) foreach (var (way, d) in new[] { (f.Forward, f.Z), (-f.Forward, f.Z), (f.Right, f.X), (-f.Right, f.X) }.OrderBy(s => Game.Flat(f.Center + s.Item1 * (s.Item2 + 3), here))) if (Way(here, f.Center + way * (d + 3))) { deep = d; return way; }
            deep = f.Z; return f.Forward * (Vector3.Dot(f.Forward, away) < 0 ? -1 : 1);
        }
        /// <summary>Where the army gathers: the last place on the way to the breach that no tower can reach.</summary>
        Vector3 Camp(Vector3 here, Vector3 front, float deep)
        {
            var guns = Foe.Buildings.Where(b => Shoots(b) > 0).ToList(); bool Safe(Vector3 p) => !guns.Exists(g => Game.Flat(g.Foot.Center, p) < Shoots(g) + 7); var end = gap.Foot.Center + front * (deep + 5.5f);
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
            if (!gap.Here()) { gap = Weakest(here, next); if (!gap) return false; var front = Front(gap, here, Flat(gap.Foot.Center - next.Foot.Center), out float deep); camp = Camp(here, front, deep); foot = game.Map.OnGround(gap.Foot.Center + front * (deep + 7.5f)); stormed = Mathf.Min(stormed, 60); }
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
                    case UnitKind.SiegeTower: var walls = Foe.Buildings.Where(b => b.Complete && b != gap && b.Info.Walk > 0 && b.Info.Part == WallPart.Piece && b.Even && Game.Flat(b.Foot.Center, gap.Foot.Center) is > 10 and < 50).OrderBy(b => Game.Flat(b.Foot.Center, gap.Foot.Center)).ToList(); for (int i = 0; i < walls.Count && i < 25 && !s.Dock(walls[i]); i += 8) { } break;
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
