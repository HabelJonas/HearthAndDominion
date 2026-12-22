using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The goods below deck: picked up at sea or brought along from home, and carried ashore at a Hearth or a Dock.</summary>
    public sealed partial class Ship
    {
        public const float HarbourRange = 54; const float UnloadPause = .45f, UnloadPiece = 28;
        /// <summary>Until the Hearth is founded, everything the people own lies in the hold of the founding ship.</summary>
        public Stockpile Hold { get; private set; } = new(default);
        public float Loaded { get { float n = 0; foreach (var k in Balance.Gathered) n += Hold[k]; return n; } }
        public float HoldRoom => Mathf.Max(0, Info.Hold - Loaded);
        Building harbour; bool bringing, unloading; float unloadTimer, landed;
        /// <summary>On the way to a harbour to unload there.</summary>
        public bool IsBringing => bringing;
        public bool IsUnloading => unloading;

        public static bool IsHarbour(Building b) => b.Here() && (b.Kind == BuildingKind.Hearth || b.Kind == BuildingKind.Dock && b.Complete);
        bool Moored(Building b) => IsHarbour(b) && b.Owner == Owner && b.Foot.Distance(transform.position) < HarbourRange;
        public Building NearestHarbour() { Building best = null; float bd = float.MaxValue; foreach (var b in Owner.Buildings) if (IsHarbour(b)) { float d = b.Foot.Distance(transform.position); if (d < bd) { bd = d; best = b; } } return best; }
        /// <summary>Puts goods below deck and returns how much found room.</summary>
        public float Stow(ResourceKind k, float amount) { amount = Mathf.Min(amount, HoldRoom); if (amount > 0) Hold.Add(k, amount); return Mathf.Max(0, amount); }

        /// <summary>The settlers' own supplies stay on board when the Hearth is founded and are carried ashore from there.</summary>
        void KeepSupplies() { var mine = new Stockpile(default); foreach (var k in Balance.Gathered) { mine.Add(k, Owner.Stock[k]); Owner.Stock.Consume(k, Owner.Stock[k]); } Hold = mine; }

        /// <summary>Sails to a harbour, by default the closest one, and carries everything ashore.</summary>
        public bool Unload(Building at = null)
        {
            at = IsHarbour(at) && at.Owner == Owner ? at : NearestHarbour(); if (!at || Loaded <= 0 || ReferenceEquals(Hold, Owner.Stock)) return false; if (Moored(at)) { DropOrders(); Halt(); harbour = at; bringing = true; return true; }
            if (!Mooring(at, out var berth)) return false; MoveTo(berth); if (order == Order.None) return false; harbour = at; bringing = true; return true;
        }
        public bool CanUnload(Building at) { at = IsHarbour(at) && at.Owner == Owner ? at : NearestHarbour(); return at && Loaded > 0 && !ReferenceEquals(Hold, Owner.Stock) && (Moored(at) || Mooring(at, out _)); }
        /// <summary>Open water in front of the pier.</summary>
        public bool Mooring(Building at, out Vector3 berth) => Game.Map.Nav.Nearest(at.transform.position + at.transform.forward * (at.Kind == BuildingKind.Hearth ? 46 : 27) + at.transform.right * (Id % 3 * 9 - 9), true, 40, out berth) && Game.Map.Nav.SameRegion(berth, transform.position);

        void TickCargo(float dt)
        {
            bool rests = !IsMoving && !IsFounding && !IsLanding && !ReferenceEquals(Hold, Owner.Stock); if (!rests || Loaded < .5f) { if (unloading && Loaded < .5f) Emptied(); unloading = false; if (bringing && !IsMoving) bringing = false; return; }
            if (!Moored(harbour)) { harbour = NearestHarbour(); if (!Moored(harbour)) { unloading = bringing = false; return; } }
            LieAlong(harbour, dt); if (!unloading) { unloading = true; unloadTimer = .3f; landed = 0; } if ((unloadTimer -= dt) > 0) return; unloadTimer = UnloadPause;
            var kind = Balance.Gathered.OrderByDescending(k => Hold[k]).First(); float piece = Mathf.Min(UnloadPiece, Hold[kind]); if (Hold[kind] - piece < 1) piece = Hold[kind]; Hold.Consume(kind, piece); Owner.Stock.Add(kind, piece); landed += piece;
            var to = harbour.Kind == BuildingKind.Hearth ? harbour.transform.position + harbour.transform.forward * (harbour.Info.Foot.y - 1) : harbour.transform.position; if (Shown) Game.Effects.Toss(transform.position + Vector3.up * 3, to + Vector3.up * .5f, Crate(kind)); Game.Echo?.Toss(this, to, kind); Game.Popup(Owner, to + Vector3.up * (5 + Mathf.Repeat(landed / 28, 3) * 1.6f), $"+{Mathf.RoundToInt(piece)}{Balance.Unit(kind)}", kind, true); ShowCargo();
        }
        void Emptied() { harbour = null; bringing = false; if (landed > 1) Game.Notify(Owner, $"{Title}: everything is ashore."); landed = 0; ShowCargo(); }
        public static string Crate(ResourceKind k) => k switch { ResourceKind.Wood => "LoadWood", ResourceKind.Food => "LoadFood", ResourceKind.Water => "LoadWater", ResourceKind.Stone => "LoadStone", _ => "LoadGold" };

        // ---------- what lies on deck ----------
        readonly GameObject[] crates = new GameObject[5]; static readonly Vector2[] Places = { new(0, -1.6f), new(-.9f, -2.7f), new(.9f, -2.7f), new(-.8f, -3.9f), new(.8f, -3.9f) };
        /// <summary>One bundle on deck for every kind of goods, larger when there is more of it.</summary>
        public void ShowCargo()
        {
            if (!deck) return; for (int i = 0; i < 5; i++)
            {
                float much = Hold[Balance.Gathered[i]]; if (much < 1) { if (crates[i]) { Destroy(crates[i]); crates[i] = null; } continue; }
                if (!crates[i]) { crates[i] = Game.Assets.Spawn(Crate(Balance.Gathered[i]), deck); bool big = Kind == UnitKind.Hearthbearer; crates[i].transform.localPosition = new Vector3(Places[i].x * (big ? 1.4f : 1), big ? 2.6f : Kind == UnitKind.Warship ? 1.15f : 1.05f, Places[i].y); crates[i].transform.localRotation = Quaternion.Euler(0, i * 37, 0); }
                crates[i].transform.localScale = Vector3.one * Mathf.Lerp(.9f, 2.1f, Mathf.Sqrt(Mathf.Clamp01(much / 260)));
            }
        }

        /// <summary>Goods of a sunken ship drift on the water, for whoever comes first.</summary>
        void LoseCargo()
        {
            if (Game.IsReplica || ReferenceEquals(Hold, Owner.Stock)) return; int i = 0; foreach (var k in Balance.Gathered) for (float left = Hold[k] * .6f; left > 5 && i < 8; left -= 80, i++) { float a = i * 2.4f; var p = transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (4 + i); p.y = 0; if (Game.Map.Nav.IsSailable(p)) Game.AddFlotsam(p, k, Mathf.RoundToInt(Mathf.Min(80, left))); }
        }
    }
}
