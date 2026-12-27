using System;
using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Walls, gates and towers: how long they are, the doors, the people on top and the weapon on the platform.</summary>
    public sealed partial class Building
    {
        public bool IsWall => Info.Part != WallPart.None;
        /// <summary>How much longer a gate is than usual: at 45 degrees it reaches from corner to corner.</summary>
        float Stretch => Info.Part == WallPart.Gate ? Foot.X / Info.Foot.x : 1;
        /// <summary>Can a wall go on from this square of a gate? Only from the towers at its ends.</summary>
        internal bool EndsOn(Vector2Int s) => Mathf.Abs(Foot.Inside(Raster.Middle(s)).x) > Foot.X - 2.5f;
        /// <summary>The neighbours a piece of wall goes on to, one bit for each of the eight directions. -1 while it does not know them yet.</summary>
        [field: Unsaved] public int Links { get; private set; } = -1;
        /// <summary>A piece without a bend, so that a siege tower can stand beside it.</summary>
        public bool Even => Raster.IsStraight(Links) || Raster.IsSlanted(Links);
        const int Everywhere = Raster.NorthSouth | Raster.EastWest;
        /// <summary>One of eight directions in which the model of a piece looks.</summary>
        [Unsaved] int facing;
        /// <summary>A piece of wall fits itself to its neighbours: straight, at 45 degrees, or as a corner with an arm to each of them. The front looks away from home.</summary>
        internal void Bend(int links)
        {
            if (links == Links) return; bool fenced = blocked && Links >= 0; if (fenced) Fence(false); Links = links; var p = transform.position; bool slanted = Raster.IsSlanted(links), straight = Raster.IsStraight(links); Stand(links, p, Owner.Home, out int look, out facing);
            Foot.Lie(p, Raster.Turn(look), slanted ? Raster.Slant / 2 : Raster.Side / 2, straight || slanted ? Info.Foot.y : Mathf.Max(Info.Foot.y, 1.2f));
            Divide(); if (blocked) { Fence(true); Game.MakeRoom(this); } ShowAge(); if (scaffold) ShowScaffold();
        }
        /// <summary>Which way a piece stands, both in eighths of a turn. Look: its front, which looks away from home. Facing: its model.</summary>
        internal static void Stand(int links, Vector3 p, Building home, out int look, out int facing)
        {
            bool slanted = Raster.IsSlanted(links), straight = Raster.IsStraight(links); var away = home ? p - home.transform.position : Vector3.forward; away.y = 0; if (away.sqrMagnitude < .01f) away = Vector3.forward; look = straight ? links == Raster.EastWest ? 0 : 2 : slanted ? links == Raster.Rising ? 7 : 1 : Raster.Quarter(Quaternion.LookRotation(away)) * 2;
            if (straight || slanted) { if (Vector3.Dot(Raster.Turn(look) * Vector3.forward, away) < 0) look = look + 4 & 7; facing = look; return; } if ((links >> look & 1) != 0 && (links >> (look + 4 & 7) & 1) != 0) look = look + 2 & 7; Raster.Shape(links, out int quarter); facing = quarter * 2; // at a corner there has to be room for a ladder somewhere
        }
        /// <summary>Walls do not all look the same. Every fourth square has a buttress, and corners have a model for each shape.</summary>
        string Variant => Info.Part == WallPart.Piece ? Look(Kind, Links, Raster.At(transform.position)) : "";
        internal static string Look(BuildingKind kind, int links, Vector2Int s) { bool slanted = Raster.IsSlanted(links); if (!slanted && !Raster.IsStraight(links)) return "J" + Raster.Shape(Mathf.Max(0, links), out _); int i = links == Raster.NorthSouth ? s.y : s.x; return (slanted ? "D" : "") + ((i & 3) == 0 ? "B" : kind == BuildingKind.Wall && (i & 3) == 2 && Noise.Hash(s.x, s.y, 17) < .5f ? "C" : ""); }

        // ---------- what stands in the way ----------
        [Unsaved] Footprint[] blocks;
        void Divide()
        {
            if (Info.Part == WallPart.Piece && Links > 0 && !Raster.IsStraight(Links) && !Raster.IsSlanted(Links)) { var all = new List<Footprint> { Foot }; int own = Raster.Eighth(Quaternion.LookRotation(Foot.Forward)); for (int k = 0; k < 8; k++) if ((Links >> k & 1) != 0) { float half = (k & 1) == 0 ? Raster.Side / 4 : Raster.Slant / 4; all.Add(new Footprint(Foot, half, half, Info.Foot.y, Foot.Side, (k - 2 - own) * 45)); } blocks = all.ToArray(); return; }
            if (Info.Yard > 0) { Footprint Side(float x) => new(Foot, x, Thin, Info.Yard / 2, Foot.Side, z: Foot.Z - Info.Yard / 2); blocks = new[] { new Footprint(Foot, 0, Foot.X, Foot.Z - Info.Yard / 2, Foot.Side, z: -Info.Yard / 2), Side(Thin - Foot.X), Side(Foot.X - Thin) }; return; } // one gets into a yard from the front only, never through it from one side to the other
            if (Kind == BuildingKind.Well && Hemmed != 0) { blocks = new List<Footprint>(Arms()).ToArray(); return; }
            if (Info.Part != WallPart.Gate) { blocks = new[] { Foot }; return; } float door = Doorway * Stretch, tower = (Foot.X - door) / 2;
            blocks = new[] { new Footprint(Foot, -door - tower, tower, Foot.Z, Foot.Side), new Footprint(Foot, 0, door, Foot.Z, Foot.Side) { Shuts = NavGrid.All & ~Game.Map.Nav.FriendsOf(Owner.Index) }, new Footprint(Foot, door + tower, tower, Foot.Z, Foot.Side) };
        }
        const float Thin = .15f;
        /// <summary>Which of the squares around a well are taken, one bit each (Game.Rim). People stand all around a well, so it is smaller than its squares, and one could slip through between it and its neighbour.</summary>
        [field: Unsaved] public int Hemmed { get; private set; }
        /// <summary>The well closes the gaps to its new neighbours, and its people stand where it is still open.</summary>
        internal void Hem(int taken)
        {
            if (taken == Hemmed) return; bool fenced = blocked; if (fenced) Fence(false); Hemmed = taken; Divide(); if (fenced) Fence(true); FindPlaces();
        }
        void FindPlaces()
        {
            if (!Source || Kind != BuildingKind.Well) return; int taken = Hemmed; var round = new List<Vector3>();
            foreach (var (x, z) in new[] { (1.75f, 1.75f), (.75f, 2.1f), (2.1f, .75f), (2.5f, 2.5f) }) for (int i = 0; i < 4 && round.Count < Source.Slots; i++) { bool east = i < 2, north = i is 0 or 3; int near = i * 2 + 1; var p = transform.position + new Vector3(east ? x : -x, 0, north ? z : -z); if ((taken >> near & 1) != 0 && (taken >> (near + 1 & 7) & 1) != 0 || Game.Map.Nav.InWall(p, .4f)) continue; round.Add(p); }
            if (round.Count == Source.Slots) Source.Move(round.ToArray());
        }
        /// <summary>From the well to each side where somebody stands, and along that side. Where a building only touches its corner, from corner to corner.</summary>
        IEnumerable<Footprint> Arms()
        {
            yield return Foot; int own = Raster.Eighth(Quaternion.LookRotation(Foot.Forward)); const float r = Raster.Side; float far = r - Foot.X; bool Taken(int i) => (Hemmed >> i & 1) != 0; for (int s = 0; s < 4; s++)
            {
                float turn = (s * 2 - 2 - own) * 45; bool first = Taken(s * 2), second = Taken(s * 2 + 1); if (first || second) yield return new Footprint(Foot, r - far / 2, far / 2, Thin, Foot.Side, turn); if (first) yield return new Footprint(Foot, r - Thin, Thin, r / 2, Foot.Side, turn, r / 2); if (second) yield return new Footprint(Foot, r - Thin, Thin, r / 2, Foot.Side, turn, -r / 2);
                if (Taken(8 + s) && !second && !Taken(s * 2 + 2 & 7)) yield return new Footprint(Foot, (r - far / 2) * 1.4142f, far / 2 * 1.4142f, Thin, Foot.Side, turn + 45);
            }
        }
        /// <summary>What nobody can walk through, without a yard. Of a wall or gate it is only the first part.</summary>
        internal Footprint House => Info.Yard > 0 ? blocks[0] : Foot;
        const float Doorway = 2.85f; [Unsaved] bool blocked;
        /// <summary>It takes its squares, and everyone has to walk around it from now on, or no longer. Pieces of a wall wait until they know their neighbours.</summary>
        public void Block(bool on) { if (on == blocked) return; blocked = on; if (Info.Part != WallPart.Piece || Links >= 0) Fence(on); Game.Settle(this, on); }
        internal void Fence(bool on) { foreach (var f in blocks) if (on) Game.Map.Nav.Block(f); else Game.Map.Nav.Unblock(f); }
        public bool Is(Footprint f) => f == Foot || Array.IndexOf(blocks, f) >= 0;

        // ---------- the doors ----------
        [Unsaved] Transform left, right; [Unsaved] float open, wanted, opened = -1, watchAt; bool Portcullis => Kind == BuildingKind.Gate && Owner.Civ.Kind == CivKind.Germans;
        void ShowDoors()
        {
            if (Info.Part != WallPart.Gate || left) return; string p = Owner.Civ.Prefix, wing = Kind == BuildingKind.PalisadeGate ? p + "Leaf" : p + "Door"; left = Game.Assets.Spawn(Portcullis ? "GermanPortcullis" : wing, Visual, Owner).transform; if (!Portcullis) right = Game.Assets.Spawn(wing, Visual, Owner).transform; opened = -1; Swing();
        }
        void Swing()
        {
            if (!left || Mathf.Abs(open - opened) < .001f) return; opened = open; float s = Stretch, k = Mathf.SmoothStep(0, 1, open); if (Portcullis) { left.localPosition = new Vector3(0, 4.72f + 4 * k, 0); left.localScale = new Vector3(s, 1, 1); return; }
            float hinge = (Kind == BuildingKind.Gate || Owner.Civ.Kind == CivKind.Greeks ? 2.8f : 2.85f) * s, z = Kind == BuildingKind.Gate ? -.6f : 0; left.localPosition = new Vector3(-hinge, 0, z); right.localPosition = new Vector3(hinge, 0, z); left.localRotation = Quaternion.Euler(0, 100 * k, 0); right.localRotation = Quaternion.Euler(0, 180 - 100 * k, 0); left.localScale = right.localScale = new Vector3(s, 1, 1);
        }
        /// <summary>The gate opens as soon as someone of its own people or of their allies comes close. Both sides of a shared match see that by themselves.</summary>
        void Move(float dt)
        {
            if (left)
            {
                if ((watchAt -= dt) < 0) { watchAt = .2f; float before = wanted; wanted = 0; if (Complete) foreach (var p in Game.Players) if (p.Allied(Owner)) foreach (var e in p.Entities) if (e is Unit { Present: true, OnTop: false } u && u is not Ship && Foot.Distance(u.transform.position) < 5.5f) { wanted = 1; break; } if (wanted != before) Sounds.At(wanted > 0 ? "gateopen" : "gateclose", transform.position, Kind == BuildingKind.Gate ? 1 : .7f); }
                open = Mathf.MoveTowards(open, wanted, dt * (wanted > open ? 1.7f : .9f)); Swing();
            }
            if (arm) Follow(dt);
        }

        // ---------- the people on top ----------
        readonly List<Unit> guards = new();
        /// <summary>Everyone who stands up here or is on the way.</summary>
        public IReadOnlyList<Unit> Guards => guards;
        public int Posts => Info.Walk <= 0 ? 0 : Info.Part == WallPart.Gate ? 4 : (Links & Everywhere) == Everywhere ? 0 : 2;
        /// <summary>How high people walk up here. Towers have none of their own: the way of the wall leads through them.</summary>
        public float Top => transform.position.y + (Info.Part == WallPart.Tower ? Balance.Buildings[BuildingKind.Wall].Walk : Info.Walk);
        public Vector3 Post(int i) { float wide = Info.Part == WallPart.Gate ? Doorway * Stretch : Foot.X, n = Posts; var p = Foot.World(((i + .5f) / n * 2 - 1) * wide * .9f, Info.Part == WallPart.Gate ? GateWalk(Kind) + (Kind == BuildingKind.Gate ? 2.1f : .5f) : .35f); p.y = Top; return p; }
        /// <summary>The middle of the way over the door of a gate, from the middle of the gate towards its front.</summary>
        static float GateWalk(BuildingKind kind) => kind == BuildingKind.Gate ? -1.5f : 0;
        /// <summary>The free place on top that is closest to someone, or -1.</summary>
        public int FreePost(Unit u, Vector3 near)
        {
            guards.RemoveAll(g => !g.Here() || g.Bound != this); int best = -1; float bd = float.MaxValue; if (!Complete) return -1; for (int i = 0; i < Posts; i++) { bool taken = false; foreach (var g in guards) taken |= g != u && g.PostAt == i; float d = Game.Flat(Post(i), near); if (!taken && d < bd) { bd = d; best = i; } } return best;
        }
        internal void Expect(Unit u) { if (!guards.Contains(u)) guards.Add(u); }
        internal void Release(Unit u) => guards.Remove(u);
        /// <summary>The wall breaks, and everyone on top comes down with it.</summary>
        void ThrowDown() { if (!IsWall) return; foreach (var e in Owner.Entities.ToArray()) if (e is Unit u && (u.Wall == this || u.Bound == this)) u.LoseWall(this); guards.Clear(); if (Game.IsReplica) return; foreach (var p in Game.Players) foreach (var e in p.Entities) if (e is Unit u && u.Crosses(this)) u.LoseWall(this); }

        // ---------- the weapon of a tower ----------
        [Unsaved] Engine arm; Entity target; [Unsaved] Vector3 aimAt; [Unsaved] float yaw, firedAt = -99; float loaded;
        public Entity Target => target;
        float Platform => Owner.Civ.Kind == CivKind.Germans ? Info.Arm.German : Info.Arm.Greek;
        void ShowArm() { if (Info.Arm == null || arm) return; arm = (Engine)Limbs.For(Game.Assets, Owner.Civ.Prefix + Info.Arm.Model, new GameObject("Weapon").transform, Owner, Id, 1); var seat = arm.transform.parent; seat.SetParent(Visual, false); seat.localPosition = Vector3.up * Platform; aimAt = transform.position + transform.forward * 30; }
        public float WeaponSeconds => Info.Arm.Seconds / Owner.Of(Stat.TowerSpeed);
        /// <summary>Seconds between the order to shoot and the shot: time to turn there.</summary>
        const float Turning = .7f;
        void Aim(float dt)
        {
            loaded -= dt; var a = Info.Arm; if (loaded > 0) return; loaded = .35f; target = Game.TowerTarget(this, a); if (!target) return; loaded = WeaponSeconds; float power = a.Attack * (1 + .1f * Mathf.Max(0, (int)Owner.Age - (int)Info.Age)), much = power * (target.Class == a.BonusAgainst ? a.Bonus : 1);
            Game.Shoot(this, transform.position + Vector3.up * (Platform + 1.8f), target, much, a.Missile, Turning, a.Splash, power);
        }
        /// <summary>The weapon turns to its target and lets go a moment later.</summary>
        internal void Fired(Vector3 at) { aimAt = at; firedAt = Game.Clock + Turning; }
        void Follow(float dt)
        {
            var way = transform.InverseTransformPoint(aimAt); yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 260 * dt); float blow = Game.Clock - firedAt; arm.Bearing = yaw; arm.Step(new Mood { Dt = dt, Rate = 1, Shown = true, Act = blow < WeaponSeconds ? Act.Shoot : Act.None, Blow = blow, Interval = WeaponSeconds, Focus = aimAt });
        }
    }
}
