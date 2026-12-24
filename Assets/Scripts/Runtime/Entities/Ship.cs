using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Founding ship, transport or warship. All of them carry people and land them on any shore.</summary>
    public sealed partial class Ship : Fighter
    {
        public const float WadeRange = 46;
        protected override bool Sails => true;
        protected override float Speed => Info.Speed * (Pace is { } p ? Mathf.Min(1, p / Info.Speed) : 1) * Owner.Of(Stat.ShipSpeed);
        protected override float TurnRate => Kind == UnitKind.Hearthbearer ? 55 : 75;
        protected override Bounds Body => Kind == UnitKind.Hearthbearer ? new(new Vector3(0, 6.5f, 0), new Vector3(9, 15, 27)) : new(new Vector3(0, 5.5f, 0), new Vector3(7, 13, 19));
        /// <summary>The ice holds this ship. It cannot sail, but it can fight, and people can climb down onto the ice.</summary>
        public bool Stuck => Game.Map.Nav.Holds(transform.position); protected override bool Rooted => Stuck;
        internal override void GroundChanged() { if (!Stuck) { base.GroundChanged(); return; } if (IsMoving || order != Order.None || drifting) { DropOrders(); Halt(); } knots = helm = 0; drifting = false; post = transform.position; }
        HearthSite? pending; Vector3? landing; Vector3 shore; float unload; Transform deck; public Transform Deck => deck;
        public bool IsFounding => pending.HasValue;
        public bool IsLanding => landing.HasValue;
        protected override bool Done => base.Done && !IsFounding && !IsLanding && !IsBringing;

        // ---------- people on board ----------
        public readonly List<Unit> Passengers = new();
        public int Room => Info.Cargo - Passengers.Sum(p => p.Info.People);
        public bool HasRoomFor(Unit u) => Room >= u.Info.People;
        public void TakeAboard(Unit u)
        {
            int i = 0; while (Passengers.Exists(p => p.transform.localPosition == Place(i))) i++; Passengers.Add(u); u.StepAboard(this, deck, Place(i));
            Vector3 Place(int k) => Kind == UnitKind.Hearthbearer ? new Vector3((k % 2 * 2 - 1) * 2.1f, 2.6f, 2.8f - k / 2 * 1.7f) : new Vector3((k % 2 * 2 - 1) * 1.15f, Kind == UnitKind.Warship ? 1.15f : 1.05f, 3.6f - k / 2 * 1.35f);
        }

        /// <summary>Sails to the shore closest to the people who want to come on board.</summary>
        public void Approach(Vector3 people) { pending = null; landing = null; DropOrders(); if (Game.Map.Nav.Nearest(people, true, 120, out var p) && Game.Flat(p, transform.position) > 6) MoveTo(p); }

        /// <summary>Brings everyone on board to a place on land. They wade the last metres and march on.</summary>
        public bool Land(Vector3 goal)
        {
            if (Passengers.Count == 0) return false; if (Stuck) { if (!CanLand(goal)) return false; DropOrders(); Halt(); landing = goal; shore = transform.position + transform.right * (Vector3.Dot(goal - transform.position, transform.right) < 0 ? -7 : 7); return true; } if (!FindLanding(goal, out var water, out var beach)) return false; MoveTo(water); landing = goal; shore = beach; return true;
        }
        public bool CanLand(Vector3 goal) => Stuck ? Game.SameLand(transform.position, goal) : FindLanding(goal, out _, out _);
        bool FindLanding(Vector3 goal, out Vector3 water, out Vector3 beach)
        {
            water = beach = goal; if (!Game.Map.Nav.Nearest(goal, false, 40, out goal)) return false; float best = float.MaxValue; bool found = false; // the shore of that island closest to the goal, with open water in front
            for (int ring = 0; ring < 30 && !(found && ring * 8 > best + 24); ring++) for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12; var p = goal + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ring * 8; if (Mathf.Abs(p.x) > IslandMap.Half - 10 || Mathf.Abs(p.z) > IslandMap.Half - 10 || !Game.Map.Nav.IsSailable(p) || !Game.Map.Nav.SameRegion(p, transform.position)) continue;
                if (!Game.Map.Nav.NearestOn(p, goal, WadeRange - 6, out var b) || Game.Flat(b, p) > WadeRange - 6) continue; float score = Game.Flat(p, goal) + Game.Flat(p, transform.position) * .15f; if (score < best) { best = score; water = p; beach = b; found = true; }
            }
            return found;
        }

        void TickLanding(float dt)
        {
            if (landing is not { } goal || (unload -= dt) > 0) return; if (Game.Flat(transform.position, shore) > WadeRange) { if (!IsMoving && order == Order.None) landing = null; return; }
            unload = .3f; if (Passengers.Count == 0) { landing = null; return; } var u = Passengers[^1]; Passengers.RemoveAt(Passengers.Count - 1); int i = Passengers.Count; var offset = new Vector3(i % 4 - 1.5f, 0, i / 4 - 1.5f) * 2.4f;
            u.StepAshore(transform.position + (shore - transform.position).normalized * 4, shore + offset * .7f, goal + offset);
        }

        protected override void Prepare()
        {
            base.Prepare(); bool big = Kind == UnitKind.Hearthbearer; if (big && !Owner.Hearth) Hold = Owner.Stock; deck = new GameObject("Deck").transform; deck.SetParent(Visual, false); deck.localScale = Vector3.one / Info.Scale;
            if (big) Puffs.Smoke(Visual, new Vector3(0, 8.5f, -7.5f) / Info.Scale, .5f);
        }

        protected override void DropOrders() { base.DropOrders(); pending = null; landing = null; bringing = unloading = false; harbour = null; }
        public void SailTo(Vector3 goal) => MoveTo(goal);
        public override void Restored() => ShowCargo();

        public bool Found(HearthSite site)
        {
            if (Kind != UnitKind.Hearthbearer || Owner.Hearth || Game.IsHearthNear(site.Position)) return false; MoveTo(site.Anchorage); if (order == Order.None) return false;
            pending = site; return true;
        }

        public override void Tick(float dt)
        {
            for (int i = Game.Flotsam.Count - 1; i >= 0; i--) if (Game.Flat(Game.Flotsam[i].transform.position, transform.position) < 15) Game.Flotsam[i].Collect(this);
            TickLanding(dt); base.Tick(dt); Glide(dt); TickCargo(dt);
            if (pending is { } site && (order == Order.None || Game.Flat(transform.position, site.Anchorage) < Balance.FoundingRange))
            {
                pending = null;
                if (Game.Flat(transform.position, site.Anchorage) > Balance.FoundingRange || !Game.FoundHearth(Owner, site)) Game.Notify(Owner, "The Hearth cannot be built there."); else KeepSupplies();
            }
        }
        /// <summary>Everyone on board goes down with the ship.</summary>
        public override void Fall() { foreach (var p in Passengers.ToList()) Game.Lost(p); Passengers.Clear(); LoseCargo(); }

        protected override Vector3 Place(Vector3 p) { p.y = 0; return p; }

        Rigging rigging;
        protected override void BuildBody() { Visual.localScale = Vector3.one * Info.Scale; var b = Body; rigging = Rigging.Make(this, Visual, Info.Scale, b.extents.x * .55f, b.extents.z * .92f); }
        protected override void Update() { base.Update(); if (!Shown && rigging) rigging.Step(Time.deltaTime, 0, 0, 0, false); }
        protected override void Animate(float dt, float moved) { PoseHull(dt); rigging.Step(dt, knots, Way, helm, true); }

        public string Status => IsFounding ? "Sailing to found the Hearth" : IsLanding ? IsMoving ? "Sailing to land the troops" : "Landing the troops" : IsUnloading ? $"Unloading at the {harbour.Title}" : IsBringing ? "Bringing goods home" : IsAttacking ? "In battle" : IsMoving ? "Sailing" : Stuck ? "Stuck in the ice" : "At anchor";
    }
}
