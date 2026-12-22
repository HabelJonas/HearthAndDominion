using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    public enum CivKind { Germans, Greeks }

    /// <summary>A people with its own look, troops, landmarks and blessings. A new civilization is a new entry here plus its models.</summary>
    public sealed class Civilization
    {
        public CivKind Kind; public string Name, Prefix, Motto; public string[] Strengths; public Perk[] Perks; public BuildingKind[] Landmarks; public Blessing[] Blessings; public Dictionary<UnitKind, UnitInfo> Units; public Dictionary<BuildingKind, string> Names = new();
        public UnitInfo this[UnitKind k] => Units[k];
        /// <summary>Champions join where they belong: knights on foot in the barracks, riders in the stable. Beasts answer to the temple.</summary>
        public IEnumerable<UnitKind> TrainsAt(BuildingKind k)
        {
            foreach (var u in Balance.Buildings[k].Trains) yield return u;
            if (k == (Units[UnitKind.Champion].Class == UnitClass.Cavalry ? BuildingKind.Stable : BuildingKind.Barracks)) yield return UnitKind.Champion; if (k == BuildingKind.Temple) yield return UnitKind.Beast;
        }
        public string NameOf(BuildingKind k) => Names.TryGetValue(k, out var n) ? n : Balance.Buildings[k].Name;

        static UnitInfo Villager() => new() { Name = "Villager", Description = "Gathers resources, builds and repairs.", Class = UnitClass.Civilian, Cost = new(food: 30, water: 15), Seconds = 8, Health = 45, Attack = 3, Speed = 6.5f };
        static UnitInfo Hunter() => new() { Name = "Hunter", Description = "Hunts deer, boar and wolves with a bow and brings the meat home. Can defend against attackers.", Class = UnitClass.Civilian, Cost = new(20, 35, 10), Seconds = 10, Health = 55, Attack = 7, Interval = 1.7f, Range = 20, Speed = 7, Weapon = "Bow", BonusAgainst = UnitClass.Animal, Bonus = 2.4f };
        static UnitInfo Transport() => new() { Name = "Transport", Hold = 400, Description = "Carries up to 14 people across the sea, and goods in its hold.", Class = UnitClass.Ship, Cost = new(110), Seconds = 18, Health = 420, Speed = 18, Armor = 2, ArrowArmor = 4, Size = 8, Sight = 70, Age = Age.Settlement, People = 0, Cargo = 14, Legs = 0, Scale = .72f };
        static UnitInfo Warship() => new() { Name = "Warship", Hold = 120, Description = "Shoots at ships, troops and buildings near the shore. Carries 4 people.", Class = UnitClass.Ship, Cost = new(140, gold: 40), Seconds = 24, Health = 560, Attack = 22, Interval = 2, Range = 42, Speed = 17, Armor = 3, ArrowArmor = 5, Size = 9, Sight = 80, Age = Age.Settlement, People = 0, Cargo = 4, Legs = 0, Scale = .72f, Missile = "BallistaBolt" };
        static UnitInfo Hearthbearer() => new() { Name = "Hearthbearer", Hold = 1200, Description = "The ship that brought your people here. Carries up to 10 people, and has the largest hold.", Class = UnitClass.Ship, Health = 700, Speed = 19, Armor = 3, ArrowArmor = 5, Size = 13, Sight = Balance.ShipSight, People = 0, Cargo = 10, Legs = 0, Scale = Balance.ShipScale, Model = "Hearthbearer" };
        static Civilization Finish(Civilization c) { foreach (var (kind, u) in c.Units) u.Model ??= c.Prefix + kind; return c; }

        public static readonly Civilization Germans = Finish(new()
        {
            Kind = CivKind.Germans, Name = "Germans", Prefix = "German", Motto = "Iron, stone and faith",
            Strengths = new[] { "Foot soldiers get 1 more armor", "Stone and gold are mined 20% faster", "Buildings hold out 15% longer", "Order Knights and the Lindworm" },
            Perks = new[] { new Perk(Stat.InfantryArmor, 1), new Perk(Stat.Stone, 1.2f), new Perk(Stat.BuildingHealth, 1.15f) },
            Landmarks = new[] { BuildingKind.Palatinate, BuildingKind.Corvey, BuildingKind.Marksburg, BuildingKind.Kontor, BuildingKind.Armoury, BuildingKind.CologneCathedral, BuildingKind.AachenCathedral, BuildingKind.SwanCastle },
            Blessings = new[] { Blessing.Harvest, Blessing.Healing, Blessing.Wrath }, Names = { [BuildingKind.Temple] = "Church" },
            Units = new()
            {
                [UnitKind.Villager] = Villager(), [UnitKind.Hunter] = Hunter(),
                [UnitKind.Monk] = new() { Name = "Monk", Description = "Heals your people, wins over enemies, carries relics and prays for faith.", Class = UnitClass.Civilian, Cost = new(food: 40, gold: 45), Seconds = 18, Health = 50, Speed = 6, Age = Age.Settlement, Legs = 0, Weapon = "Crozier" },
                [UnitKind.Spearman] = new() { Name = "Spearman", Description = "Sturdy and cheap. Does heavy damage to riders.", Class = UnitClass.Infantry, Cost = new(25, 50), Seconds = 12, Health = 95, Attack = 10, Interval = 1.4f, Range = 2.6f, Speed = 6.1f, Armor = 1, BonusAgainst = UnitClass.Cavalry, Bonus = 2.6f, Age = Age.Settlement, Weapon = "Spear" },
                [UnitKind.Archer] = new() { Name = "Crossbowman", Description = "Slow but strong shots, good against foot soldiers.", Class = UnitClass.Ranged, Cost = new(45, 35), Seconds = 15, Health = 65, Attack = 14, Interval = 2.4f, Range = 23, BonusAgainst = UnitClass.Infantry, Bonus = 2.2f, Age = Age.Settlement, Weapon = "Crossbow" },
                [UnitKind.Rider] = new() { Name = "Knight", Description = "Armored rider with a lance. Runs down archers.", Class = UnitClass.Cavalry, Cost = new(food: 85, gold: 45), Seconds = 20, Health = 150, Attack = 13, Range = 3, Speed = 11, Armor = 2, ArrowArmor = 2, Size = 1.9f, BonusAgainst = UnitClass.Ranged, Bonus = 1.7f, Age = Age.Stronghold, Legs = 4, Weapon = "Lance" },
                [UnitKind.Champion] = new() { Name = "Order Knight", Description = "Only for Germans. Slow, in full plate, with a two-handed sword that hits several enemies.", Class = UnitClass.Infantry, Cost = new(food: 80, gold: 85), Seconds = 24, Health = 210, Attack = 21, Interval = 1.8f, Range = 2.4f, Speed = 5.4f, Armor = 5, ArrowArmor = 4, Splash = 2.6f, Age = Age.Kingdom, Weapon = "Greatsword", Scale = 1.45f, BonusAgainst = UnitClass.Infantry, Bonus = 1.2f },
                [UnitKind.Beast] = new() { Name = "Lindworm", Description = "Only for Germans. A dragon of the old sagas, called with faith. Its breath burns everyone in front.", Class = UnitClass.Myth, Cost = new(food: 150, faith: 120), Seconds = 36, Health = 520, Attack = 34, Interval = 2.2f, Range = 5, Speed = 7, Armor = 4, ArrowArmor = 5, Size = 3, Splash = 4.5f, People = 4, Limit = 3, Age = Age.Kingdom, Legs = 0, Scale = 1.7f, BonusAgainst = UnitClass.Building, Bonus = 2 },
                [UnitKind.Transport] = Transport().Named("Cog"), [UnitKind.Warship] = Warship().Named("War Cog"), [UnitKind.Hearthbearer] = Hearthbearer(),
            }
        });

        public static readonly Civilization Greeks = Finish(new()
        {
            Kind = CivKind.Greeks, Name = "Greeks", Prefix = "Greek", Motto = "Sea, marble and gods",
            Strengths = new[] { "Ships cost 20% less and sail 15% faster", "Villagers build 30% faster", "30% more faith", "Companion Cavalry and the Minotaur" },
            Perks = new[] { new Perk(Stat.ShipCost, .8f), new Perk(Stat.ShipSpeed, 1.15f), new Perk(Stat.Build, 1.3f), new Perk(Stat.Faith, 1.3f) },
            Landmarks = new[] { BuildingKind.Agora, BuildingKind.Delphi, BuildingKind.LionGate, BuildingKind.Pharos, BuildingKind.Theatre, BuildingKind.Parthenon, BuildingKind.Colossus, BuildingKind.ZeusOlympia },
            Blessings = new[] { Blessing.Gift, Blessing.Thunder, Blessing.Storm },
            Units = new()
            {
                [UnitKind.Villager] = Villager(), [UnitKind.Hunter] = Hunter(),
                [UnitKind.Monk] = new() { Name = "Priest", Description = "Heals your people, wins over enemies, carries relics and prays for faith.", Class = UnitClass.Civilian, Cost = new(food: 40, gold: 45), Seconds = 18, Health = 50, Speed = 6.3f, Age = Age.Settlement, Legs = 0, Weapon = "Thyrsos" },
                [UnitKind.Spearman] = new() { Name = "Hoplite", Description = "Bronze and a big shield. Every hoplite beside him makes him harder to hurt. Heavy damage to riders.", Class = UnitClass.Infantry, Cost = new(20, 60), Seconds = 13, Health = 105, Attack = 9, Interval = 1.4f, Range = 2.6f, Speed = 6, Armor = 1, BonusAgainst = UnitClass.Cavalry, Bonus = 2.6f, Age = Age.Settlement, Weapon = "Dory" },
                [UnitKind.Archer] = new() { Name = "Toxotes", Description = "Quick archer with a long reach, good against foot soldiers.", Class = UnitClass.Ranged, Cost = new(40, 35), Seconds = 14, Health = 58, Attack = 9, Interval = 1.6f, Range = 26, Speed = 7, BonusAgainst = UnitClass.Infantry, Bonus = 2.2f, Age = Age.Settlement, Weapon = "Bow" },
                [UnitKind.Rider] = new() { Name = "Hippeus", Description = "Light and very fast rider. Runs down archers and villagers.", Class = UnitClass.Cavalry, Cost = new(food: 75, gold: 35), Seconds = 17, Health = 120, Attack = 11, Interval = 1.3f, Range = 2.8f, Speed = 13, Armor = 1, ArrowArmor = 2, Size = 1.9f, BonusAgainst = UnitClass.Ranged, Bonus = 1.7f, Age = Age.Stronghold, Legs = 4, Weapon = "Spear" },
                [UnitKind.Champion] = new() { Name = "Companion Cavalry", Description = "Only for Greeks. Rides with a long lance, and the first hit of a charge does three times the damage.", Class = UnitClass.Cavalry, Cost = new(food: 100, gold: 80), Seconds = 25, Health = 180, Attack = 16, Range = 3.6f, Speed = 12.5f, Armor = 3, ArrowArmor = 3, Size = 1.9f, Charge = 3, Age = Age.Kingdom, Legs = 4, Weapon = "Xyston", BonusAgainst = UnitClass.Ranged, Bonus = 1.4f },
                [UnitKind.Beast] = new() { Name = "Minotaur", Description = "Only for Greeks. Half bull, half man, called with faith. His axe sweeps through whole ranks.", Class = UnitClass.Myth, Cost = new(food: 150, faith: 120), Seconds = 36, Health = 440, Attack = 38, Interval = 1.9f, Range = 3.4f, Speed = 8.2f, Armor = 3, ArrowArmor = 3, Size = 2.2f, Splash = 3.6f, People = 4, Limit = 3, Age = Age.Kingdom, Weapon = "Labrys", Scale = 1.8f, BonusAgainst = UnitClass.Building, Bonus = 2 },
                [UnitKind.Transport] = Transport().Named("Merchant Galley"), [UnitKind.Warship] = Warship().Named("Trireme"), [UnitKind.Hearthbearer] = Hearthbearer(),
            }
        });
        public static readonly Civilization[] All = { Germans, Greeks };
        public static Civilization Of(CivKind k) => All[(int)k];
    }

    static class UnitInfoNames { public static UnitInfo Named(this UnitInfo u, string name) { u.Name = name; return u; } }
}
