using System;
using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Walls, gates and towers: how long they are, the doors, the people on top and the weapon on the platform.</summary>
    public sealed partial class Building
    {
        /// <summary>From joint to joint. 0 for everything that does not stand in a line.</summary>
        [field: Unsaved] public float Length { get; private set; }
        public bool IsWall => Info.Part != WallPart.None;
        /// <summary>Where the next piece can go on: the ends of walls and gates.</summary>
        public Vector3 Joint(int i) => Foot.World(i == 0 ? -Foot.X : Foot.X, 0);
        /// <summary>Walls do not all look the same.</summary>
        string Variant { get { float h = Noise.Hash(Mathf.RoundToInt(transform.position.x * 3), Mathf.RoundToInt(transform.position.z * 3), 17); return Kind switch { BuildingKind.Wall => h < .5f ? "" : h < .76f ? "B" : "C", BuildingKind.Palisade => h < .68f ? "" : "B", _ => "" }; } }

        // ---------- what stands in the way ----------
        [Unsaved] Footprint[] blocks;
        void Divide()
        {
            if (Info.Part != WallPart.Gate) { blocks = new[] { Foot }; return; } float s = Length / (Info.Foot.x * 2), door = Doorway * s, tower = (Foot.X - door) / 2;
            blocks = new[] { new Footprint(Foot, -door - tower, tower, Foot.Z, Foot.Side), new Footprint(Foot, 0, door, Foot.Z, Foot.Side) { Shuts = NavGrid.All & ~Game.Map.Nav.FriendsOf(Owner.Index) }, new Footprint(Foot, door + tower, tower, Foot.Z, Foot.Side) };
        }
        const float Doorway = 2.8f;
        /// <summary>Everyone has to walk around it from now on, or no longer.</summary>
        public void Block(bool on) { foreach (var f in blocks) if (on) Game.Map.Nav.Block(f); else Game.Map.Nav.Unblock(f); }
        public bool Is(Footprint f) => f == Foot || Array.IndexOf(blocks, f) >= 0;

        // ---------- the doors ----------
        [Unsaved] Transform left, right; [Unsaved] float open, wanted, opened = -1, watchAt; bool Portcullis => Kind == BuildingKind.Gate && Owner.Civ.Kind == CivKind.Germans;
        void ShowDoors()
        {
            if (Info.Part != WallPart.Gate || left) return; string p = Owner.Civ.Prefix, wing = Kind == BuildingKind.PalisadeGate ? p + "Leaf" : p + "Door"; left = Game.Assets.Spawn(Portcullis ? "GermanPortcullis" : wing, Visual, Owner).transform; if (!Portcullis) right = Game.Assets.Spawn(wing, Visual, Owner).transform; opened = -1; Swing();
        }
        void Swing()
        {
            if (!left || Mathf.Abs(open - opened) < .001f) return; opened = open; float s = Length / (Info.Foot.x * 2), k = Mathf.SmoothStep(0, 1, open); if (Portcullis) { left.localPosition = new Vector3(0, 4.72f + 4 * k, 0); left.localScale = new Vector3(s, 1, 1); return; }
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
        public int Posts => Info.Walk <= 0 ? 0 : Info.Part == WallPart.Gate ? 4 : Mathf.Max(2, Mathf.RoundToInt(Foot.X));
        public float Top => transform.position.y + Info.Walk;
        /// <summary>1 when the front looks away from home, otherwise -1.</summary>
        int Outward { get { var home = Owner.Home; return !home || Vector3.Dot(Foot.Forward, Foot.Center - home.transform.position) >= 0 ? 1 : -1; } }
        public Vector3 Post(int i) { float wide = Info.Part == WallPart.Gate ? Doorway * Length / (Info.Foot.x * 2) : Foot.X, n = Posts; var p = Foot.World(((i + .5f) / n * 2 - 1) * wide * .9f, Outward * (Info.Part == WallPart.Gate ? 1.5f : .55f)); p.y = Top; return p; }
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
