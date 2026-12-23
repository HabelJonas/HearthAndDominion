using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    public sealed partial class Player
    {
        [Unsaved] public readonly int Index; [Unsaved] public string Name; [Unsaved] public readonly Color Color; [Unsaved] public bool IsHuman; [Unsaved] public readonly Civilization Civ;
        /// <summary>The name of the person who leads this people, when two people play.</summary>
        [Unsaved] public string Person;
        /// <summary>For sentences to the other side: "Your rival has ...", or the name of a friend.</summary>
        public string Called => Person ?? "Your rival";
        /// <summary>The owner of all animals has no people of its own.</summary>
        public bool IsWild => Civ == null;
        public readonly Stockpile Stock = new(Balance.ShipSupplies);
        public readonly List<Entity> Entities = new();
        public Ship Ship; public Building Hearth;
        public Age Age = Age.Landfall;
        public bool Hungry, Thirsty, Founded, Defeated; public int Defeats, Losses, Blessings; public float Handicap = 1;
        readonly float[] prices = { 1, 1, 1, 1 };
        public float PriceOf(int trade) => Mathf.Round(Balance.Trades[trade].Gold * prices[trade]);
        public Cost TradeCost(int trade) { var t = Balance.Trades[trade]; return !t.Sell ? new Cost(gold: PriceOf(trade)) : t.Kind == ResourceKind.Food ? new Cost(food: t.Amount) : new Cost(water: t.Amount); }
        public string WhyNotTrade() { foreach (var b in Buildings) if (b.Complete && b.Info.Merchants) return null; return "Merchants come to a Dock"; }
        /// <summary>One deal with the merchants. The price gets worse with every deal and recovers with time.</summary>
        public bool Trade(int trade)
        {
            var t = Balance.Trades[trade]; float gold = PriceOf(trade); if (WhyNotTrade() != null || !Stock.Pay(TradeCost(trade))) return false; Stock.Add(t.Sell ? ResourceKind.Gold : t.Kind, t.Sell ? gold : t.Amount); prices[trade] = Mathf.Clamp(prices[trade] * (t.Sell ? 1 - Balance.TradeStep : 1 + Balance.TradeStep), .2f, 4); return true;
        }
        /// <summary>Only people are limited to resources they have discovered.</summary>
        public bool KnowsMap;
        readonly Game game; readonly Dictionary<Material, Material> teamMaterials = new();

        public Player(Game game, int index, string name, Color color, bool human, Civilization civ) { this.game = game; Index = index; Name = name; Color = color; IsHuman = human; KnowsMap = !human; Civ = civ; Recount(); }

        public IEnumerable<Villager> Villagers => Entities.OfType<Villager>().Where(v => v.Alive);
        public IEnumerable<Building> Buildings => Entities.OfType<Building>().Where(b => b.Alive);
        public IEnumerable<Soldier> Soldiers => Entities.OfType<Soldier>().Where(s => s.Alive);
        public IEnumerable<Monk> Monks => Entities.OfType<Monk>().Where(m => m.Alive);
        public IEnumerable<Ship> Ships => Entities.OfType<Ship>().Where(s => s.Alive);
        public int VillagerCount { get { int n = 0; foreach (var e in Entities) if (e is Villager { Alive: true }) n++; return n; } }
        /// <summary>Everyone who eats and needs a bed.</summary>
        public int People { get { int n = 0; foreach (var e in Entities) if (e is Unit { Alive: true } u) n += u.Info.People; return n; } }
        public int Housing { get { float n = 0; foreach (var e in Entities) if (e is Building { Complete: true, Alive: true } b) n += b.Info.Housing + (b.Kind == BuildingKind.Hearth ? 5 * (int)Age : b.Kind == BuildingKind.House ? Of(Stat.HouseRoom) : 0); return Mathf.Min(Balance.MaxPeople, (int)n); } }
        public float WorkRate => (Hungry || Thirsty ? Balance.NeedyWorkRate : 1) * Mathf.Pow(Balance.AgeWorkRate, (int)Age) * Of(Stat.Work) * Handicap;
        public int Gatherers(ResourceKind kind) { int n = 0; foreach (var e in Entities) if (e is Villager { Alive: true } v && v.GatheringKind == kind) n++; else if (kind == ResourceKind.Faith && e is Unit { Alive: true, IsPraying: true }) n++; return n; }
        public bool Has(BuildingKind kind) { foreach (var b in Buildings) if (b.Kind == kind) return true; return false; }
        public bool HasComplete(BuildingKind kind) { foreach (var b in Buildings) if (b.Kind == kind && b.Complete) return true; return false; }
        public UnitInfo Info(UnitKind k) => Civ[k];
        public int CountOf(UnitKind k) { int n = 0; foreach (var e in Entities) if (e is Unit { Alive: true } u && u.Kind == k) n++; else if (e is Building { Alive: true } b) foreach (var q in b.Queue) if (q == k) n++; return n; }
        /// <summary>The heart of the realm: the Hearth, or a landmark when the Hearth has fallen.</summary>
        public Building Home { get { if (Hearth && Hearth.Alive) return Hearth; foreach (var b in Buildings) if (b.Info.Landmark && b.Complete) return b; return null; } }

        // ---------- what improvements, landmarks, blessings and the civilization change ----------
        [Unsaved] readonly float[] stats = new float[System.Enum.GetValues(typeof(Stat)).Length]; readonly List<(Perk[] perks, float until)> blessings = new();
        public readonly HashSet<Upgrade> Upgrades = new();
        public float Of(Stat s) => stats[(int)s];
        public void Recount()
        {
            for (int i = 0; i < stats.Length; i++) stats[i] = Perk.Adds((Stat)i) ? 0 : 1;
            void Use(Perk[] perks) { foreach (var p in perks) if (Perk.Adds(p.Stat)) stats[(int)p.Stat] += p.Value; else stats[(int)p.Stat] *= p.Value; }
            if (Civ != null) Use(Civ.Perks); foreach (var u in Upgrades) Use(Balance.Upgrades[u].Perks); foreach (var b in Buildings) if (b.Complete) Use(b.Info.Perks); foreach (var (perks, _) in blessings) Use(perks); if (Civ != null) for (int i = 0; i < Patrons; i++) Use(Civ.Patrons[i].Perks);
        }
        public bool Blessed => blessings.Count > 0;
        public void Bless(Perk[] perks, float seconds) { blessings.Add((perks, game.Clock + seconds)); Recount(); }
        public void Learn(Upgrade u) { Upgrades.Add(u); Recount(); foreach (var b in Buildings) if (b.Kind == Balance.Upgrades[u].At) b.ShowBanner(); }

        public float Capacity(ResourceKind k) => Balance.Capacity(k) * Of(Stat.Carry);
        public float ToolRate(ResourceKind k) => WorkRate * k switch { ResourceKind.Wood => Of(Stat.Wood), ResourceKind.Stone or ResourceKind.Gold => Of(Stat.Stone), ResourceKind.Food => Of(Stat.Food), ResourceKind.Water => Of(Stat.Water), _ => 1 };
        public Cost CostOf(UnitKind k) { var i = Info(k); return i.Cost * (i.Class == UnitClass.Ship ? Of(Stat.ShipCost) : i.Class == UnitClass.Civilian ? 1 : Of(Stat.SoldierCost)); }
        public Cost CostOf(Upgrade u) => Balance.Upgrades[u].Cost * Of(Stat.ResearchCost);

        // ---------- the way to the next age ----------
        public Age NextAge => Age == Age.Dominion ? Age.Dominion : Age + 1;
        public IEnumerable<BuildingKind> LandmarksFor(Age age) => Civ.Landmarks.Where(k => Balance.Buildings[k].Age == age);
        public Building LandmarkInWork => Buildings.FirstOrDefault(b => b.Info.Landmark && !b.Complete);
        public void Reach(Age age)
        {
            if (age <= Age) return; Age = age; Recount(); foreach (var b in Buildings) b.ShowAge();
            game.AgeReached(this);
        }

        // ---------- meals ----------
        public float NextMeal { get; private set; } = Balance.MealSeconds;
        public static bool Eaten(ResourceKind k) => k is ResourceKind.Food or ResourceKind.Water;
        public float MealNeed(ResourceKind k) => k == ResourceKind.Food ? People * Balance.FoodPerMeal * Of(Stat.MealFood) : k == ResourceKind.Water ? People * Balance.WaterPerMeal * Of(Stat.MealWater) : 0;
        public int MealsLeft(ResourceKind k) { float need = MealNeed(k); return need > 0 ? Mathf.FloorToInt(Stock[k] / need + .001f) : 99; }

        public void Tick(float dt)
        {
            for (int i = 0; i < prices.Length; i++) prices[i] = Mathf.MoveTowards(prices[i], 1, dt / Balance.TradeRecovery); if (blessings.RemoveAll(b => b.until < game.Clock) > 0) Recount(); TickGrace(dt);
            if (People == 0) { NextMeal = Balance.MealSeconds; return; }
            if ((NextMeal -= dt) > 0) return;
            NextMeal += Balance.MealSeconds; Hungry = !Serve(ResourceKind.Food); Thirsty = !Serve(ResourceKind.Water);
            if (Hungry || Thirsty) game.Notify(this, $"Not enough {(Hungry && Thirsty ? "food and water" : Hungry ? "food" : "water")} at this meal. Everyone works at half speed until the next one.");
        }

        bool Serve(ResourceKind k)
        {
            float need = MealNeed(k), had = Mathf.Min(need, Stock[k]); bool enough = Stock.Consume(k, need);
            if (Home is { } home && had >= 1) game.Popup(this, home.transform.position + Vector3.up * (k == ResourceKind.Food ? 11 : 8.5f), $"-{Mathf.FloorToInt(had)}{Balance.Unit(k)}", k, false); return enough;
        }

        public Material TeamMaterial(Material source)
        {
            if (!teamMaterials.TryGetValue(source, out var m))
            {
                m = new Material(source) { name = $"{source.name} ({Name})" }; m.SetColor("_TeamColor", Color); m.SetFloat("_TeamAmount", 1); teamMaterials[source] = m;
            }
            return m;
        }
        /// <summary>The uncoloured material behind one of this player's team materials.</summary>
        public Material Plain(Material team) { foreach (var (plain, m) in teamMaterials) if (m == team) return plain; return team; }
    }
}
