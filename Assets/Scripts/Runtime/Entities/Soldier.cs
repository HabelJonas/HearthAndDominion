using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Orders for everyone who fights: march, attack on the way, attack one target or hold the ground.</summary>
    public abstract partial class Fighter : Unit
    {
        protected enum Order { None, March, AttackMove, Attack, Douse }
        protected Order order; protected Vector3 post; Entity target, foe; Vector3 goal; float look, walled, search, closest; int tries; Building breach, perch; public bool Holds { get; private set; }
        public Entity Foe => foe;
        public bool IsIdle => order == Order.None && !foe && !IsBoarding && !(Bound && !OnTop) && Present && Errands.Count == 0;
        /// <summary>Nothing left to finish before the next order of the queue.</summary>
        protected virtual bool Done => order == Order.None && !foe;
        public bool IsAttacking => foe.Here();
        public Vector3 Goal => goal;
        bool Armed => Info.Attack > 0; static Footprint FootOf(Entity e) => e is Building b ? b.Foot : null;

        protected override void Prepare() { post = goal = transform.position; look = Noise.Hash(Id, 3, 5) * .5f; }
        protected override void DropOrders() { order = Order.None; target = foe = null; breach = null; walled = search = 0; Pace = null; Passes = false; perch = null; StopBoarding(); ForgetWall(); DropBucket(); }
        /// <summary>When walls close every way to the goal, the one that is easiest to get through has to fall first.</summary>
        bool BreakIn(Vector3 to, Footprint side, float dt)
        {
            if (!breach.Here()) { breach = null; if (!Shut && walled <= 0 || (search -= dt) > 0) return false; breach = Game.WallOf(Game.Map.Nav.FindBreach(transform.position, to, side, Owner.Index)); if (!breach) { search = 3; return false; } } if (Engage(breach, dt)) return true; breach = null; search = 3; return false;
        }
        public Building Breach => breach;
        /// <summary>Marches past buildings and only fights people on the way.</summary>
        public bool Passes;
        public virtual void MoveTo(Vector3 p) { DropOrders(); Holds = false; if (Route(p)) { order = Order.March; goal = p; } post = p; }
        public virtual void AttackMove(Vector3 p) { if (!Armed) { MoveTo(p); return; } DropOrders(); Holds = false; order = Order.AttackMove; goal = post = p; closest = float.MaxValue; tries = 0; Route(p); }
        public virtual void Assault(Entity e) { if (!Armed || !e.Here() || e.Owner.Allied(Owner)) return; DropOrders(); order = Order.Attack; target = foe = e; }
        public virtual void Stop() { DropOrders(); Halt(); post = transform.position; }
        public void Hold() { Stop(); Holds = true; }
        /// <summary>Helps to put out a fire and goes back to the old place afterwards, also to the top of a wall.</summary>
        public override bool Douse(Building b, bool ordered)
        {
            if (!CanDouse || !b.Here() || !b.Burning || b.Owner != Owner || Aboard) return false; if (order == Order.Douse) { if (TakeBucket(b, true)) return true; order = Order.None; return false; }
            var back = order == Order.None && !foe ? post : transform.position; var wall = OnTop ? Wall : null; DropOrders(); post = back; if (!TakeBucket(b, true)) return false; order = Order.Douse; perch = wall; return true;
        }
        void AfterFire() { order = Order.None; Halt(); if (Errands.Count > 0) return; if (perch.Here() && Man(perch)) return; if (!Holds) return; MoveTo(post); Holds = true; }
        protected override void Ashore(Vector3 p) { goal = post = p; order = Order.AttackMove; look = 0; }

        protected override void Describe(ref Mood m) { m.Angry = foe || order == Order.AttackMove; m.Calm &= !m.Angry; }
        protected override void OnHurt(Entity by) { if (Armed && order is Order.None or Order.AttackMove && !foe.Here() && by.Here() && by is not Building && !Holds && Game.CanFight(this, by)) foe = by; }

        public override void Tick(float dt)
        {
            Cool(dt); walled -= dt; if (TickBoarding(dt) || TickWall(dt)) return; if (!foe.Here() || foe.Owner.Allied(Owner)) foe = null; look -= dt; if (Errands.Count > 0 && Done && NextErrand()) return;
            switch (order)
            {
                case Order.March: if (Advance(dt) || Crowded(dt)) { Halt(); order = Order.None; post = transform.position; Pace = null; } return;
                case Order.Douse: if (!TickBucket(dt)) AfterFire(); return;
                case Order.Attack: if (target.Here() && !target.Owner.Allied(Owner)) { if (breach.Here() && target.Distance(transform.position) > Reach) { if (BreakIn(target.transform.position, FootOf(target), dt)) return; } if (Engage(target, dt)) return; if (Shut) { walled = 6; if (BreakIn(target.transform.position, FootOf(target), dt)) return; } } order = Order.None; target = foe = null; post = transform.position; Halt(); return;
            }
            bool stays = Holds || OnTop || Rooted; if (Armed && look <= 0) { look = .4f; if (!foe || foe is Building || (!IsStriking && foe.Distance(transform.position) > Reach)) foe = Game.NearestFoe(this, stays || walled > 0 ? Reach : Mathf.Max(Reach + 4, Balance.AggroRange), order == Order.AttackMove && !Passes) ?? foe; }
            if (foe)
            {
                bool leashed = order == Order.None && !OnTop && Game.Flat(transform.position, post) > Balance.LeashRange && !IsStriking; if (!leashed && Engage(foe, dt, !stays)) { closest = float.MaxValue; tries = 0; return; } if (Shut) walled = 5; foe = null; Halt(); if (leashed) look = 2.5f;
            }
            if (order == Order.AttackMove) { if ((Shut || breach is not null) && BreakIn(goal, null, dt)) return; if (!IsMoving && Game.Flat(transform.position, goal) is > 4 and var far) { if (far > closest - 2) tries++; closest = Mathf.Min(closest, far); if (tries > 1 || !Route(goal) || Game.Flat(Destination, transform.position) < 2) { order = Order.None; post = transform.position; Pace = null; Halt(); return; } } if (Advance(dt) || Crowded(dt)) { Halt(); order = Order.None; post = transform.position; Pace = null; } } // the place is taken by others: near is good enough
            else if (!stays && Game.Flat(transform.position, post) > 5) { if (!IsMoving) { Route(post); if (Game.Flat(Destination, transform.position) < 2) post = transform.position; } Advance(dt); }
            else if (IsMoving) Advance(dt);
        }
    }

    public sealed partial class Soldier : Fighter
    {
        float ranks; int neighbours;
        /// <summary>Hoplites stand shield to shield: up to 3 more armor.</summary>
        bool Phalanx => Kind == UnitKind.Spearman && Info.Weapon == "Dory";
        public int ShieldWall => neighbours;
        public override float Armor(bool arrow) => base.Armor(arrow) + neighbours;
        public override void Tick(float dt)
        {
            if (Phalanx && (ranks -= dt) < 0) { ranks = 1; int n = 0; foreach (var e in Owner.Entities) if (e != this && e is Soldier { Present: true } s && s.Phalanx && Game.Flat(s.transform.position, transform.position) < 4.5f && ++n == 3) break; neighbours = n; }
            if (Info.Docks && TickDock(dt)) return; base.Tick(dt);
        }
        public string Status => IsBoarding ? "Going on board" : Aboard ? "On board" : Dousing ? BucketStatus : Docked ? "The bridge is down" : berth ? "Rolling to the wall" : Crossing ? "Crossing the bridge" : Bound && !OnTop ? "Climbing the wall" : OnTop && !IsAttacking ? "On the wall" : Breach && (!IsAttacking || order == Order.Attack) ? "Breaking through" : IsAttacking ? "Fighting" : order == Order.AttackMove ? "Marching, ready to fight" : order == Order.March ? "Marching" : Holds ? "Holding the ground" : "On guard";
    }
}
