using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Everything that moves: people, animals and ships. Walking, fighting and boarding ships are shared.</summary>
    public abstract partial class Unit : Entity
    {
        [field: Unsaved] public UnitKind Kind { get; private set; }
        [field: Unsaved] public UnitInfo Info { get; private set; }
        public override string Title => Info.Name;
        public override float Sight => Info.Sight;
        public override float Size => Info.Size;
        public override UnitClass Class => Info.Class;
        public override float Distance(Vector3 p) => Mathf.Max(0, Game.Flat(transform.position, p) - Size * .5f);
        public override bool Present => Alive && !Aboard;
        public override float MaxHealth => Info.Health * Class switch
        {
            UnitClass.Infantry => Owner.Of(Stat.InfantryHealth) * Owner.Of(Stat.SoldierHealth), UnitClass.Cavalry => Owner.Of(Stat.RiderHealth) * Owner.Of(Stat.SoldierHealth), UnitClass.Ranged or UnitClass.Myth => Owner.Of(Stat.SoldierHealth), UnitClass.Ship => Owner.Of(Stat.ShipHealth), _ => 1
        };
        public bool IsSoldier => Class is UnitClass.Infantry or UnitClass.Cavalry or UnitClass.Ranged or UnitClass.Myth;
        public override float Armor(bool arrow) => (arrow ? Info.ArrowArmor : Info.Armor) + (IsSoldier ? Owner.Of(Stat.Armor) + (Class == UnitClass.Infantry ? Owner.Of(Stat.InfantryArmor) : 0) : 0) + (arrow && OnTop ? Balance.WallCover : 0);
        protected override Bounds Body => Info.Legs == 4 ? new(new Vector3(0, 2, .1f), new Vector3(2.6f, 4.4f, 4.4f)) : new(new Vector3(0, 1.7f, 0), new Vector3(2.4f, 3.8f, 2.4f) * Mathf.Max(1, Info.Scale / 1.45f));

        public void Setup(UnitKind kind, UnitInfo info) { Kind = kind; Info = info; BuildBody(); Prepare(); }
        protected virtual void Prepare() { }

        /// <summary>Kneels before a temple. Prayer: the place for it.</summary>
        public virtual bool IsPraying => false; public virtual Vector3 Prayer => transform.position;

        // ---------- orders for later ----------
        /// <summary>What comes after the work at hand, in this order.</summary>
        public readonly List<Errand> Errands = new();
        /// <summary>Starts an order now, or puts it at the end of the queue.</summary>
        /// <summary>Goes away for good and does not listen any more.</summary>
        public virtual bool IsLeaving => false;
        public bool Give(Errand e, bool later) { if (IsLeaving) return false; e.Waited = later; if (later) { Errands.Add(e); return true; } Forget(); return e.Start(this, Game); }
        public void Forget() => Errands.Clear();
        /// <summary>Where this unit will stand after its last order.</summary>
        public Vector3 PlanEnd => Errands.Count > 0 ? Errands[^1].At : IsMoving ? Destination : transform.position;
        protected bool NextErrand() { while (Errands.Count > 0) { var e = Errands[0]; Errands.RemoveAt(0); if (e.Start(this, Game)) return true; } return false; }

        // ---------- walking ----------
        protected readonly List<Vector3> path = new(); protected int next; float stuck, stride0, ghost, recheck; int detours, seen; bool planned; Vector3 heading; Footprint towards;
        protected virtual bool Sails => false; /// <summary>Cannot move from the spot, so only what comes into reach is a target.</summary>
        protected virtual bool Rooted => false;
        protected virtual float Speed => Info.Speed * (Pace is { } p ? Mathf.Min(1, p / Info.Speed) : 1) * (Class == UnitClass.Cavalry ? Owner.Of(Stat.RiderSpeed) : 1) * (Dousing ? Owner.Of(Stat.FireRuns) : 1) * (Game.Map.Nav.IsIce(transform.position) ? Balance.IceSpeed : 1);
        protected virtual float TurnRate => Info.Legs == 4 ? 330 : 620;
        /// <summary>A group walks together at the speed of its slowest member.</summary>
        public float? Pace;
        public bool IsMoving => next < path.Count || bridge is not null || rung is Rung.Up or Rung.Down or Rung.Over || stroll.Count > 0;
        public Vector3 Destination => path.Count > 0 ? path[^1] : transform.position;
        protected float Run { get; set; } // metres since the last blow, for charges

        /// <summary>The last search ended in front of walls that belong to someone else.</summary>
        protected bool Shut { get; private set; }
        protected virtual bool Route(Vector3 goal, Footprint to = null) { stuck = 0; detours = 0; settle = 0; nearest = float.MaxValue; heading = goal; towards = to; if (rung != Rung.Ground) { if (rung == Rung.Over) return true; Descend(); if (rung == Rung.Up) rung = Rung.Down; return true; } return FindWay(); }
        protected bool RouteTo(Entity e) => e is Building b ? Route(b.transform.position, b.Foot) : Route(e.transform.position);
        protected bool FindWay()
        {
            var nav = Game.Map.Nav; next = 0; ghost = 0; planned = true; Vector3 from = transform.position; bool pier = !Sails && Game.OnDeck(from, out from); seen = nav.Version(Sails); bridge = null; Shut = false; if (!nav.FindPath(from, heading, Sails, path, towards, .8f, Owner.Index)) { path.Clear(); return false; }
            if (!nav.Arrives && !Sails && !Owner.IsWild) { bridge = Class is UnitClass.Infantry or UnitClass.Ranged ? Game.BridgeFor(this, from, heading, towards) : null; if (bridge) nav.FindPath(from, BeforeBridge(bridge), false, path, null, .8f, Owner.Index); else Shut = true; }
            if (nav.Squeezes && path.Count > 0) ghost = .4f + Game.Flat(from, path[0]) / Mathf.Max(1, Info.Speed); if (pier) path.Insert(0, from); return true;
        }
        /// <summary>Plans the same walk again, because something is in the way.</summary>
        protected virtual void Again() => FindWay();
        /// <summary>The ice has come or gone: whoever is on the way looks for it again.</summary>
        internal virtual void GroundChanged() { if (planned && next < path.Count && rung == Rung.Ground) Again(); }
        /// <summary>A meal without firewood in the great winter. Nobody dies of it, but everyone gets weaker.</summary>
        internal void Shiver() { if (Class is not (UnitClass.Ship or UnitClass.Siege or UnitClass.Myth) && Life > Balance.ChillLeaves) Life = Mathf.Max(Balance.ChillLeaves, Life - Balance.Chill); }
        protected void Follow(params Vector3[] points) { path.Clear(); path.AddRange(points); next = 0; stuck = 0; planned = false; }
        protected void Then(Vector3 p) => path.Add(p);
        protected void Halt() { path.Clear(); next = 0; bridge = rung == Rung.Over ? bridge : null; }
        /// <summary>Climbs out of a hollow that has no way out, up or down the steep side of it.</summary>
        internal void Scramble(Vector3 to) { Halt(); transform.position = Game.OnFloor(to); }

        /// <summary>Moves along the route and returns true once there is nothing left to walk.</summary>
        protected virtual bool Advance(float dt)
        {
            if (bridge is not null && next < path.Count && bridge.Here() && Game.Flat(transform.position, BeforeBridge(bridge)) < 2.3f) next = path.Count; if (next >= path.Count) { stride0 = 0; return !Enters(); } var nav = Game.Map.Nav;
            if (planned && seen != nav.Version(false) && (recheck -= dt) <= 0) { recheck = Id % 8 * .04f; seen = nav.Version(false); if (Shut || !nav.IsFree(transform.position, path, next, towards, Owner.Index)) { int n = detours; Again(); detours = n; if (next >= path.Count) return true; } } // someone built across the way
            float speed = Speed; stride0 = Mathf.MoveTowards(stride0, speed, speed * (Info.Legs == 4 ? 2.2f : 5) * dt); var start = transform.position; Vector3 way = default; float budget = stride0 * dt;
            { var first = path[next] - start; first.y = 0; if (first.sqrMagnitude > .3f) { float bend = Quaternion.Angle(transform.rotation, Quaternion.LookRotation(first)); if (bend > 60) budget *= Mathf.Lerp(1, .3f, Mathf.InverseLerp(60, 160, bend)); } }
            for (int guard = 0; next < path.Count && budget > 0 && guard < 32; guard++)
            {
                var p = transform.position; var to = path[next] - p; to.y = 0; float d = to.magnitude; if (d < .05f) { next++; continue; }
                var dir = to / d; float step = Mathf.Min(d, budget); budget -= step; var want = p + dir * step; way = dir; var free = ghost > 0 ? want : nav.PushOut(want, .45f, dir, Owner.Index); transform.position = Place(free); bool pushed = (free - want).sqrMagnitude > 1e-5f; if (step >= d - .001f || pushed && d < 1.1f) next++; if (pushed) break;
            }
            ghost -= dt; if (way != default) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), TurnRate * dt);
            float moved = Game.Flat(start, transform.position); Run += moved;
            if (next < path.Count) // held up by a wall or a crowd: look for another way, then squeeze through, and give up only at the very end
            {
                stuck = moved < speed * dt * .22f ? stuck + dt : Mathf.Max(0, stuck - dt * 2); if (stuck > .7f) { stuck = 0; int n = ++detours; if (n > 6) Halt(); else { if (planned) Again(); detours = n; if (n > 1) ghost = .7f * n; } }
            }
            return next >= path.Count && bridge is null;
        }
        protected virtual Vector3 Place(Vector3 p) { p.y = rung switch { Rung.Top when Wall => Mathf.MoveTowards(transform.position.y, Wall.Top, .3f), Rung.Up or Rung.Down when Wall => LadderHeight(p), Rung.Over when bridge => OverHeight(p), _ => Game.FloorAt(p) }; return p; }
        protected void Face(Vector3 p) { p -= transform.position; p.y = 0; if (p.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(p); }

        float settle, nearest;
        /// <summary>Others already stand at the goal, and nobody makes room: close by is good enough.</summary>
        protected bool Crowded(float dt)
        {
            float left = 0; var p = transform.position; for (int i = next; i < path.Count && left <= 16; i++) { left += Game.Flat(p, path[i]); p = path[i]; }
            if (bridge is not null || left > 16 || left < nearest - 1) { settle = 0; nearest = left; return false; } return (settle += dt) > 2;
        }

        // ---------- keeping apart ----------
        /// <summary>Standing in a crowd pushes people apart. Workers at their place are left alone.</summary>
        public virtual bool Crowds => rung == Rung.Ground && !Dousing;
        public void Shove(Vector3 by)
        {
            var p = transform.position + by; if (rung != Rung.Ground) return; int side = Owner.Index; if (Sails ? !Game.Map.Nav.IsSailable(p) : !Game.Map.Nav.IsWalkable(p, side) && Game.Map.Nav.IsWalkable(transform.position, side)) return; if (!Sails) p = Game.Map.Nav.PushOut(p, .45f, default, side); transform.position = Place(p);
        }

        // ---------- fighting ----------
        /// <summary>From the top of a wall one can shoot further.</summary>
        protected float HighGround => OnTop ? Balance.WallReach + Owner.Of(Stat.WallRange) : 0;
        public virtual float Reach => Info.Range + (Class == UnitClass.Ranged ? Owner.Of(Stat.ArcherRange) : 0) + HighGround;
        public virtual float Attack => (Info.Attack + (Class == UnitClass.Ranged ? Owner.Of(Stat.ArcherAttack) : 0)) * (IsSoldier || Class == UnitClass.Ship ? Owner.Of(Stat.Attack) : Class == UnitClass.Siege ? Owner.Of(Stat.SiegePower) : 1);
        public virtual float Power(Entity t) => Attack * (t.Class == Info.BonusAgainst ? Info.Bonus : 1) * (Class == UnitClass.Ranged && t.Class == UnitClass.Ship ? Owner.Of(Stat.ArcherSiege) : 1);
        /// <summary>From the Stronghold Age on, archers shoot burning arrows at buildings.</summary>
        public bool LightsFires => Kind == UnitKind.Archer && Owner.Age >= Age.Stronghold;
        string MissileFor(Entity t) => t is Building && LightsFires ? "FireArrow" : Info.Missile;
        protected float cooldown, windup = -1; Entity struck; float chase; int misses; protected float struckAt = -9;
        public bool IsStriking => Game.Clock - struckAt < Info.Interval + .3f;

        protected void Cool(float dt) { cooldown -= dt; if (windup >= 0 && (windup -= dt) < 0) Strike(struck); }
        void Strike(Entity t)
        {
            if (!t.Here()) return; float power = Power(t); bool charge = Info.Charge > 1 && Run > 9; if (charge) power *= Info.Charge;
            Run = 0; if (Reach > 6) Game.Shoot(this, Muzzle, t, power, MissileFor(t), 0, Info.Splash, Attack); else Game.Blow(this, t, power, Info.Splash, charge);
        }

        /// <summary>Walks into range and fights. False when the target is gone or cannot be reached.</summary>
        protected bool Engage(Entity t, float dt, bool chaseIt = true)
        {
            if (!t.Here() || Reach <= 6 && t is Unit { OutOfHand: true }) return false; float d = t.Distance(transform.position); if (d < Info.Near && windup < 0) return false;
            if (d <= Reach + (windup >= 0 ? 2 : 0))
            {
                misses = 0; if (!Sails || Speed < 1) Halt(); else if (d < Reach * .85f) Halt(); else Advance(dt); if (!Sails) Face(t is Building b ? b.Foot.Edge(transform.position, 0) : t.transform.position);
                if (cooldown <= 0) { cooldown = Info.Interval; windup = Info.Windup > 0 ? Info.Windup : Reach > 6 ? .3f : .25f; struck = t; struckAt = Game.Clock; blows++; } return true;
            }
            if (!chaseIt) return false;
            if ((chase -= dt) <= 0 || !IsMoving) { chase = Reach > 6 ? .9f : .6f; float left = d; if (!RouteTo(t)) return ++misses < 3; if (Shut && t.Distance(Destination) > Reach) { misses = 0; return false; } if (Game.Flat(Destination, transform.position) < 1 && left > Reach && ++misses > 4) { misses = 0; return false; } }
            Advance(dt); return true;
        }
        /// <summary>Where arrows, bolts and stones start.</summary>
        protected virtual Vector3 Muzzle => transform.position + Vector3.up * (Class == UnitClass.Siege ? 2.6f : Height * .55f);

        // ---------- on board ----------
        public Ship Aboard { get; private set; }
        Ship boarding; float boardTimer; bool atShore;
        public bool IsBoarding => boarding;
        protected virtual void DropOrders() { }
        public bool Board(Ship ship) { if (Sails || !ship.Here() || !ship.HasRoomFor(this)) return false; DropOrders(); if (rung != Rung.Ground) { boarding = ship; atShore = false; boardTimer = 0; return Route(ship.transform.position); } Halt(); boarding = ship; atShore = false; boardTimer = 0; return true; }
        protected void StopBoarding() => boarding = null;
        protected bool TickBoarding(float dt)
        {
            if (boarding is null) return false; if (!boarding.Here() || !boarding.HasRoomFor(this)) { boarding = null; Halt(); return false; } if (rung != Rung.Ground) { TickWall(dt); return true; }
            if (Game.Flat(transform.position, boarding.transform.position) < 9) { var s = boarding; boarding = null; Halt(); s.TakeAboard(this); return true; }
            bool there = Advance(dt); if ((boardTimer -= dt) > 0) return true; boardTimer = .5f;
            if (there && atShore && !boarding.IsMoving && Game.Flat(transform.position, boarding.transform.position) < Ship.WadeRange) Follow(boarding.transform.position); // the last metres through the shallows
            else if (there || !atShore) { atShore = Route(boarding.transform.position); }
            return true;
        }
        public void StepAboard(Ship ship, Transform deck, Vector3 place) { DropOrders(); Halt(); Aboard = ship; transform.SetParent(deck, false); transform.SetLocalPositionAndRotation(place, Quaternion.identity); transform.localScale = Vector3.one / deck.lossyScale.x; SetShown(true); }
        public override void Restored() { if (bound) bound.Expect(this); if (!Aboard) return; var at = transform.localPosition; transform.SetParent(Aboard.Deck, false); transform.SetLocalPositionAndRotation(at, Quaternion.identity); transform.localScale = Vector3.one / Aboard.Deck.lossyScale.x; }
        public void StepAshore(Vector3 from, Vector3 shore, Vector3 goal)
        {
            transform.SetParent(Game.transform, true); transform.localScale = Vector3.one; Aboard = null; from.y = 0; transform.position = Place(from); Face(shore); if (Game.Map.Nav.FindPath(shore, goal, false, path, null, .8f, Owner.Index)) path.Insert(0, shore); else { path.Clear(); path.Add(shore); } next = 0; stuck = 0; planned = false; Ashore(goal);
        }
        /// <summary>Walks on to the place the landing was ordered to.</summary>
        protected virtual void Ashore(Vector3 goal) { }

        // ---------- the body ----------
        protected Limbs body; protected int blows; [Unsaved] Vector3 last; [field: Unsaved] protected float Pacing { get; private set; }
        /// <summary>Which of the different people of this kind it is. Everybody keeps the same face and voice for life. Villagers: odd numbers are women.</summary>
        public int Look => Id % Info.Looks;
        string LookOf(int look) => look == 0 ? Info.Model : Info.Model + (look + 1);
        protected virtual void BuildBody() { Visual.localScale = Vector3.one * Info.Scale; body = Limbs.For(Game.Assets, LookOf(Look), Visual, Owner.IsWild ? null : Owner, Id, Info.Scale); body.Struck = Struck; last = transform.position; }
        /// <summary>A tool hits something, or water leaves a bucket.</summary>
        protected virtual void Struck() { if (Dousing) Splash(); }
        public override void ChangeOwner(Player owner) { base.ChangeOwner(owner); if (body) body.Side = owner; }
        /// <summary>Hands the body over, so that it can fall down after this unit is gone.</summary>
        public Limbs GiveBody() { var b = body; body = null; return b; }

        protected virtual void Update()
        {
            if (Info == null) return; float dt = Time.deltaTime; if (dt <= 0) return; var p = transform.position; float moved = Aboard ? 0 : Game.Flat(p, last); last = p; if (moved > 6) moved = 0; Pacing = Mathf.Lerp(Pacing, Mathf.Min(moved / dt, 30), 1 - Mathf.Exp(-14 * dt)); if (Shown) Animate(dt, moved); if (ladder || rung is Rung.Up or Rung.Down) ShowLadder();
        }
        protected virtual void Animate(float dt, float moved)
        {
            if (!body) return; float blow = Game.Clock - struckAt; var m = new Mood { Dt = dt, Moved = moved, Speed = Pacing, Rate = 1, Weapon = Info.Weapon, Blow = blow, Interval = Info.Interval, Blows = blows, Hurt = Game.Clock - HurtAt, Shown = true, Calm = true, Focus = transform.position + transform.forward }; if (Info.Attack > 0 && blow < Info.Interval + .4f) { m.Act = Reach > 6 ? Act.Shoot : Act.Fight; m.Calm = false; } Describe(ref m); if (Dousing) ShowBucket(ref m); body.Step(m);
        }
        /// <summary>What the body cannot know by itself: work, loads and tools.</summary>
        protected virtual void Describe(ref Mood m) { }
    }
}
