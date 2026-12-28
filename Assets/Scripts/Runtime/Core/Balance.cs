using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Bread, drink and cloth are goods: they are made in a workshop, and nothing is paid with them. People simply feel better with them.</summary>
    public enum ResourceKind { Wood, Food, Water, Stone, Gold, Faith, Bread, Drink, Cloth }
    public enum Age { Landfall, Settlement, Stronghold, Kingdom, Dominion }
    public enum BuildingKind
    {
        Hearth, House, Well, Storehouse, FisherHut, ForesterLodge, HunterLodge, Workshop, Lookout, Farm, Barracks, ArcheryRange, Dock, Smithy, Stable, Temple,
        Palatinate, Corvey, Marksburg, Kontor, Armoury, CologneCathedral, AachenCathedral, SwanCastle, Agora, Delphi, LionGate, Pharos, Theatre, Parthenon, Colossus, ZeusOlympia,
        Palisade, PalisadeGate, Wall, Gate, ArrowTower, BallistaTower, CatapultTower, FireTower, SiegeWorkshop, Castle,
        Bakery, Brewery, Weaver, Tavern
    }
    public enum UnitKind { Villager, Hunter, Monk, Spearman, Archer, Rider, Champion, Beast, Transport, Warship, Hearthbearer, Ram, Ballista, Catapult, SiegeTower }
    public enum UnitClass { Civilian, Infantry, Ranged, Cavalry, Myth, Ship, Building, Animal, Siege }
    /// <summary>What a building is in a line of defence. Pieces stand side by side, gates let their own people through, towers stand on the joints.</summary>
    public enum WallPart { None, Piece, Gate, Tower }
    public enum Upgrade
    {
        Boots, TownWatch, GreatFire, FamilyRooms, Cellars, DeepShaft, Cisterns, Baskets, Handcarts, Nets, Nursery, HuntingBows, GameKeeping, Axes, Picks, Masonry, SteelTools, Spyglass, ArrowSlits, Plough, CropRotation,
        ShieldWall, Drill, Fletching, FireArrows, Breeding, Stirrups, Blades1, Blades2, Blades3, Armor1, Armor2, Armor3, Devotion, Herbs, Sermons, StrongHulls, BigSails,
        ThickWalls, Battlements, SiegeCraft, Winches, FireBrigade, TiledStoves,
        StoneOvens, GreatVats, BroadLooms, Minstrels
    }
    public enum Blessing { Harvest, Healing, Wrath, Gift, Thunder, Storm, MartinsSummer, Persephone }

    /// <summary>What improvements, landmarks and civilizations change. Most of them multiply, those from InfantryArmor to WallRange add up, and so do Mending, the health that everyone regains in a second, Mild, which keeps the winter away, TavernArea and Cheer, which lifts the mood.</summary>
    public enum Stat
    {
        Work, Wood, Stone, Food, Water, Farm, Fish, Hunt, Carry, Walk, Build, Training, Recruiting, SoldierCost, ResearchCost, ShipSpeed, ShipCost, ShipHealth, InfantryHealth, RiderHealth, RiderSpeed, SoldierHealth, Attack, BuildingHealth, LookoutSight, MealFood, MealWater, Faith, Healing, Converting, Planting, Breeding, ArcherSiege,
        InfantryArmor, Armor, ArcherRange, ArcherAttack, HuntRange, HouseRoom, HearthArrows, LookoutArrows, WellArea, WallRange,
        WallHealth, SiegePower, TowerSpeed, Kindling, FireRuns,
        Mending, MealWood, Mild,
        Baking, Brewing, Weaving, TavernArea, Cheer
    }
    public readonly struct Perk { public readonly Stat Stat; public readonly float Value; public Perk(Stat stat, float value) { Stat = stat; Value = value; } public static bool Adds(Stat s) => s is >= Stat.InfantryArmor and <= Stat.WallRange or Stat.Mending or Stat.Mild or Stat.TavernArea or Stat.Cheer; }

    public readonly struct Cost
    {
        public readonly float Wood, Food, Water, Stone, Gold, Faith;
        public Cost(float wood = 0, float food = 0, float water = 0, float stone = 0, float gold = 0, float faith = 0) { Wood = wood; Food = food; Water = water; Stone = stone; Gold = gold; Faith = faith; }
        public float this[ResourceKind k] => k switch { ResourceKind.Wood => Wood, ResourceKind.Food => Food, ResourceKind.Water => Water, ResourceKind.Stone => Stone, ResourceKind.Gold => Gold, ResourceKind.Faith => Faith, _ => 0 };
        public static Cost operator *(Cost c, float f) => new(Mathf.Round(c.Wood * f), Mathf.Round(c.Food * f), Mathf.Round(c.Water * f), Mathf.Round(c.Stone * f), Mathf.Round(c.Gold * f), c.Faith);
    }

    public sealed class BuildingInfo
    {
        public string Name, Description, Model; public Cost Cost; public float Seconds, Radius, Sight = 32, Health = 600; /// <summary>How many squares it covers, across and deep. Foot: half of what nobody can walk through, in metres; mostly that is all of it.</summary>
        public Vector2Int Plot; public Vector2 Foot; /// <summary>How deep the open yard in front of the house is, where people work.</summary>
        public float Yard; public int Housing, People, Arrows; public Age Age;
        public ResourceKind[] Stores = System.Array.Empty<ResourceKind>(); public UnitKind[] Trains = System.Array.Empty<UnitKind>(); public Perk[] Perks = System.Array.Empty<Perk>();
        public bool Landmark, Prayers, Merchants; /// <summary>What is made here, and how far around it brings drinks to the houses.</summary>
        public ResourceKind? Makes; public float Serves; public float HealRadius, FaithPerSecond, GoldPerSecond, Armor = Balance.BuildingArmor, ArrowArmor = Balance.BuildingArrowArmor;
        /// <summary>Walk: how high people stand on top, 0 when nobody can. Arm: the weapon on the platform of a tower.</summary>
        public WallPart Part; public float Walk; public TowerArm Arm; public bool Stone;
        /// <summary>Pieces and gates close the way, towers alone do not.</summary>
        public bool Closes => Part is WallPart.Piece or WallPart.Gate;
    }
    /// <summary>A weapon that stands on a tower and turns towards its target.</summary>
    public sealed class TowerArm { public string Model, Missile, Text; public float Attack, Seconds, Range, Near, Splash, German, Greek; public UnitClass BonusAgainst = UnitClass.Building; public float Bonus = 1; }

    public sealed class UnitInfo
    {
        public string Name, Description, Model; public UnitClass Class; public Cost Cost; /// <summary>Near: closer than this it cannot shoot. Windup: seconds from the first movement to the hit.</summary>
        public float Near, Windup;
        /// <summary>Breaks: only for walls and buildings. Docks: brings your people over a wall.</summary>
        public bool Breaks, Docks;
        public float Seconds, Health, Attack, Interval = 1.5f, Range = 1.8f, Speed = 6.5f, Armor, ArrowArmor, Size = 1.3f, Sight = 34, Bonus = 1, Splash, Charge = 1; public UnitClass BonusAgainst = UnitClass.Building; public Age Age; public int People = 1, Limit, Cargo, Hold;
        // looks: how many legs, how large, and what is in the hand
        public string Weapon, Missile = "Arrow"; /// <summary>So many different people do this work. The first model has the plain name, the others a number behind it.</summary>
        public int Looks = 1; public int Legs = 2; public float Scale = 1.5f;
        public bool Shoots => Range > 6;
    }

    public sealed class UpgradeInfo { public string Name, Description, Icon; public Cost Cost; public float Seconds = 25; public Age Age; public BuildingKind At; public Upgrade? After; public Perk[] Perks; }
    /// <summary>What merchants buy (for gold) and sell.</summary>
    public sealed class TradeInfo { public string Name; public ResourceKind Kind; public float Amount, Gold; public bool Sell; }
    public sealed class BlessingInfo { public string Name, Description, Icon; public float Faith, Radius, Seconds; /// <summary>Winter: keeps the winter away for a while, so it can only be asked for in winter.</summary>
        public bool Aimed, Winter; public Perk[] Perks = System.Array.Empty<Perk>(); }

    /// <summary>Somebody in heaven who helps a people for as long as enough of them pray.</summary>
    public sealed class PatronInfo { public string Name, Text, Icon; public Perk[] Perks; }

    /// <summary>Every number that decides pace and difficulty lives here.</summary>
    public static class Balance
    {
        public static readonly ResourceKind[] Resources = { ResourceKind.Wood, ResourceKind.Food, ResourceKind.Water, ResourceKind.Stone, ResourceKind.Gold, ResourceKind.Faith };
        public static readonly ResourceKind[] Gathered = { ResourceKind.Wood, ResourceKind.Food, ResourceKind.Water, ResourceKind.Stone, ResourceKind.Gold };
        /// <summary>Made in workshops, one more with each of the middle ages.</summary>
        public static readonly ResourceKind[] Goods = { ResourceKind.Bread, ResourceKind.Drink, ResourceKind.Cloth };
        static readonly ResourceKind[] Everything = Gathered.Concat(Goods).ToArray(), DrinkOnly = { ResourceKind.Drink }, FoodOnly = { ResourceKind.Food }, WoodOnly = { ResourceKind.Wood };
        public static readonly Cost ShipSupplies = new(320, 260, 240, 120, 40);

        public const float ShipSight = 105, ShipScale = .6f, FoundingRange = 40, PathSpeed = 1.15f;
        public const int MaxQueue = 5, MaxPeople = 100, MaxShips = 12;
        // every meal, each person eats 1 food and drinks 2 litres of water
        public const float MealSeconds = 30, FoodPerMeal = 1, WaterPerMeal = 2, NeedyWorkRate = .5f;
        public static float Capacity(ResourceKind k) => k == ResourceKind.Water ? 20 : 10; // two buckets
        /// <summary>Full loads from a source that never runs out before the next order of the queue starts.</summary>
        public const int QueueRounds = 3;
        public const float FlotsamSeconds = 45; public const int FlotsamCount = 11;
        public const float AgeWorkRate = 1.12f; // every age makes all work a little faster

        public static float GatherRate(ResourceKind k) => k switch { ResourceKind.Wood => .9f, ResourceKind.Food => .85f, ResourceKind.Water => 2.5f, ResourceKind.Gold => .65f, _ => .75f };
        public const float FarmRate = .8f, FishRate = .8f, MeatRate = 1.7f;
        public const float HerdSeconds = 50, DeerMeat = 90, BoarMeat = 170, WolfMeat = 40;

        // goods: what one person takes at every meal, what one worker makes in a second, and what it is made from. A workshop always leaves enough in the store for the next two meals
        public static float PerMeal(ResourceKind good) => good switch { ResourceKind.Bread or ResourceKind.Drink => .5f, _ => .2f };
        public static float MakingRate(ResourceKind good) => good switch { ResourceKind.Bread => .55f, ResourceKind.Drink => .42f, _ => .22f };
        public static (ResourceKind Kind, float Each)? MadeFrom(ResourceKind good) => good switch { ResourceKind.Bread => (ResourceKind.Food, .5f), ResourceKind.Drink => (ResourceKind.Water, 2), _ => null };
        public const float WorkshopLeaves = 2, TavernRange = 45, WarmClothes = .3f; // clothes for everyone save so much of the firewood
        /// <summary>The age that brings a good. One age later people are used to it, and miss it when there is none.</summary>
        public static Age AgeOf(ResourceKind good) => good switch { ResourceKind.Bread => Age.Settlement, ResourceKind.Drink => Age.Stronghold, _ => Age.Kingdom };
        // mood, from 0 to 100: where it stands when nothing is good or bad, what a good adds and what it costs when people miss it, and how fast it moves in a second
        public const float PlainMood = 55, GoodCheers = 13, GoodMissed = 8, PatronCheers = 3, LandmarkCheers = 2, NeedHurts = 20, NoBedHurts = 10, MoodMoves = .5f;
        /// <summary>A small town is a happy one: from this many people on, every eight more cost one point.</summary>
        public const int SmallTown = 20; public const float Crowd = 8;
        /// <summary>What the dead and lost houses cost, at most, and how many seconds it takes to get over one point of it.</summary>
        public const float DeathHurts = 1.2f, RuinHurts = 2, MostGrief = 12, GriefSeconds = 10;
        /// <summary>How much goes to an ally at once.</summary>
        public const int GiftSize = 100;
        /// <summary>From Fine to Good everyone works as usual. At 100 it goes a good deal faster, at 0 a good deal slower. From Joy on newcomers arrive, below Anger people leave.</summary>
        public const float Fine = 40, Good = 65, Joy = 70, Anger = 20, BestWork = 1.15f, WorstWork = .75f, StaySeconds = 35; public const int Settlers = 50, Loyal = 6;
        public static float WorkIn(float mood) => mood < Fine ? Mathf.Lerp(WorstWork, 1, mood / Fine) : Mathf.Lerp(1, BestWork, (mood - Good) / (100 - Good));
        /// <summary>Seconds until the next newcomer arrives.</summary>
        public static float NextSettler(float mood) => Mathf.Lerp(45, 25, (mood - Joy) / (100 - Joy));
        public static float WinterMood(int winter) => winter switch { 1 => 4, 2 => 8, _ => 12 };

        // religion
        /// <summary>Faith in a second from one monk, and from one villager.</summary>
        public const float PrayerFaith = .22f, LayFaith = .06f; /// <summary>Seconds until the next patron hears the prayers, and until one turns away again. Reach: how far from the walls people may kneel.</summary>
        public const float GraceComes = 20, GraceGoes = 60, PrayerReach = 9; public const int MonkPrayers = 3, Patrons = 3;
        /// <summary>How many prayers a patron (1 to 3) wants to hear: a part of all people, but at least a few.</summary>
        public static int PrayersFor(int patron, int people) => patron switch { 1 => Mathf.Max(2, Mathf.CeilToInt(people * .05f)), 2 => Mathf.Max(5, Mathf.CeilToInt(people * .1f)), _ => Mathf.Max(9, Mathf.CeilToInt(people * .16f)) };
        public const float RelicFaith = .12f, RelicGold = .35f, HealPerSecond = 4, HealRange = 14, ConvertSeconds = 7, ConvertRange = 15, ConvertPause = 18; public const int PrayerPlaces = 10;
        // fighting
        public const float SiegeFactor = .55f, BuildingArmor = 4, BuildingArrowArmor = 5, ArrowDamage = 9, ArrowSeconds = 2.2f, ArrowRange = 34, PreyRange = 130, RepairSeconds = 60, AggroRange = 27, LeashRange = 36;
        // fire, counted in buckets: every run of one person takes one bucket off. Hands: seconds to fill a bucket, and again to throw it. Draw: how much longer it takes at the rope of the well, when the stock is empty
        public const float BucketWater = 10, BucketHands = 1.25f, BucketDraw = 4, WellArea = 40, FireFear = 15, VolleySeconds = 4, LeapSeconds = 10, LeapRange = 8; public const int NewFire = 3;
        /// <summary>Each and Most: how likely one volley lights it, for every archer and at most. Largest: buckets. Growth: seconds until it needs one bucket more. Harm: the part of its health that every bucket of fire takes in a second. Leap: how likely it catches fire from a neighbour.</summary>
        public static (float Each, float Most, int Largest, float Growth, float Harm, float Leap) Tinder(bool stone) => stone ? (.016f, .08f, 8, 10, .0004f, .05f) : (.05f, .25f, 12, 6, .001f, .2f);
        // wells: how much water the ground gives, and how close to a lake it is wet
        public const float WetGround = 1.3f, DryGround = .6f, NearLake = 25; public const int DryFrom = 200; // how yellow a meadow must be, 0 to 255
        // walls: one piece on every square, and gates that are five squares long, or four from corner to corner. Those who stand on top see and shoot further and are hard to hit
        public const int GateSquares = 5, GateCorners = 4; public const float WallReach = 6, WallCover = 5, ClimbSeconds = 1.7f, TumbleDamage = 30; public const int MostPieces = 120;

        // the year: nine minutes without snow, then three minutes of winter. The third winter stays until the end of the match
        public const float YearSeconds = 720, WinterSeconds = 180, AutumnSeconds = 120, SpringSeconds = 180; public const int Winters = 3;
        // seconds until the land is white and until it is green again, until the ice has grown, how long it cracks before it breaks, and until the last floes are gone
        public const float SnowSeconds = 30, MeltSeconds = 40, IceSeconds = 45, GreatIceSeconds = 75, ThinSeconds = 45, DriftSeconds = 25;
        // how far the ice of each winter reaches from the shores in metres, how high it lies above the water, and how fast people walk on it
        public const float RimIce = 8, NarrowIce = 80, WideIce = 700, IceTop = .1f, IceSpeed = .9f;
        /// <summary>The great winter gets colder and colder: after so many seconds people need twice as much firewood. A peaceful match only knows the first step of it.</summary>
        public const float ColdDoubles = 120, MostPeaceful = 2;
        /// <summary>What the Hearth and the landmarks lose at every meal of the great winter without firewood, as a part of their full health. In the end the fire goes out, and with the last fire the match is over.</summary>
        public const float FireFades = .1f;
        /// <summary>The wood one person burns at a meal.</summary>
        public static float Firewood(in Year y) => !y.IsWinter ? 0 : y.Winter == 1 ? .5f : y.Winter == 2 ? .75f : Mathf.Pow(2, y.Passed / ColdDoubles);
        /// <summary>What fields give in autumn, wells and fishers in hard winters, and how much longer a bucket takes there. Chill: the health people lose at every meal of the great winter without firewood, and what is always left. Stove: seconds between two houses that a stove sets on fire.</summary>
        public const float HarvestTime = 1.5f, FrozenWell = .35f, FrozenNets = .5f, FrozenBucket = 2, Chill = .06f, ChillLeaves = .4f, StoveSeconds = 150;

        public static string Unit(ResourceKind k) => k == ResourceKind.Water ? " L" : "";
        public static string NameOf(ResourceKind k) => k == ResourceKind.Water ? "litres of water" : k.ToString().ToLowerInvariant();
        /// <summary>Germans drink ale, Greeks drink wine.</summary>
        public static string NameOf(ResourceKind k, Civilization civ) => k == ResourceKind.Drink ? civ.Drink : NameOf(k);
        public static string IconOf(ResourceKind k, Civilization civ) => "icon-" + (k == ResourceKind.Drink ? civ.Drink : k.ToString().ToLowerInvariant());
        public static string AgeName(Age a) => a + " Age";
        public static string Roman(Age a) => (int)a switch { 0 => "I", 1 => "II", 2 => "III", 3 => "IV", _ => "V" };

        // ---------- buildings ----------
        /// <summary>Walls of stone burn badly and break with a deeper sound than timber.</summary>
        public static bool OfStone(BuildingKind k) => Buildings[k].Landmark || k is BuildingKind.Hearth or BuildingKind.Well or BuildingKind.Temple or BuildingKind.Castle or BuildingKind.Wall or BuildingKind.Gate or BuildingKind.ArrowTower or BuildingKind.BallistaTower or BuildingKind.CatapultTower or BuildingKind.FireTower;
        static BuildingInfo Mark(int across, int deep, string name, string text, Age age, params Perk[] perks) => new() { Plot = new(across, deep), Name = name, Description = text, Landmark = true, Age = age, Radius = 11.5f, Sight = 60, Health = 3200, Housing = 5, Perks = perks,
            Cost = age switch { Age.Settlement => new(200, 150, 0, 90), Age.Stronghold => new(350, 350, 0, 260, 60), Age.Kingdom => new(520, 600, 0, 420, 260), _ => new(800, 900, 0, 700, 600) }, Seconds = age switch { Age.Settlement => 60, Age.Stronghold => 110, Age.Kingdom => 180, _ => 280 }, People = age switch { Age.Settlement => 10, Age.Stronghold => 18, Age.Kingdom => 28, _ => 40 } };
        static BuildingInfo With(this BuildingInfo b, System.Action<BuildingInfo> change) { change(b); return b; }
        static readonly UnitKind[] Army = { UnitKind.Spearman, UnitKind.Archer, UnitKind.Rider };

        public static readonly Dictionary<BuildingKind, BuildingInfo> Buildings = new()
        {
            [BuildingKind.Hearth] = new() { Name = "Hearth", Description = "Harbour and heart of your people. Creates villagers and stores everything. Lose it and all landmarks, and you lose.", Cost = new(120, stone: 40), Seconds = 10, Radius = 13, Plot = new(8, 7), Sight = 105, Housing = 5, Health = 3600, Arrows = 1, Stores = Everything, Trains = new[] { UnitKind.Villager } },
            [BuildingKind.House] = new() { Name = "House", Description = "Room for 5 more people.", Cost = new(40), Seconds = 14, Radius = 5.5f, Plot = new(3, 3), Housing = 5, Health = 550 },
            [BuildingKind.Well] = new() { Name = "Well", Description = "Dug down to fresh ground water. Up to 4 villagers draw water here and carry it home. They also put out fires in the area around it.", Cost = new(30, stone: 20), Seconds = 12, Radius = 4, Plot = new(2, 2), Foot = new(1.25f, 1.25f), Health = 350 },
            [BuildingKind.Storehouse] = new() { Name = "Storehouse", Description = "Everything can be dropped off here, on any side. Place it near trees, stone, gold or a well.", Cost = new(60), Seconds = 14, Radius = 6.5f, Plot = new(4, 3), Sight = 38, Health = 700, Stores = Everything },
            [BuildingKind.FisherHut] = new() { Name = "Fisher's Hut", Description = "Stands at the shore. Endless fish for up to 3 villagers, stored right here.", Cost = new(60), Seconds = 14, Radius = 5, Plot = new(3, 2), Sight = 40, Stores = FoodOnly },
            [BuildingKind.ForesterLodge] = new() { Name = "Forester", Description = "Every tree felled around it is planted again, and gaps are filled until a wood stands there. Villagers who work here fell only grown trees in this area. Wood is stored here.", Cost = new(50), Seconds = 14, Radius = 5.5f, Plot = new(3, 3), Sight = 36, Stores = WoodOnly },
            [BuildingKind.HunterLodge] = new() { Name = "Hunter's Lodge", Description = "Trains hunters, who shoot deer and boar from afar and keep wolves away. Meat is stored here.", Cost = new(55), Seconds = 14, Radius = 5.5f, Plot = new(3, 3), Sight = 44, Stores = FoodOnly, Trains = new[] { UnitKind.Hunter } },
            [BuildingKind.Workshop] = new() { Name = "Workshop", Description = "Makes better tools for all your villagers.", Cost = new(80, stone: 30), Seconds = 18, Radius = 6, Plot = new(3, 3), Health = 700 },
            [BuildingKind.Lookout] = new() { Name = "Lookout", Description = "A tall tower that sees far across land and sea. Can learn to shoot arrows.", Cost = new(40, stone: 25), Seconds = 14, Radius = 3.8f, Plot = new(2, 2), Sight = 120, Health = 900 },
            [BuildingKind.Farm] = new() { Name = "Farm", Description = "Endless food for up to 4 villagers.", Cost = new(70, water: 20), Seconds = 16, Radius = 9.5f, Plot = new(6, 5), Age = Age.Settlement, Health = 400 },
            [BuildingKind.Barracks] = new() { Name = "Barracks", Description = "Trains foot soldiers with spears, who stop riders.", Cost = new(120, stone: 40), Seconds = 26, Radius = 8.5f, Plot = new(5, 4), Age = Age.Settlement, Health = 1300, Trains = new[] { UnitKind.Spearman } },
            [BuildingKind.ArcheryRange] = new() { Name = "Archery Range", Description = "Trains archers, who beat foot soldiers from afar.", Cost = new(130, stone: 20), Seconds = 26, Radius = 8.5f, Plot = new(5, 4), Age = Age.Settlement, Health = 1100, Trains = new[] { UnitKind.Archer } },
            [BuildingKind.Dock] = new() { Name = "Dock", Description = "Stands at the shore. Builds transports that carry troops, and warships. Merchants buy and sell here.", Cost = new(130, stone: 30), Seconds = 26, Radius = 7.5f, Plot = new(4, 3), Merchants = true, Age = Age.Settlement, Sight = 60, Health = 1200, Trains = new[] { UnitKind.Transport, UnitKind.Warship } },
            [BuildingKind.Smithy] = new() { Name = "Smithy", Description = "Forges better weapons and armor for all troops.", Cost = new(110, stone: 60), Seconds = 24, Radius = 6.5f, Plot = new(4, 3), Age = Age.Settlement, Health = 1000 },
            [BuildingKind.Stable] = new() { Name = "Stable", Description = "Trains fast riders, who run down archers.", Cost = new(150, stone: 50), Seconds = 30, Radius = 8.5f, Plot = new(5, 4), Age = Age.Stronghold, Health = 1200, Trains = new[] { UnitKind.Rider } },
            [BuildingKind.Temple] = new() { Name = "Temple", Description = "People pray here for faith, which pays for blessings, and while enough of them pray, heaven helps everyone. Trains monks. Relics kept here bring faith and gold.", Cost = new(140, stone: 120, gold: 30), Seconds = 34, Radius = 8.5f, Plot = new(4, 5), Age = Age.Stronghold, Health = 1400, Prayers = true, HealRadius = 16, Trains = new[] { UnitKind.Monk } },

            // goods for a happy town
            [BuildingKind.Bakery] = new() { Name = "Bakery", Description = "Up to 3 villagers turn food into twice as much bread. People with bread on the table are in a better mood.", Cost = new(90, stone: 40), Seconds = 20, Radius = 7, Plot = new(4, 4), Yard = 5.5f, Age = Age.Settlement, Health = 750, Makes = ResourceKind.Bread },
            [BuildingKind.Brewery] = new() { Name = "Brewery", Description = "Up to 3 villagers brew ale from water and the hops of the garden. It lifts the mood of all who live close to a tavern.", Cost = new(120, stone: 60), Seconds = 24, Radius = 8, Plot = new(4, 4), Yard = 5.5f, Age = Age.Stronghold, Health = 900, Makes = ResourceKind.Drink },
            [BuildingKind.Weaver] = new() { Name = "Weaver", Description = "Up to 3 villagers shear the sheep and weave their wool into cloth. Warm clothes lift the mood, make winters easier to bear and save firewood.", Cost = new(140, stone: 50, gold: 40), Seconds = 26, Radius = 8, Plot = new(4, 4), Yard = 5.5f, Age = Age.Kingdom, Health = 850, Makes = ResourceKind.Cloth },
            [BuildingKind.Tavern] = new() { Name = "Tavern", Description = "Serves ale to everyone who lives in the houses around it. Without a tavern nobody gets any.", Cost = new(130, stone: 50, gold: 30), Seconds = 26, Radius = 7.5f, Plot = new(4, 4), Age = Age.Stronghold, Health = 950, Serves = TavernRange, Stores = DrinkOnly },

            // walls, gates, towers and what breaks them
            [BuildingKind.Palisade] = new() { Name = "Palisade", Description = "A fence of sharpened logs. Cheap and quick to build, but it does not hold out long.", Cost = new(4), Seconds = 1.8f, Radius = 1.8f, Plot = new(1, 1), Foot = new(1.5f, .9f), Sight = 16, Health = 420, Age = Age.Settlement, Part = WallPart.Piece, Armor = 3, ArrowArmor = 14 },
            [BuildingKind.PalisadeGate] = new() { Name = "Palisade Gate", Description = "A wooden gate. It opens for your people and stays shut for everyone else.", Cost = new(45), Seconds = 9, Radius = 6, Plot = new(5, 1), Sight = 24, Health = 900, Age = Age.Settlement, Part = WallPart.Gate, Armor = 3, ArrowArmor = 14 },
            [BuildingKind.Wall] = new() { Name = "Wall", Description = "A strong wall of stone. Archers and hunters can stand on top: right click the wall. There they shoot further and are hard to hit.", Cost = new(stone: 7), Seconds = 3, Radius = 1.8f, Plot = new(1, 1), Foot = new(1.5f, 1.5f), Sight = 18, Health = 1700, Age = Age.Stronghold, Part = WallPart.Piece, Walk = 5, Armor = 7, ArrowArmor = 16, Stone = true },
            [BuildingKind.Gate] = new() { Name = "Gate", Description = "A gatehouse with two towers. It opens for your people and stays shut for everyone else. Place it on a wall, straight or at 45 degrees, or on open ground.", Cost = new(50, stone: 90), Seconds = 22, Radius = 6, Plot = new(5, 2), Sight = 30, Health = 3000, Age = Age.Stronghold, Part = WallPart.Gate, Walk = 7.2f, Armor = 7, ArrowArmor = 16, Stone = true },
            [BuildingKind.ArrowTower] = new() { Name = "Arrow Tower", Description = "Shoots 4 arrows at a time. Stands alone or in the line of a wall.", Cost = new(60, stone: 100), Seconds = 24, Radius = 3.6f, Plot = new(2, 2), Sight = 64, Health = 1700, Age = Age.Stronghold, Part = WallPart.Tower, Arrows = 4, Armor = 6, ArrowArmor = 14, Stone = true },
            [BuildingKind.BallistaTower] = new() { Name = "Ballista Tower", Description = "A giant crossbow on a tower. Its bolts go through armor and break siege weapons, but it aims slowly.", Cost = new(110, stone: 130, gold: 50), Seconds = 30, Radius = 3.8f, Plot = new(2, 2), Sight = 68, Health = 1900, Age = Age.Stronghold, Part = WallPart.Tower, Armor = 6, ArrowArmor = 14, Stone = true, Arm = new() { Model = "TowerBallista", Missile = "BallistaBolt", Text = "Bolts", Attack = 62, Seconds = 3.2f, Range = 47, German = 9.5f, Greek = 9.5f, BonusAgainst = UnitClass.Siege, Bonus = 1.35f } },
            [BuildingKind.CatapultTower] = new() { Name = "Catapult Tower", Description = "Throws stones that hit everyone around the place where they land. Reaches very far, but nothing right below it.", Cost = new(130, stone: 180, gold: 90), Seconds = 38, Radius = 4, Plot = new(2, 2), Sight = 72, Health = 2000, Age = Age.Kingdom, Part = WallPart.Tower, Armor = 6, ArrowArmor = 14, Stone = true, Arm = new() { Model = "TowerCatapult", Missile = "Boulder", Text = "Stones", Attack = 48, Seconds = 5.2f, Range = 56, Near = 11, Splash = 4.8f, German = 9, Greek = 9, BonusAgainst = UnitClass.Siege, Bonus = 1.5f } },
            [BuildingKind.FireTower] = new() { Name = "Fire Tower", Description = "Hurls fire at everyone who comes close. The best guard for a gate.", Cost = new(120, stone: 150, gold: 110), Seconds = 34, Radius = 3.8f, Plot = new(2, 2), Sight = 60, Health = 1900, Age = Age.Kingdom, Part = WallPart.Tower, Armor = 6, ArrowArmor = 14, Stone = true, Arm = new() { Model = "TowerFire", Missile = "FirePot", Text = "Fire", Attack = 36, Seconds = 1.9f, Range = 24, Splash = 3.4f, German = 9.1f, Greek = 9.5f } },
            [BuildingKind.SiegeWorkshop] = new() { Name = "Siege Workshop", Description = "Builds rams, catapults and everything else that brings down walls. Siege weapons close to it are repaired.", Cost = new(190, stone: 70), Seconds = 34, Radius = 10, Plot = new(5, 4), Age = Age.Stronghold, Health = 1400, HealRadius = 18, Trains = new[] { UnitKind.Ram, UnitKind.Ballista, UnitKind.SiegeTower, UnitKind.Catapult } },
            [BuildingKind.Castle] = new() { Name = "Castle", Description = "The strongest fortress of your people. Shoots 8 arrows, trains every kind of soldier and has room for 10 people. Walls can join it on every side.", Cost = new(250, stone: 600, gold: 180), Seconds = 95, Radius = 14.5f, Plot = new(9, 9), Sight = 80, Age = Age.Kingdom, Health = 5600, Housing = 10, Arrows = 8, Armor = 7, ArrowArmor = 14, Stone = true, Trains = Army },

            // Germans
            [BuildingKind.Palatinate] = Mark(8, 5, "Imperial Palatinate", "A royal hall. Works as a second Hearth: trains villagers, stores everything.", Age.Settlement, new Perk(Stat.Training, 1.25f)).With(b => { b.Stores = Everything; b.Trains = new[] { UnitKind.Villager }; }),
            [BuildingKind.Corvey] = Mark(6, 7, "Corvey Abbey", "Monks and faith long before others build a temple. Trains monks, brings faith by itself.", Age.Settlement).With(b => { b.Prayers = true; b.FaithPerSecond = .25f; b.HealRadius = 20; b.Trains = new[] { UnitKind.Monk }; }),
            [BuildingKind.Marksburg] = Mark(8, 8, "Marksburg", "A rock castle. Shoots 5 arrows and trains every kind of soldier.", Age.Stronghold).With(b => { b.Arrows = 5; b.Health = 4600; b.Trains = Army; }),
            [BuildingKind.Kontor] = Mark(7, 5, "Hanseatic Kontor", "Merchants of the Hansa. Brings gold all the time, and ships cost 30% less.", Age.Stronghold, new Perk(Stat.ShipCost, .7f)).With(b => { b.GoldPerSecond = .8f; b.Merchants = true; b.Stores = Everything; }),
            [BuildingKind.Armoury] = Mark(7, 5, "Nuremberg Armoury", "Improvements cost 40% less, and all troops hit 10% harder.", Age.Kingdom, new Perk(Stat.ResearchCost, .6f), new Perk(Stat.Attack, 1.1f)),
            [BuildingKind.CologneCathedral] = Mark(6, 8, "Cologne Cathedral", "Twice the faith from everything. Heals your people far around it.", Age.Kingdom, new Perk(Stat.Faith, 2), new Perk(Stat.Healing, 1.5f)).With(b => { b.Prayers = true; b.HealRadius = 45; b.FaithPerSecond = .3f; b.Trains = new[] { UnitKind.Monk }; }),
            [BuildingKind.AachenCathedral] = Mark(6, 8, "Aachen Cathedral", "The emperor's church. All troops have 25% more health and are trained 30% faster.", Age.Dominion, new Perk(Stat.SoldierHealth, 1.25f), new Perk(Stat.Recruiting, 1.3f)).With(b => { b.Prayers = true; b.HealRadius = 30; }),
            [BuildingKind.SwanCastle] = Mark(8, 8, "Swan Castle", "A white fortress. Shoots 9 arrows and trains Order Knights. All buildings hold out 30% longer.", Age.Dominion, new Perk(Stat.BuildingHealth, 1.3f)).With(b => { b.Arrows = 9; b.Health = 6500; b.Trains = new[] { UnitKind.Champion, UnitKind.Archer }; }),
            // Greeks
            [BuildingKind.Agora] = Mark(7, 6, "Agora", "The market square. All work goes 12% faster, everything can be stored here, and merchants come to trade.", Age.Settlement, new Perk(Stat.Work, 1.12f)).With(b => { b.Stores = Everything; b.Merchants = true; }),
            [BuildingKind.Delphi] = Mark(7, 7, "Oracle of Delphi", "The oracle sees far across the sea and brings faith by itself. Trains priests.", Age.Settlement).With(b => { b.Sight = 260; b.Prayers = true; b.FaithPerSecond = .25f; b.Trains = new[] { UnitKind.Monk }; }),
            [BuildingKind.LionGate] = Mark(7, 6, "Lion Gate", "Walls built by giants. Shoots 5 arrows and trains every kind of soldier.", Age.Stronghold).With(b => { b.Arrows = 5; b.Health = 4600; b.Trains = Army; }),
            [BuildingKind.Pharos] = Mark(5, 5, "Great Lighthouse", "Guides your fleet: ships sail 25% faster and hold out 25% longer. Sees very far.", Age.Stronghold, new Perk(Stat.ShipSpeed, 1.25f), new Perk(Stat.ShipHealth, 1.25f)).With(b => { b.Sight = 220; }),
            [BuildingKind.Theatre] = Mark(8, 6, "Theatre of Epidaurus", "Its tragedies make every burden lighter: villagers work 20% faster and eat 20% less.", Age.Kingdom, new Perk(Stat.Work, 1.2f), new Perk(Stat.MealFood, .8f)),
            [BuildingKind.Parthenon] = Mark(7, 8, "Parthenon", "Twice the faith from everything, and foot soldiers have 20% more health.", Age.Kingdom, new Perk(Stat.Faith, 2), new Perk(Stat.InfantryHealth, 1.2f)).With(b => { b.Prayers = true; b.HealRadius = 30; b.FaithPerSecond = .3f; b.Trains = new[] { UnitKind.Monk }; }),
            [BuildingKind.Colossus] = Mark(6, 6, "Colossus of Rhodes", "Throws fire at every enemy near, and all troops hit 20% harder.", Age.Dominion, new Perk(Stat.Attack, 1.2f)).With(b => { b.Arrows = 7; b.Health = 5200; }),
            [BuildingKind.ZeusOlympia] = Mark(7, 7, "Throne of Zeus", "Zeus himself watches: a stream of faith, and all troops have 25% more health.", Age.Dominion, new Perk(Stat.SoldierHealth, 1.25f)).With(b => { b.Prayers = true; b.FaithPerSecond = 1; b.HealRadius = 40; }),
        };
        static Balance() { foreach (var (kind, b) in Buildings) { b.Model ??= kind.ToString(); if (b.Foot == default) b.Foot = (Vector2)b.Plot * (Raster.Side / 2); } }
        public static readonly BuildingKind[] BuildMenu = { BuildingKind.House, BuildingKind.Well, BuildingKind.Storehouse, BuildingKind.FisherHut, BuildingKind.ForesterLodge, BuildingKind.HunterLodge, BuildingKind.Workshop, BuildingKind.Lookout, BuildingKind.Farm, BuildingKind.Barracks, BuildingKind.ArcheryRange, BuildingKind.Dock, BuildingKind.Smithy, BuildingKind.Stable, BuildingKind.Temple, BuildingKind.SiegeWorkshop, BuildingKind.Castle, BuildingKind.Bakery, BuildingKind.Brewery, BuildingKind.Tavern, BuildingKind.Weaver };
        /// <summary>Those that make or serve goods.</summary>
        public static bool ForGoods(BuildingKind k) => k is BuildingKind.Bakery or BuildingKind.Brewery or BuildingKind.Weaver or BuildingKind.Tavern;
        /// <summary>What a town is defended with.</summary>
        public static readonly BuildingKind[] WallMenu = { BuildingKind.Palisade, BuildingKind.PalisadeGate, BuildingKind.Wall, BuildingKind.Gate, BuildingKind.ArrowTower, BuildingKind.BallistaTower, BuildingKind.CatapultTower, BuildingKind.FireTower };
        public static bool Military(BuildingKind k) => k is BuildingKind.Barracks or BuildingKind.ArcheryRange or BuildingKind.Stable or BuildingKind.Smithy or BuildingKind.SiegeWorkshop or BuildingKind.Castle;
        public static bool AtShore(BuildingKind k) => k is BuildingKind.FisherHut or BuildingKind.Dock;

        // ---------- improvements ----------
        static UpgradeInfo Better(BuildingKind at, Age age, string name, string text, string icon, Cost cost, params Perk[] perks) => new() { At = at, Age = age, Name = name, Description = text, Icon = "icon-" + icon, Cost = cost, Seconds = 18 + 8 * (int)age, Perks = perks };
        static UpgradeInfo Then(this UpgradeInfo u, Upgrade before) { u.After = before; return u; }
        public static readonly Dictionary<Upgrade, UpgradeInfo> Upgrades = new()
        {
            [Upgrade.Boots] = Better(BuildingKind.Hearth, Age.Landfall, "Good Boots", "Villagers walk 20% faster.", "boots", new(50, 60), new Perk(Stat.Walk, 1.2f)),
            [Upgrade.TownWatch] = Better(BuildingKind.Hearth, Age.Settlement, "Town Watch", "The Hearth shoots 3 more arrows at attackers.", "watch", new(80, stone: 60), new Perk(Stat.HearthArrows, 3)),
            [Upgrade.GreatFire] = Better(BuildingKind.Hearth, Age.Stronghold, "Great Fire", "Villagers are created 40% faster.", "hearthfire", new(200, 150), new Perk(Stat.Training, 1.4f)),
            [Upgrade.FamilyRooms] = Better(BuildingKind.House, Age.Settlement, "Family Rooms", "Every house has room for 3 more people.", "rooms", new(120, 40), new Perk(Stat.HouseRoom, 3)),
            [Upgrade.Cellars] = Better(BuildingKind.House, Age.Stronghold, "Cool Cellars", "Food keeps longer: meals need 25% less of it.", "cellar", new(100, stone: 120), new Perk(Stat.MealFood, .75f)),
            [Upgrade.TiledStoves] = Better(BuildingKind.House, Age.Stronghold, "Tiled Stoves", "Winter meals need 30% less firewood, and no stove sets a house on fire any more.", "stove", new(60, stone: 110, gold: 40), new Perk(Stat.MealWood, .7f)),
            [Upgrade.DeepShaft] = Better(BuildingKind.Well, Age.Landfall, "Deep Shaft", "Water is drawn 40% faster.", "shaft", new(40, stone: 40), new Perk(Stat.Water, 1.4f)),
            [Upgrade.Cisterns] = Better(BuildingKind.Well, Age.Stronghold, "Cisterns", "No drop is lost: meals need 25% less water.", "cistern", new(80, stone: 140), new Perk(Stat.MealWater, .75f)),
            [Upgrade.FireBrigade] = Better(BuildingKind.Well, Age.Stronghold, "Fire Brigade", "Everyone who fights a fire is 30% faster, and wells protect 15 m more around them.", "brigade", new(120, stone: 60, gold: 40), new Perk(Stat.FireRuns, 1.3f), new Perk(Stat.WellArea, 15)),
            [Upgrade.Baskets] = Better(BuildingKind.Storehouse, Age.Landfall, "Big Baskets", "Villagers carry 50% more on every trip.", "baskets", new(80, 40), new Perk(Stat.Carry, 1.5f)),
            [Upgrade.Handcarts] = Better(BuildingKind.Storehouse, Age.Stronghold, "Handcarts", "Villagers carry another 40% more and walk 10% faster.", "cart", new(220, 120), new Perk(Stat.Carry, 1.4f), new Perk(Stat.Walk, 1.1f)),
            [Upgrade.Nets] = Better(BuildingKind.FisherHut, Age.Settlement, "Strong Nets", "Fishers catch 40% more.", "nets", new(110), new Perk(Stat.Fish, 1.4f)),
            [Upgrade.Nursery] = Better(BuildingKind.ForesterLodge, Age.Settlement, "Tree Nursery", "Foresters plant twice as fast.", "nursery", new(90, water: 60), new Perk(Stat.Planting, 2)),
            [Upgrade.HuntingBows] = Better(BuildingKind.HunterLodge, Age.Landfall, "Hunting Bows", "Hunters shoot 5 m further and hit 30% harder.", "huntingbow", new(70), new Perk(Stat.HuntRange, 5), new Perk(Stat.Hunt, 1.3f)),
            [Upgrade.GameKeeping] = Better(BuildingKind.HunterLodge, Age.Settlement, "Game Keeping", "Herds on your islands grow back twice as fast.", "gamekeeping", new(60, 80), new Perk(Stat.Breeding, 2)),
            [Upgrade.Axes] = Better(BuildingKind.Workshop, Age.Landfall, "Sharp Axes", "Wood is cut 30% faster.", "axes", new(60, stone: 30), new Perk(Stat.Wood, 1.3f)),
            [Upgrade.Picks] = Better(BuildingKind.Workshop, Age.Landfall, "Iron Picks", "Stone and gold are mined 30% faster.", "picks", new(60, stone: 30), new Perk(Stat.Stone, 1.3f)),
            [Upgrade.Masonry] = Better(BuildingKind.Workshop, Age.Stronghold, "Masonry", "All buildings hold out 35% longer.", "masonry", new(120, stone: 200), new Perk(Stat.BuildingHealth, 1.35f)),
            [Upgrade.SteelTools] = Better(BuildingKind.Workshop, Age.Kingdom, "Steel Tools", "All work goes 20% faster.", "steeltools", new(260, stone: 160, gold: 160), new Perk(Stat.Work, 1.2f)),
            [Upgrade.Spyglass] = Better(BuildingKind.Lookout, Age.Landfall, "Sharp Eyes", "Lookouts see 40% further.", "spyglass", new(40, stone: 30), new Perk(Stat.LookoutSight, 1.4f)),
            [Upgrade.ArrowSlits] = Better(BuildingKind.Lookout, Age.Settlement, "Arrow Slits", "Every lookout shoots 3 arrows at attackers.", "arrowslits", new(120, stone: 90), new Perk(Stat.LookoutArrows, 3)),
            [Upgrade.Plough] = Better(BuildingKind.Farm, Age.Settlement, "Heavy Plough", "Farms give food 30% faster.", "plough", new(140, stone: 40), new Perk(Stat.Farm, 1.3f)),
            [Upgrade.CropRotation] = Better(BuildingKind.Farm, Age.Kingdom, "Crop Rotation", "Farms give food another 30% faster.", "rotation", new(240, water: 200), new Perk(Stat.Farm, 1.3f)),
            [Upgrade.ShieldWall] = Better(BuildingKind.Barracks, Age.Stronghold, "Shield Wall", "Foot soldiers get 2 more armor.", "shieldwall", new(120, 120, gold: 60), new Perk(Stat.InfantryArmor, 2)),
            [Upgrade.Drill] = Better(BuildingKind.Barracks, Age.Kingdom, "Drill", "Foot soldiers have 20% more health, all troops are trained 20% faster.", "drill", new(food: 300, gold: 150), new Perk(Stat.InfantryHealth, 1.2f), new Perk(Stat.Recruiting, 1.2f)),
            [Upgrade.Fletching] = Better(BuildingKind.ArcheryRange, Age.Stronghold, "Fletching", "Archers shoot 5 m further.", "fletching", new(160, gold: 60), new Perk(Stat.ArcherRange, 5)),
            [Upgrade.FireArrows] = Better(BuildingKind.ArcheryRange, Age.Kingdom, "Fire Arrows", "Archers hit harder, set buildings on fire more easily and do three times the damage to ships.", "firearrows", new(200, gold: 160), new Perk(Stat.ArcherAttack, 2), new Perk(Stat.ArcherSiege, 3), new Perk(Stat.Kindling, 1.6f)),
            [Upgrade.Breeding] = Better(BuildingKind.Stable, Age.Stronghold, "Horse Breeding", "Riders have 25% more health.", "breeding", new(food: 220, gold: 60), new Perk(Stat.RiderHealth, 1.25f)),
            [Upgrade.Stirrups] = Better(BuildingKind.Stable, Age.Kingdom, "Stirrups", "Riders are 15% faster.", "stirrups", new(120, 180, gold: 140), new Perk(Stat.RiderSpeed, 1.15f)),
            [Upgrade.Blades1] = Better(BuildingKind.Smithy, Age.Settlement, "Iron Blades", "All troops hit 15% harder.", "blades", new(80, 60, stone: 40), new Perk(Stat.Attack, 1.15f)),
            [Upgrade.Blades2] = Better(BuildingKind.Smithy, Age.Stronghold, "Steel Blades", "All troops hit another 15% harder.", "blades", new(150, 120, gold: 90), new Perk(Stat.Attack, 1.15f)).Then(Upgrade.Blades1),
            [Upgrade.Blades3] = Better(BuildingKind.Smithy, Age.Kingdom, "Master Blades", "All troops hit another 20% harder.", "blades", new(250, 250, gold: 260), new Perk(Stat.Attack, 1.2f)).Then(Upgrade.Blades2),
            [Upgrade.Armor1] = Better(BuildingKind.Smithy, Age.Settlement, "Leather Armor", "All troops get 1 more armor.", "armor", new(food: 120, stone: 40), new Perk(Stat.Armor, 1)),
            [Upgrade.Armor2] = Better(BuildingKind.Smithy, Age.Stronghold, "Chain Mail", "All troops get 1 more armor.", "armor", new(food: 200, gold: 90), new Perk(Stat.Armor, 1)).Then(Upgrade.Armor1),
            [Upgrade.Armor3] = Better(BuildingKind.Smithy, Age.Kingdom, "Plate Armor", "All troops get 2 more armor.", "armor", new(food: 350, gold: 260), new Perk(Stat.Armor, 2)).Then(Upgrade.Armor2),
            [Upgrade.Devotion] = Better(BuildingKind.Temple, Age.Stronghold, "Devotion", "50% more faith from prayers and relics.", "devotion", new(gold: 100, stone: 60), new Perk(Stat.Faith, 1.5f)),
            [Upgrade.Herbs] = Better(BuildingKind.Temple, Age.Stronghold, "Healing Herbs", "Monks and temples heal 60% faster.", "herbs", new(food: 120, water: 100, gold: 40), new Perk(Stat.Healing, 1.6f)),
            [Upgrade.Sermons] = Better(BuildingKind.Temple, Age.Kingdom, "Great Sermons", "Monks win over enemies 50% faster.", "sermons", new(gold: 220), new Perk(Stat.Converting, 1.5f)),
            [Upgrade.StrongHulls] = Better(BuildingKind.Dock, Age.Settlement, "Strong Hulls", "Ships hold out 35% longer.", "hulls", new(180), new Perk(Stat.ShipHealth, 1.35f)),
            [Upgrade.BigSails] = Better(BuildingKind.Dock, Age.Stronghold, "Big Sails", "Ships are 20% faster.", "sails", new(160, gold: 50), new Perk(Stat.ShipSpeed, 1.2f)),
            [Upgrade.ThickWalls] = Better(BuildingKind.Castle, Age.Kingdom, "Thick Walls", "Walls, gates and towers hold out 50% longer.", "thickwalls", new(stone: 320, gold: 80), new Perk(Stat.WallHealth, 1.5f)),
            [Upgrade.Battlements] = Better(BuildingKind.Castle, Age.Kingdom, "High Battlements", "Archers on walls shoot another 5 m further.", "battlements", new(120, stone: 220), new Perk(Stat.WallRange, 5)),
            [Upgrade.Winches] = Better(BuildingKind.SiegeWorkshop, Age.Stronghold, "Iron Winches", "The weapons on your towers shoot 30% faster.", "winches", new(140, stone: 60, gold: 80), new Perk(Stat.TowerSpeed, 1.3f)),
            [Upgrade.SiegeCraft] = Better(BuildingKind.SiegeWorkshop, Age.Kingdom, "Siege Craft", "Siege weapons hit 30% harder.", "siegecraft", new(260, gold: 180), new Perk(Stat.SiegePower, 1.3f)),
            [Upgrade.StoneOvens] = Better(BuildingKind.Bakery, Age.Stronghold, "Stone Ovens", "Bread is baked 40% faster.", "ovens", new(80, stone: 120), new Perk(Stat.Baking, 1.4f)),
            [Upgrade.GreatVats] = Better(BuildingKind.Brewery, Age.Kingdom, "Great Vats", "Drinks are made 40% faster.", "vats", new(200, stone: 60, gold: 40), new Perk(Stat.Brewing, 1.4f)),
            [Upgrade.BroadLooms] = Better(BuildingKind.Weaver, Age.Kingdom, "Broad Looms", "Cloth is woven 40% faster.", "looms", new(180, gold: 80), new Perk(Stat.Weaving, 1.4f)),
            [Upgrade.Minstrels] = Better(BuildingKind.Tavern, Age.Stronghold, "Minstrels", "Music lifts the mood of everyone by 5, and taverns serve houses 15 m further away.", "minstrels", new(60, 100, gold: 80), new Perk(Stat.Cheer, 5), new Perk(Stat.TavernArea, 15)),
        };
        public static IEnumerable<Upgrade> UpgradesAt(BuildingKind k) => Upgrades.Where(u => u.Value.At == k).Select(u => u.Key);

        // ---------- merchants ----------
        public static readonly TradeInfo[] Trades = { new() { Name = "Sell food", Kind = ResourceKind.Food, Amount = 200, Gold = 60, Sell = true }, new() { Name = "Sell water", Kind = ResourceKind.Water, Amount = 500, Gold = 40, Sell = true }, new() { Name = "Buy wood", Kind = ResourceKind.Wood, Amount = 100, Gold = 55 }, new() { Name = "Buy stone", Kind = ResourceKind.Stone, Amount = 100, Gold = 65 } };
        public const float TradeStep = .1f, TradeRecovery = 100; // every deal moves the price by a tenth, which takes 10 seconds to recover

        // ---------- blessings ----------
        public static readonly Dictionary<Blessing, BlessingInfo> Blessings = new()
        {
            [Blessing.Harvest] = new() { Name = "Harvest Prayer", Description = "All work goes 50% faster for 45 seconds.", Icon = "icon-harvest", Faith = 50, Seconds = 45, Perks = new[] { new Perk(Stat.Work, 1.5f) } },
            [Blessing.Healing] = new() { Name = "Litany of Healing", Description = "All your people and ships regain 60% of their health at once.", Icon = "icon-healing", Faith = 80 },
            [Blessing.Wrath] = new() { Name = "Holy Wrath", Description = "All troops hit 40% harder and take less damage for 30 seconds.", Icon = "icon-wrath", Faith = 110, Seconds = 30, Perks = new[] { new Perk(Stat.Attack, 1.4f), new Perk(Stat.Armor, 3) } },
            [Blessing.Gift] = new() { Name = "Demeter's Gift", Description = "Demeter fills your stores: 250 food and 250 litres of water.", Icon = "icon-gift", Faith = 60 },
            [Blessing.Thunder] = new() { Name = "Thunder of Zeus", Description = "Choose a place. Lightning strikes every enemy there.", Icon = "icon-thunder", Faith = 100, Aimed = true, Radius = 11 },
            [Blessing.Storm] = new() { Name = "Poseidon's Storm", Description = "Choose a place at sea. The waves crush all enemy ships there.", Icon = "icon-storm", Faith = 90, Aimed = true, Radius = 32 },
            [Blessing.MartinsSummer] = new() { Name = "Saint Martin's Summer", Description = "For 90 seconds it is mild in your land: fields and wells can be worked as in summer, and nobody needs firewood. Every time you ask, it costs twice as much faith.", Icon = "icon-mild", Faith = 200, Seconds = 90, Winter = true, Perks = new[] { new Perk(Stat.Mild, 1) } },
            [Blessing.Persephone] = new() { Name = "Return of Persephone", Description = "Demeter has her daughter back. For 90 seconds fields and wells can be worked as in summer, and nobody needs firewood. Every time you ask, it costs twice as much faith.", Icon = "icon-mild", Faith = 200, Seconds = 90, Winter = true, Perks = new[] { new Perk(Stat.Mild, 1) } },
        };
        public const float ThunderDamage = 170, StormDamage = 320;
    }

    public sealed class Stockpile
    {
        readonly float[] amounts = new float[6], goods = new float[3]; // apart, because games from before there were goods bring only the first
        ref float At(ResourceKind k) { if (k >= ResourceKind.Bread) return ref goods[k - ResourceKind.Bread]; return ref amounts[(int)k]; }
        public float this[ResourceKind k] => At(k);
        public Stockpile(Cost start) { foreach (var k in Balance.Resources) At(k) = start[k]; }
        public bool Has(Cost c) { foreach (var k in Balance.Resources) if (At(k) < c[k] - .001f) return false; return true; }
        public bool Pay(Cost c) { if (!Has(c)) return false; foreach (var k in Balance.Resources) At(k) -= c[k]; return true; }
        public void Add(ResourceKind k, float amount) => At(k) += amount;
        public void Set(ResourceKind k, float amount) => At(k) = amount;
        public void Refund(Cost c) { foreach (var k in Balance.Resources) At(k) += c[k]; }
        /// <summary>Takes what is there and reports whether it was enough.</summary>
        public bool Consume(ResourceKind k, float amount) { ref float has = ref At(k); bool enough = has >= amount; has = Mathf.Max(0, has - amount); return enough; }
    }
}
