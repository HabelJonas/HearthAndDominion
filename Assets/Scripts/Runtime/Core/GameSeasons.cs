using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What the seasons do to a match: fields rest, wells and the sea freeze, stoves set houses on fire, and in the end the ice breaks. Nothing of it has to be saved or told to a friend's computer, because it all follows from the clock.</summary>
    public sealed partial class Game
    {
        /// <summary>The time of the year. Always summer in a match without winters.</summary>
        [field: Unsaved] public Year Year { get; private set; }
        /// <summary>Another season has begun, or the ice has come or gone. Both computers of a shared match hear of it.</summary>
        public event System.Action<Year> SeasonTurned;
        float stove; [Unsaved] float crates;

        /// <summary>For tests and pictures: the clock jumps to another time of the year.</summary>
        public void TurnTo(float clock) { Clock = clock; Turn(); }
        /// <summary>Goes on with the year. Quiet: after loading, when nothing of it is news.</summary>
        void Turn(bool quiet = false)
        {
            if (!Setup.Winters) return; var was = Year; Year = Year.At(Clock, Map.Nav.Narrows); bool turned = !Year.Same(was), froze = Year.Holds && !Map.Nav.Frozen, broke = !Year.Holds && Map.Nav.Frozen;
            if (froze) Freeze(quiet); if (broke) Break(!quiet); if (Year.Thin > 0 && Map.Nav.Frozen) Map.Nav.Crack(); if (quiet) return; if (turned) Announce(); if (froze) Tell(Year.Great ? "The sea is frozen. From now on armies can walk anywhere, and no ship can sail." : "The ice holds. The narrow waters between the islands can be crossed on foot, and ships close to the shore are stuck.");
            if (Year.Thin > 0 && Year.Adrift <= 0 && Year.Winter > 1) { if (was.Thin <= 0) Tell($"The ice is getting thin. In {Balance.ThinSeconds:0} seconds it breaks, and whoever is still on it drowns."); if (!IsReplica && (was.Thin <= 0 || (int)(was.Thin * 12) != (int)(Year.Thin * 12))) LeaveIce(); } if (turned || froze || broke) SeasonTurned?.Invoke(Year);
        }
        void Tell(string text) { foreach (var p in Players) Notify(p, text); }

        void Announce()
        {
            if (Year.Season == Season.Summer) return; foreach (var p in Players)
            {
                int farmers = Year.IsWinter ? p.Buildings.Sum(b => b.Field && b.Source ? b.Source.Workers : 0) : p.Villagers.Count(v => v.Plot); bool one = farmers == 1; string all = one ? "Your farmer" : $"Your {farmers} farmers"; Notify(p, Year.Season switch
                {
                    Season.Autumn => Year.Winter switch { 1 => "Autumn has come, and the fields give half as much again. In two minutes it snows for the first time: store food, water and firewood.", 2 => "Autumn has come. The next winter is a hard one: wells freeze, and the narrow waters turn to ice.", _ => "The last autumn. The winter that follows stays until one of you has won, and the whole sea will freeze." },
                    Season.Winter => Year.Winter switch { 1 => "The first snow falls. The fields rest until spring, and every meal needs firewood." + (farmers > 0 ? $" {all} {(one ? "goes" : "go")} for it, unless you have other work for them." : ""), 2 => "A hard winter begins. The wells freeze, and ice grows along the shores." + (farmers > 0 ? $" {all} {(one ? "takes" : "take")} up their winter work." : ""), _ => "The great winter has come, and it will not end. The sea freezes, and it gets colder all the time. Whoever runs out of firewood loses the fire in their Hearth." },
                    _ => farmers > 0 ? $"Spring has come. {all} {(one ? "returns" : "return")} to the fields." : "Spring has come. The fields can be worked again."
                });
            }
        }

        // ---------- what the season does to the work ----------
        /// <summary>The wood one person burns at a meal right now.</summary>
        public float Firewood => Burnt(Year);
        float Burnt(in Year y) => Setup.Difficulty == Difficulty.Peaceful && !Setup.Versus ? Mathf.Min(Balance.MostPeaceful, Balance.Firewood(y)) : Balance.Firewood(y);
        /// <summary>How many meals fall into the winter that comes, or into what is left of this one. The great winter has no end, so it is ten of them.</summary>
        public int MealsOfWinter(Player p) => Year.Winter == Balance.Winters ? 10 : Year.IsWinter ? Mathf.Max(0, 1 + Mathf.FloorToInt((Year.Left - p.NextMeal) / Balance.MealSeconds)) : Mathf.RoundToInt(Balance.WinterSeconds / Balance.MealSeconds);
        /// <summary>What a people needs for all these meals. 0 for everything that nobody eats, drinks or burns.</summary>
        public float Takes(Player p, ResourceKind k)
        {
            if (!Setup.Winters || k is not (ResourceKind.Food or ResourceKind.Water or ResourceKind.Wood)) return 0; int meals = MealsOfWinter(p); if (k != ResourceKind.Wood) return p.MealNeed(k) * meals; if (Year.IsWinter && !WinterFor(p)) meals = Mathf.Max(0, meals - Mathf.CeilToInt(p.MildLeft / Balance.MealSeconds));
            float each = 0, first = Clock + p.NextMeal; if (!Year.IsWinter) while (first < Clock + Year.Left) first += Balance.MealSeconds; for (int i = 0; i < meals; i++) each += Burnt(Year.At(first + i * Balance.MealSeconds)); return p.People * each * p.Of(Stat.MealWood);
        }
        /// <summary>Winter for this people. A prayer can keep it away for a while.</summary>
        public bool WinterFor(Player p) => Year.IsWinter && p.Of(Stat.Mild) <= 0;
        /// <summary>What the time of the year makes of the work at a building: 1 is normal, 0 when it rests.</summary>
        public float Flow(Building b) => b.Kind switch { BuildingKind.Farm => WinterFor(b.Owner) ? 0 : Year.Season == Season.Autumn ? Balance.HarvestTime : 1, BuildingKind.Well => Year.Hard && WinterFor(b.Owner) ? Balance.FrozenWell : 1, BuildingKind.FisherHut => Year.Hard ? Balance.FrozenNets : 1, _ => 1 };

        /// <summary>Ice lies before this harbour, so nothing gets in or out.</summary>
        public bool IcedIn(Building harbour) => Map.Nav.Holds(harbour.transform.position + harbour.transform.forward * 20);

        /// <summary>What only makes sense with winters is not offered in a match without them.</summary>
        public bool Offers(Upgrade u) => (Setup.Winters || u != Upgrade.TiledStoves) && Offers(Balance.Upgrades[u].At);
        /// <summary>Workshops and taverns belong to matches with goods.</summary>
        public bool Offers(BuildingKind k) => Setup.Goods || !Balance.ForGoods(k);
        /// <summary>What a blessing costs this people now. Mild days cost twice as much every time.</summary>
        public float FaithFor(Player p, Blessing b) { var i = Balance.Blessings[b]; return i.Winter ? i.Faith * Mathf.Pow(2, Mathf.Min(p.Pleas, 20)) : i.Faith; }
        public IEnumerable<Blessing> BlessingsOf(Player p) => p.Civ.Blessings.Where(b => Setup.Winters || !Balance.Blessings[b].Winter);

        /// <summary>From the second winter on, people heat so much that now and then a house catches fire.</summary>
        void TickStoves(float dt)
        {
            if (!Year.Hard || (stove += dt) < 1) return; float t = stove; stove = 0; foreach (var p in Players)
            {
                if (!WinterFor(p) || p.Upgrades.Contains(Upgrade.TiledStoves) || random.NextDouble() > t / Balance.StoveSeconds) continue; var homes = p.Buildings.Where(b => b.Kind == BuildingKind.House && b.Complete && !b.Burning).ToList(); if (homes.Count < 5) continue;
                homes[random.Next(homes.Count)].Ignite(-1); Notify(p, "A stove has set a house on fire.");
            }
        }

        // ---------- the ice ----------
        /// <summary>Solid ground, without any ice under it.</summary>
        Vector3 Ashore(Vector3 p) { if (Map.Nav.OnShore(p)) return p; if (OnDeck(p, out var end)) p = end; return Map.Nav.NearestShore(p, 50, out var q) ? q : p; }
        /// <summary>The same island, or islands with a land bridge between them. People who look for work by themselves never cross the ice.</summary>
        public bool SameShore(Vector3 a, Vector3 b) => Map.Nav.Frozen ? Map.Nav.SameShore(Ashore(a), Ashore(b)) : SameLand(a, b);
        /// <summary>Stands on ice, with water below, and not on a pier.</summary>
        public bool OnIce(Vector3 p) => Map.Nav.IsIce(p) && !OnDeck(p, out _);
        /// <summary>A place one can stand on: the ground, or the ice above the water.</summary>
        public Vector3 OnFloor(Vector3 p) { p.y = Map.Nav.IsIce(p) ? FloorAt(p) : Map.HeightAt(p); return p; }
        /// <summary>Where something ends up that was left here: what falls into the sea is washed ashore.</summary>
        public Vector3 Firm(Vector3 p) => Map.Nav.OnLand(p) || OnDeck(p, out _) || !Map.Nav.NearestShore(p, 400, out var shore) ? p : Map.OnGround(shore);
        const float Wade = .9f;
        /// <summary>The water is too deep to stand here, and there is no ice on it.</summary>
        public bool Swims(Vector3 p) => Map.HeightAt(p) < -Wade && !Map.Nav.IsIce(p) && !OnDeck(p, out _);

        /// <summary>A crate that is frozen in belongs to whoever reaches it first.</summary>
        void TickCrates(float dt)
        {
            if (!Map.Nav.Frozen || (crates += dt) < .4f) return; crates = 0; for (int i = Flotsam.Count - 1; i >= 0; i--)
            {
                var at = Flotsam[i].transform.position; if (!Map.Nav.IsIce(at)) continue; Unit first = null; float best = 3.5f; foreach (var p in Players) foreach (var e in p.Entities) if (e is Unit { Present: true } u and not Ship) { float d = Flat(u.transform.position, at); if (d < best) { best = d; first = u; } } if (first) Flotsam[i].Collect(first);
            }
        }

        void Freeze(bool quiet)
        {
            Map.Nav.Freeze(Year.Winter == Balance.Winters ? Balance.WideIce : Map.Nav.Narrows); if (IsReplica || quiet) return; foreach (var side in Sides) foreach (var e in side.Entities) if (e is Unit u) u.GroundChanged();
        }
        /// <summary>Whoever stands above deep water goes down. Everyone close to the beach gets ashore, and the ships are free again.</summary>
        void Break(bool deadly)
        {
            var drowned = new List<Unit>(); foreach (var side in Sides) foreach (var e in side.Entities) if (e is Unit { Present: true } u and not Ship && OnIce(u.transform.position) && Map.HeightAt(u.transform.position) < -Wade) drowned.Add(u); Map.Nav.Thaw(); if (IsReplica || !deadly) return;
            foreach (var u in drowned) { u.Vanish(); Died(u, null); if (!u.Owner.IsWild) u.Owner.Losses++; } foreach (var side in Sides) foreach (var e in side.Entities) if (e is Unit { Alive: true, Present: true } u) { u.GroundChanged(); if (u is not Ship && !Map.Nav.OnLand(u.transform.position) && !OnDeck(u.transform.position, out _)) Ashore(u, 60); } foreach (var r in Relics) if (!r.Carrier && !r.Home) r.Drop(Firm(r.transform.position));
            foreach (var p in Players) { int mine = drowned.Count(u => u.Owner == p); var foes = drowned.Where(u => !u.Owner.Allied(p) && !u.Owner.IsWild).Select(u => u.Owner).ToList(); int theirs = foes.Count; if (mine + theirs > 0) Notify(p, "The ice has broken. " + (mine > 0 ? $"{Count(mine)} of your people drowned." : "") + (mine > 0 && theirs > 0 ? " " : "") + (theirs > 0 ? $"{(foes.Distinct().Count() == 1 ? foes[0].Called : "Your enemies")} lost {theirs} in the cold water." : "")); }
            static string Count(int n) => n == 1 ? "One" : n.ToString();
        }
        /// <summary>The ice cracks. Everyone who only stands around on it walks to the closest shore without being told.</summary>
        void LeaveIce() { foreach (var side in Players) foreach (var e in side.Entities) if (e is Unit { Present: true } u and not Ship && OnIce(u.transform.position)) Ashore(u, 260); }
        void Ashore(Unit u, float far) { if (!Map.Nav.NearestShore(u.transform.position, far, out var shore)) return; if (u is Villager { IsIdle: true } v) v.MoveTo(shore); else if (u is Fighter { IsIdle: true } f) f.MoveTo(shore); else if (u is Monk { IsIdle: true } m) m.MoveTo(shore); }
    }
}
