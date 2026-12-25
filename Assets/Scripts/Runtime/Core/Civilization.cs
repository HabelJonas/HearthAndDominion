using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    public enum CivKind { Germans, Greeks }

    /// <summary>A people with its own look, troops, landmarks and blessings. A new civilization is a new entry here plus its models.</summary>
    public sealed class Civilization
    {
        public CivKind Kind; public string Name, Prefix, Motto, Drink; public string[] Strengths, Leaders; public Perk[] Perks; public BuildingKind[] Landmarks; public Blessing[] Blessings; public PatronInfo[] Patrons; public Dictionary<UnitKind, UnitInfo> Units; public Dictionary<BuildingKind, string> Names = new(), Texts = new();
        public UnitInfo this[UnitKind k] => Units[k];
        /// <summary>Champions join where they belong: knights on foot in the barracks, riders in the stable. Beasts answer to the temple.</summary>
        public IEnumerable<UnitKind> TrainsAt(BuildingKind k)
        {
            foreach (var u in Balance.Buildings[k].Trains) yield return u;
            if (k == (Units[UnitKind.Champion].Class == UnitClass.Cavalry ? BuildingKind.Stable : BuildingKind.Barracks)) yield return UnitKind.Champion; if (k == BuildingKind.Castle) yield return UnitKind.Champion; if (k == BuildingKind.Temple) yield return UnitKind.Beast;
        }
        public string NameOf(BuildingKind k) => Names.TryGetValue(k, out var n) ? n : Balance.Buildings[k].Name;
        public string TextOf(BuildingKind k) => Texts.TryGetValue(k, out var t) ? t : Balance.Buildings[k].Description;

        static UnitInfo Villager() => new() { Name = "Villager", Description = "Gathers resources, builds and repairs.", Class = UnitClass.Civilian, Cost = new(food: 30, water: 15), Seconds = 8, Health = 45, Attack = 3, Speed = 6.5f, Looks = 6 };
        static UnitInfo Hunter() => new() { Name = "Hunter", Description = "Hunts deer, boar and wolves with a bow and brings the meat home. Can defend against attackers.", Class = UnitClass.Civilian, Cost = new(20, 35, 10), Seconds = 10, Health = 55, Attack = 7, Interval = 1.7f, Range = 20, Speed = 7, Weapon = "Bow", BonusAgainst = UnitClass.Animal, Bonus = 2.4f };
        static UnitInfo Transport() => new() { Name = "Transport", Hold = 400, Description = "Carries up to 14 people across the sea, and goods in its hold.", Class = UnitClass.Ship, Cost = new(110), Seconds = 18, Health = 420, Speed = 18, Armor = 2, ArrowArmor = 4, Size = 8, Sight = 70, Age = Age.Settlement, People = 0, Cargo = 14, Legs = 0, Scale = .72f };
        static UnitInfo Warship() => new() { Name = "Warship", Hold = 120, Description = "Shoots at ships, troops and buildings near the shore. Carries 4 people.", Class = UnitClass.Ship, Cost = new(140, gold: 40), Seconds = 24, Health = 560, Attack = 22, Interval = 2, Range = 42, Speed = 17, Armor = 3, ArrowArmor = 5, Size = 9, Sight = 80, Age = Age.Settlement, People = 0, Cargo = 4, Legs = 0, Scale = .72f, Missile = "BallistaBolt" };
        static UnitInfo Hearthbearer() => new() { Name = "Hearthbearer", Hold = 1200, Description = "The ship that brought your people here. Carries up to 10 people, and has the largest hold.", Class = UnitClass.Ship, Health = 700, Speed = 19, Armor = 3, ArrowArmor = 5, Size = 13, Sight = Balance.ShipSight, People = 0, Cargo = 10, Legs = 0, Scale = Balance.ShipScale, Model = "Hearthbearer" };
        static UnitInfo Siege(string name, string text, Cost cost, float seconds, float health, float speed, int people, Age age, System.Action<UnitInfo> more) { var u = new UnitInfo { Name = name, Description = text, Class = UnitClass.Siege, Cost = cost, Seconds = seconds, Health = health, Speed = speed, Size = 4.2f, Age = age, People = people, Legs = 0, Scale = 1 }; more(u); return u; }
        /// <summary>The three who help while people pray: with the work, with wounds, and in war.</summary>
        static string Sign(string patron) => "icon-" + patron.ToLowerInvariant().Replace(" ", "");
        static PatronInfo[] Helpers(string work, string wounds, string war) => new[]
        {
            new PatronInfo { Name = work, Text = "All work goes 12% faster.", Icon = Sign(work), Perks = new[] { new Perk(Stat.Work, 1.12f) } }, new PatronInfo { Name = wounds, Text = "Your people heal by themselves, wherever they are.", Icon = Sign(wounds), Perks = new[] { new Perk(Stat.Mending, .8f) } },
            new PatronInfo { Name = war, Text = "All troops hit 15% harder and have 1 more armor.", Icon = Sign(war), Perks = new[] { new Perk(Stat.Attack, 1.15f), new Perk(Stat.Armor, 1) } }
        };
        static Civilization Finish(Civilization c) { foreach (var (kind, u) in c.Units) u.Model ??= c.Prefix + kind; return c; }

        public static readonly Civilization Germans = Finish(new()
        {
            Kind = CivKind.Germans, Name = "Germans", Prefix = "German", Motto = "Iron, stone and faith", Drink = "ale", Leaders = new[] { "Count Ulrich", "Duchess Adelheid", "Duke Konrad", "Lady Irmgard" },
            Strengths = new[] { "Foot soldiers get 1 more armor", "Stone and gold are mined 20% faster", "Buildings hold out 15% longer", "Order Knights and the Lindworm" },
            Perks = new[] { new Perk(Stat.InfantryArmor, 1), new Perk(Stat.Stone, 1.2f), new Perk(Stat.BuildingHealth, 1.15f) },
            Landmarks = new[] { BuildingKind.Palatinate, BuildingKind.Corvey, BuildingKind.Marksburg, BuildingKind.Kontor, BuildingKind.Armoury, BuildingKind.CologneCathedral, BuildingKind.AachenCathedral, BuildingKind.SwanCastle },
            Patrons = Helpers("Saint Joseph", "Saint Elizabeth", "Saint Michael"), Blessings = new[] { Blessing.Harvest, Blessing.Healing, Blessing.Wrath, Blessing.MartinsSummer }, Names = { [BuildingKind.Temple] = "Church", [BuildingKind.FireTower] = "Pitch Tower", [BuildingKind.Castle] = "Burg" },
            Units = new()
            {
                [UnitKind.Villager] = Villager(), [UnitKind.Hunter] = Hunter(),
                [UnitKind.Monk] = new() { Name = "Monk", Description = "Heals your people, wins over enemies, carries relics and prays for faith.", Class = UnitClass.Civilian, Cost = new(food: 40, gold: 45), Seconds = 18, Health = 50, Speed = 6, Age = Age.Settlement, Legs = 0, Weapon = "Crozier" },
                [UnitKind.Spearman] = new() { Name = "Spearman", Description = "Sturdy and cheap. Does heavy damage to riders.", Class = UnitClass.Infantry, Cost = new(25, 50), Seconds = 12, Health = 95, Attack = 10, Interval = 1.4f, Range = 2.6f, Speed = 6.1f, Armor = 1, BonusAgainst = UnitClass.Cavalry, Bonus = 2.6f, Age = Age.Settlement, Weapon = "Spear" },
                [UnitKind.Archer] = new() { Name = "Crossbowman", Description = "Slow but strong shots, good against foot soldiers.", Class = UnitClass.Ranged, Cost = new(45, 35), Seconds = 15, Health = 65, Attack = 14, Interval = 2.4f, Range = 23, BonusAgainst = UnitClass.Infantry, Bonus = 2.2f, Age = Age.Settlement, Weapon = "Crossbow" },
                [UnitKind.Rider] = new() { Name = "Knight", Description = "Armored rider with a lance. Runs down archers.", Class = UnitClass.Cavalry, Cost = new(food: 85, gold: 45), Seconds = 20, Health = 150, Attack = 13, Range = 3, Speed = 11, Armor = 2, ArrowArmor = 2, Size = 1.9f, BonusAgainst = UnitClass.Ranged, Bonus = 1.7f, Age = Age.Stronghold, Legs = 4, Weapon = "Lance" },
                [UnitKind.Champion] = new() { Name = "Order Knight", Description = "Only for Germans. Slow, in full plate, with a two-handed sword that hits several enemies.", Class = UnitClass.Infantry, Cost = new(food: 80, gold: 85), Seconds = 24, Health = 210, Attack = 21, Interval = 1.8f, Range = 2.4f, Speed = 5.4f, Armor = 5, ArrowArmor = 4, Splash = 2.6f, Age = Age.Kingdom, Weapon = "Greatsword", Scale = 1.55f, BonusAgainst = UnitClass.Infantry, Bonus = 1.2f },
                [UnitKind.Beast] = new() { Name = "Lindworm", Description = "Only for Germans. A dragon of the old sagas, called with faith. Its breath burns everyone in front.", Class = UnitClass.Myth, Cost = new(food: 150, faith: 120), Seconds = 36, Health = 520, Attack = 34, Interval = 2.2f, Range = 5, Speed = 7, Armor = 4, ArrowArmor = 5, Size = 3, Splash = 4.5f, People = 4, Limit = 3, Age = Age.Kingdom, Legs = 0, Scale = 1.7f, BonusAgainst = UnitClass.Building, Bonus = 2 },
                [UnitKind.Transport] = Transport().Named("Cog"), [UnitKind.Warship] = Warship().Named("War Cog"), [UnitKind.Hearthbearer] = Hearthbearer(),
                [UnitKind.Ram] = Siege("Battering Ram", "Breaks gates and walls. Arrows hardly hurt it, swords do. It cannot fight people.", new(130, gold: 20), 24, 520, 4.4f, 3, Age.Stronghold, u => { u.Attack = 42; u.BonusAgainst = UnitClass.Building; u.Bonus = 3.8f; u.Interval = 2.4f; u.Windup = .55f; u.Range = 4.4f; u.Breaks = true; u.ArrowArmor = 14; u.Armor = 1; }),
                [UnitKind.Ballista] = Siege("Springald", "A crossbow on wheels. Its bolts hurt armored troops and break other siege weapons.", new(110, gold: 60), 26, 140, 4.7f, 2, Age.Stronghold, u => { u.Attack = 46; u.Interval = 3.4f; u.Windup = .2f; u.Range = 36; u.Near = 4; u.BonusAgainst = UnitClass.Siege; u.Bonus = 2; u.Missile = "BallistaBolt"; u.ArrowArmor = 5; }),
                [UnitKind.Catapult] = Siege("Trebuchet", "Throws heavy stones further than any tower can shoot. Slow, and helpless when someone comes close.", new(180, stone: 60, gold: 120), 36, 170, 3.7f, 4, Age.Kingdom, u => { u.Attack = 62; u.BonusAgainst = UnitClass.Building; u.Bonus = 3.2f; u.Interval = 6.2f; u.Windup = .78f; u.Range = 62; u.Near = 15; u.Splash = 5; u.Missile = "Boulder"; u.ArrowArmor = 5; u.Sight = 46; }),
                [UnitKind.SiegeTower] = Siege("Belfry", "A tower on wheels. Right click an enemy wall: it lets down its bridge, and your troops climb over.", new(220, gold: 60), 34, 950, 4, 3, Age.Kingdom, u => { u.Docks = true; u.ArrowArmor = 14; u.Armor = 1; }),
            }
        });

        public static readonly Civilization Greeks = Finish(new()
        {
            Kind = CivKind.Greeks, Name = "Greeks", Prefix = "Greek", Motto = "Sea, marble and gods", Drink = "wine", Leaders = new[] { "Archon Leon", "Queen Thaleia", "King Nikias", "Lady Melitta" },
            Strengths = new[] { "Ships cost 20% less and sail 15% faster", "Villagers build 30% faster", "30% more faith", "Companion Cavalry and the Minotaur" },
            Perks = new[] { new Perk(Stat.ShipCost, .8f), new Perk(Stat.ShipSpeed, 1.15f), new Perk(Stat.Build, 1.3f), new Perk(Stat.Faith, 1.3f) },
            Landmarks = new[] { BuildingKind.Agora, BuildingKind.Delphi, BuildingKind.LionGate, BuildingKind.Pharos, BuildingKind.Theatre, BuildingKind.Parthenon, BuildingKind.Colossus, BuildingKind.ZeusOlympia },
            Patrons = Helpers("Athena", "Asclepius", "Ares"), Blessings = new[] { Blessing.Gift, Blessing.Thunder, Blessing.Storm, Blessing.Persephone }, Names = { [BuildingKind.FireTower] = "Greek Fire Tower", [BuildingKind.Castle] = "Akropolis", [BuildingKind.Gate] = "Propylon", [BuildingKind.Brewery] = "Winery", [BuildingKind.Tavern] = "Wine House" },
            Texts = { [BuildingKind.Brewery] = "Up to 3 villagers tread the grapes of the garden and make wine, mixed with water. It lifts the mood of all who live close to a wine house.", [BuildingKind.Tavern] = "Serves wine to everyone who lives in the houses around it. Without a wine house nobody gets any." },
            Units = new()
            {
                [UnitKind.Villager] = Villager(), [UnitKind.Hunter] = Hunter(),
                [UnitKind.Monk] = new() { Name = "Priest", Description = "Heals your people, wins over enemies, carries relics and prays for faith.", Class = UnitClass.Civilian, Cost = new(food: 40, gold: 45), Seconds = 18, Health = 50, Speed = 6.3f, Age = Age.Settlement, Legs = 0, Weapon = "Thyrsos" },
                [UnitKind.Spearman] = new() { Name = "Hoplite", Description = "Bronze and a big shield. Every hoplite beside him makes him harder to hurt. Heavy damage to riders.", Class = UnitClass.Infantry, Cost = new(20, 60), Seconds = 13, Health = 105, Attack = 9, Interval = 1.4f, Range = 2.6f, Speed = 6, Armor = 1, BonusAgainst = UnitClass.Cavalry, Bonus = 2.6f, Age = Age.Settlement, Weapon = "Dory" },
                [UnitKind.Archer] = new() { Name = "Toxotes", Description = "Quick archer with a long reach, good against foot soldiers.", Class = UnitClass.Ranged, Cost = new(40, 35), Seconds = 14, Health = 58, Attack = 9, Interval = 1.6f, Range = 26, Speed = 7, BonusAgainst = UnitClass.Infantry, Bonus = 2.2f, Age = Age.Settlement, Weapon = "Bow" },
                [UnitKind.Rider] = new() { Name = "Hippeus", Description = "Light and very fast rider. Runs down archers and villagers.", Class = UnitClass.Cavalry, Cost = new(food: 75, gold: 35), Seconds = 17, Health = 120, Attack = 11, Interval = 1.3f, Range = 2.8f, Speed = 13, Armor = 1, ArrowArmor = 2, Size = 1.9f, BonusAgainst = UnitClass.Ranged, Bonus = 1.7f, Age = Age.Stronghold, Legs = 4, Weapon = "Dory" },
                [UnitKind.Champion] = new() { Name = "Companion Cavalry", Description = "Only for Greeks. Rides with a long lance, and the first hit of a charge does three times the damage.", Class = UnitClass.Cavalry, Cost = new(food: 100, gold: 80), Seconds = 25, Health = 180, Attack = 16, Range = 3.6f, Speed = 12.5f, Armor = 3, ArrowArmor = 3, Size = 1.9f, Charge = 3, Age = Age.Kingdom, Legs = 4, Weapon = "Xyston", BonusAgainst = UnitClass.Ranged, Bonus = 1.4f },
                [UnitKind.Beast] = new() { Name = "Minotaur", Description = "Only for Greeks. Half bull, half man, called with faith. His axe sweeps through whole ranks.", Class = UnitClass.Myth, Cost = new(food: 150, faith: 120), Seconds = 36, Health = 440, Attack = 38, Interval = 1.9f, Range = 3.4f, Speed = 8.2f, Armor = 3, ArrowArmor = 3, Size = 2.2f, Splash = 3.6f, People = 4, Limit = 3, Age = Age.Kingdom, Weapon = "Labrys", Scale = 1.72f, BonusAgainst = UnitClass.Building, Bonus = 2 },
                [UnitKind.Transport] = Transport().Named("Merchant Galley"), [UnitKind.Warship] = Warship().Named("Trireme"), [UnitKind.Hearthbearer] = Hearthbearer(),
                [UnitKind.Ram] = Siege("Ram Tortoise", "Breaks gates and walls. Arrows hardly hurt it, swords do. It cannot fight people.", new(130, gold: 20), 24, 520, 4.4f, 3, Age.Stronghold, u => { u.Attack = 42; u.BonusAgainst = UnitClass.Building; u.Bonus = 3.8f; u.Interval = 2.4f; u.Windup = .55f; u.Range = 4.4f; u.Breaks = true; u.ArrowArmor = 14; u.Armor = 1; }),
                [UnitKind.Ballista] = Siege("Oxybeles", "A crossbow on wheels. Its bolts hurt armored troops and break other siege weapons.", new(110, gold: 60), 26, 140, 4.7f, 2, Age.Stronghold, u => { u.Attack = 46; u.Interval = 3.4f; u.Windup = .2f; u.Range = 39; u.Near = 4; u.BonusAgainst = UnitClass.Siege; u.Bonus = 2; u.Missile = "BallistaBolt"; u.ArrowArmor = 5; }),
                [UnitKind.Catapult] = Siege("Lithobolos", "Throws stones further than any tower can shoot. Helpless when someone comes close.", new(180, stone: 60, gold: 120), 36, 170, 3.7f, 4, Age.Kingdom, u => { u.Attack = 54; u.BonusAgainst = UnitClass.Building; u.Bonus = 3.2f; u.Interval = 6.2f; u.Windup = .3f; u.Range = 60; u.Near = 15; u.Splash = 5; u.Missile = "Boulder"; u.ArrowArmor = 5; u.Sight = 46; }),
                [UnitKind.SiegeTower] = Siege("Helepolis", "The taker of cities, a tower on wheels. Right click an enemy wall: it lets down its bridge, and your troops climb over.", new(220, gold: 60), 34, 950, 4, 3, Age.Kingdom, u => { u.Docks = true; u.ArrowArmor = 14; u.Armor = 1; }),
            }
        });
        public static readonly Civilization[] All = { Germans, Greeks };
        public static Civilization Of(CivKind k) => All[(int)k];
    }

    static class UnitInfoNames { public static UnitInfo Named(this UnitInfo u, string name) { u.Name = name; return u; } }
}
