using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Fighting a fire: to the nearest well, fill a bucket, run to the flames, throw the water, and back again until the fire is out.</summary>
    public abstract partial class Unit
    {
        protected enum Relay { ToWell, Filling, ToFire, Throwing }
        Relay relay; Building fire, spring; Vector3 stand; float hands, shy; int vainly; bool summoned, full, stored;
        public bool CanDouse => this is Villager || Class is UnitClass.Infantry or UnitClass.Ranged;
        public bool Dousing => fire is not null;
        /// <summary>The fire this unit works on, and whether it came because of an order.</summary>
        public Building Blaze => fire; public bool Summoned => Dousing && summoned; public bool HasWater => full;
        /// <summary>Runs with water to a burning building of its own people. Without an order only while no enemy soldiers are close to it.</summary>
        public virtual bool Douse(Building b, bool order) => false;

        protected bool TakeBucket(Building b, bool order)
        {
            if (!CanDouse || Aboard || !b.Here() || !b.Burning || b.Owner != Owner) return false; if (fire && fire != b) fire.Helpers.Remove(this); fire = b; if (!b.Helpers.Contains(this)) b.Helpers.Add(this); summoned = order; vainly = 0;
            if (full ? ToFlames() : ToWell()) return true; GiveUp(); return false;
        }
        /// <summary>Whatever water is left goes back into the stock.</summary>
        protected void DropBucket() { if (!Dousing) return; if (fire) fire.Helpers.Remove(this); fire = spring = null; PourBack(); }
        void PourBack() { if (stored && !Game.IsReplica) Owner.Stock.Add(ResourceKind.Water, Balance.BucketWater); full = stored = false; }
        /// <summary>Has not failed to find a way to a fire in the last seconds.</summary>
        public bool Rested => Game.Clock >= shy;
        /// <summary>No way to the water or to the fire: does not try again for a while. When the way from the well to the fire is missing, nobody else needs to try either.</summary>
        void GiveUp() { shy = Game.Clock + 8; if (full && fire) fire.CutOffUntil = Game.Clock + 15; DropBucket(); }
        public override void Fall() { full = stored = false; DropBucket(); }

        bool Gets(Building b, float margin) { stand = FreePlace(b, margin); return Route(stand) && (rung != Rung.Ground || !Shut); }
        bool ToWell() { relay = Relay.ToWell; spring = Game.NearestWell(Owner, transform.position, fire.transform.position); return spring && Gets(spring, 1); }
        bool ToFlames() { relay = Relay.ToFire; return Gets(fire, 1.9f); }
        /// <summary>A free place beside a building, on the side where someone comes from.</summary>
        Vector3 FreePlace(Building b, float margin)
        {
            var from = transform.position; var best = b.Foot.Edge(from, margin); float bd = float.MaxValue; for (int i = 0; i < b.Foot.Slots; i++)
            {
                var p = b.Foot.Slot(i, margin); float d = Game.Flat(p, from); if (d >= bd || Game.Map.HeightAt(p) < .3f || Game.Map.Nav.InWall(p, .35f, b.Foot, Owner.Index)) continue; bool free = true; foreach (var e in Owner.Entities) if (e is Unit { Dousing: true } u && u != this && Game.Flat(u.stand, p) < .9f) { free = false; break; } if (free) { bd = d; best = p; }
            }
            return best;
        }

        /// <summary>One moment of the work. False when there is nothing more to do.</summary>
        protected bool TickBucket(float dt)
        {
            if (!fire.Here() || !fire.Burning) { var next = summoned ? Game.NextFire(Owner, transform.position, Balance.WellArea, false) : null; if (next && TakeBucket(next, true)) return true; DropBucket(); return false; }
            if (!summoned && fire.Besieged) { DropBucket(); return false; } float work = dt * Owner.Of(Stat.FireRuns); switch (relay)
            {
                case Relay.ToWell:
                    if (!spring.Here()) return On(ToWell()); if (!Advance(dt)) return true; if (Game.Flat(transform.position, stand) > 3) return On(++vainly < 4 && ToWell());
                    relay = Relay.Filling; stored = Owner.Stock[ResourceKind.Water] >= Balance.BucketWater; hands = (Balance.BucketHands + (stored ? 0 : Balance.BucketDraw)) * (Game.Year.Hard && Game.WinterFor(Owner) ? Balance.FrozenBucket : 1); if (stored) { Owner.Stock.Consume(ResourceKind.Water, Balance.BucketWater); Game.Popup(Owner, transform.position + Vector3.up * 4, $"-{Balance.BucketWater:0} L", ResourceKind.Water, false); } Face(spring.transform.position); return true;
                case Relay.Filling: if (!spring.Here()) { PourBack(); return On(ToWell()); } if ((hands -= work) > 0) return true; full = true; return On(ToFlames());
                case Relay.ToFire: if (!Advance(dt)) return true; if (Game.Flat(transform.position, stand) > 3) return On(++vainly < 4 && ToFlames()); relay = Relay.Throwing; hands = Balance.BucketHands; Face(fire.Foot.Edge(transform.position, 0)); return true;
                default: if ((hands -= work) > 0) return true; full = stored = false; vainly = 0; fire.Quench(); return !fire.Burning || On(ToWell());
            }
            bool On(bool found) { if (!found) GiveUp(); return found; }
        }

        // ---------- looks ----------
        public string BucketStatus => relay switch { Relay.ToWell => "Running for water", Relay.Filling => stored ? "Filling a bucket" : "Drawing water for a bucket", Relay.ToFire => "Carrying water to the fire", _ => "Putting out the fire" };
        void ShowBucket(ref Mood m)
        {
            bool still = !IsMoving && !Climbs; m.Weapon = m.Load = null; m.Calm = m.Angry = false; m.Rate = Owner.Of(Stat.FireRuns); m.Act = !still ? Act.None : relay == Relay.Throwing ? Act.Douse : relay != Relay.Filling ? Act.None : stored ? Act.Dip : Act.Haul; m.Tool = m.Act == Act.Haul ? null : full ? "ToolBucketFull" : "ToolBucket";
            if (m.Act == Act.Haul && spring) m.Focus = spring.Pulley + (transform.position - spring.transform.position).normalized * .16f;
        }
        /// <summary>The bucket dips into the water, or its water flies into the flames.</summary>
        protected void Splash()
        {
            if (!Shown) return; var hand = transform.position + transform.forward * .7f + Vector3.up * 1.6f; if (relay == Relay.Throwing && fire) { var to = fire.Foot.Edge(transform.position, -.8f); to.y = Mathf.Min(fire.transform.position.y + fire.Height * .5f, hand.y + 3.5f); Game.Effects.Pour(hand, to); Sounds.At("douse", to); }
            else if (relay == Relay.Filling) { Game.Effects.Burst(transform.position + transform.forward * .9f + Vector3.up * 1.1f, new Color(.6f, .88f, .98f), stored ? 6 : 2, 2.4f); Sounds.At(stored ? "dip" : "bucket", transform.position); }
        }
    }
}
