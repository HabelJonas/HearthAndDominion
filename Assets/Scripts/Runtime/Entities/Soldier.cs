using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Orders for everyone who fights: march, attack on the way, attack one target or hold the ground.</summary>
    public abstract partial class Fighter : Unit
    {
        protected enum Order { None, March, AttackMove, Attack }
        protected Order order; protected Vector3 post; Entity target, foe; Vector3 goal; float look; public bool Holds { get; private set; }
        public Entity Foe => foe;
        public bool IsIdle => order == Order.None && !foe && !IsBoarding && Present && Errands.Count == 0;
        /// <summary>Nothing left to finish before the next order of the queue.</summary>
        protected virtual bool Done => order == Order.None && !foe;
        public bool IsAttacking => foe.Here();
        public Vector3 Goal => goal;
        bool Armed => Info.Attack > 0;

        protected override void Prepare() { post = goal = transform.position; look = Noise.Hash(Id, 3, 5) * .5f; }
        protected override void DropOrders() { order = Order.None; target = foe = null; Pace = null; StopBoarding(); }
        public virtual void MoveTo(Vector3 p) { DropOrders(); Holds = false; if (Route(p)) { order = Order.March; goal = p; } post = p; }
        public virtual void AttackMove(Vector3 p) { if (!Armed) { MoveTo(p); return; } DropOrders(); Holds = false; order = Order.AttackMove; goal = post = p; Route(p); }
        public virtual void Assault(Entity e) { if (!Armed || !e.Here()) return; DropOrders(); order = Order.Attack; target = foe = e; }
        public virtual void Stop() { DropOrders(); Halt(); post = transform.position; }
        public void Hold() { Stop(); Holds = true; }
        protected override void Ashore(Vector3 p) { goal = post = p; order = Order.AttackMove; look = 0; }

        protected override void Describe(ref Mood m) { m.Angry = foe || order == Order.AttackMove; m.Calm &= !m.Angry; }
        protected override void OnHurt(Entity by) { if (Armed && order is Order.None or Order.AttackMove && !foe.Here() && by.Here() && by is not Building && !Holds && Game.CanFight(this, by)) foe = by; }

        public override void Tick(float dt)
        {
            Cool(dt); if (TickBoarding(dt)) return; if (!foe.Here()) foe = null; look -= dt; if (Errands.Count > 0 && Done && NextErrand()) return;
            switch (order)
            {
                case Order.March: if (Advance(dt)) { order = Order.None; post = transform.position; Pace = null; } return;
                case Order.Attack: if (target.Here() && Engage(target, dt)) return; order = Order.None; target = foe = null; post = transform.position; Halt(); return;
            }
            if (Armed && look <= 0) { look = .4f; if (!foe || foe is Building || (!IsStriking && foe.Distance(transform.position) > Reach)) foe = Game.NearestFoe(this, Holds ? Reach : Mathf.Max(Reach + 4, Balance.AggroRange), order == Order.AttackMove) ?? foe; }
            if (foe)
            {
                bool leashed = order == Order.None && Game.Flat(transform.position, post) > Balance.LeashRange && !IsStriking; if (!leashed && Engage(foe, dt, !Holds)) return; foe = null; Halt(); if (leashed) look = 2.5f;
            }
            if (order == Order.AttackMove) { if (!IsMoving && Game.Flat(transform.position, goal) > 4) { if (!Route(goal) || Game.Flat(Destination, transform.position) < 2) { order = Order.None; post = transform.position; } } if (Advance(dt)) { order = Order.None; post = transform.position; Pace = null; } }
            else if (!Holds && Game.Flat(transform.position, post) > 5) { if (!IsMoving) { Route(post); if (Game.Flat(Destination, transform.position) < 2) post = transform.position; } Advance(dt); }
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
            base.Tick(dt);
        }
        public string Status => IsBoarding ? "Going on board" : Aboard ? "On board" : IsAttacking ? "Fighting" : order == Order.AttackMove ? "Marching, ready to fight" : order == Order.March ? "Marching" : Holds ? "Holding the ground" : "On guard";
    }
}
