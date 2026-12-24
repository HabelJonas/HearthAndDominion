using System;
using System.Linq;

namespace HearthAndDominion
{
    /// <summary>Guides a new player from the first island to the last age, one goal at a time.</summary>
    public sealed class Objectives
    {
        public readonly struct Goal { public readonly string Title, Text; public readonly Func<Game, bool> Done; public Goal(string title, string text, Func<Game, bool> done) { Title = title; Text = text; Done = done; } }
        static bool SeesIsland(Game g) => g.Map.Islands.Any(i => { for (int k = 0; k < 8; k++) { float a = k * UnityEngine.Mathf.PI / 4, r = i.Radius * .7f; if (g.Fog.IsExplored(new UnityEngine.Vector3(i.Center.x + UnityEngine.Mathf.Cos(a) * r, 0, i.Center.y + UnityEngine.Mathf.Sin(a) * r))) return true; } return false; });
        static bool Any(Game g, params BuildingKind[] kinds) => g.Human.Buildings.Any(b => b.Complete && kinds.Contains(b.Kind));
        static readonly Goal[] Goals =
        {
            new("Explore the sea", "Right click on the water to sail your ship. Look for an island rising from the mist.", SeesIsland),
            new("Found your Hearth", "Select your ship, press 1 and choose a shore. Crates from lost ships drift at sea: sail there to take them on board.", g => g.Human.Home && g.Human.Home.Complete),
            new("Create 3 villagers", "Select the Hearth and press 1. Your ship unloads its goods there by itself. Every 30 seconds each person eats 1 food and drinks 2 litres of water.", g => g.Human.VillagerCount >= 3),
            new("Dig a well", "Select a villager and build a Well close to the Hearth. Its builders start drawing water right away.", g => Any(g, BuildingKind.Well)),
            new("Gather food and wood", "Right click berry bushes and trees. The meal timer at the top shows what the next meal needs.", g => g.Human.Gatherers(ResourceKind.Wood) > 0 && g.Human.Gatherers(ResourceKind.Food) > 0),
            new("Build a house", "Every house makes room for 5 more people.", g => Any(g, BuildingKind.House)),
            new("Go hunting", "Build a Hunter's Lodge and train hunters. They find deer and boar on their own. Beware of wolves in the hills.", g => g.Human.Villagers.Any(v => v.IsHunter) && Any(g, BuildingKind.HunterLodge)),
            new("Make the island yours", "Build two of these: Fisher's Hut, Forester, Workshop, Storehouse, Lookout.", g => g.Human.Buildings.Count(b => b.Complete && b.Kind is BuildingKind.FisherHut or BuildingKind.ForesterLodge or BuildingKind.Workshop or BuildingKind.Storehouse or BuildingKind.Lookout) >= 2),
            new("Improve your work", "Every building has improvements. Click a Workshop, Storehouse, Well or the Hearth to see them.", g => g.Human.Upgrades.Count > 0),
            new("Build your first landmark", "This is the way to the next age. Point at the age at the top: it shows what is missing. You need 10 people, so build houses. Then click one of the two landmarks.", g => g.Human.Age >= Age.Settlement),
            new("Grow crops", "Berries run out. Only farms feed your people for good.", g => Any(g, BuildingKind.Farm)),
            new("Bake bread", "People work as well as they feel. Build a Bakery on the Goods page of the build menu. Then point at the mood at the top: it shows everything your people like and dislike.", g => !g.Setup.Goods || g.Human.Served(ResourceKind.Bread) > .5f || g.Human.Age > Age.Stronghold),
            new("Prepare for winter", "Next to the meal timer you see how long it is until the first snow. Point at it: it shows what your people need. Fields rest in winter, and every meal takes firewood.", g => !g.Setup.Winters || g.Clock > Year.Begins(1) || new[] { ResourceKind.Food, ResourceKind.Water, ResourceKind.Wood }.All(k => g.Human.Stock[k] >= g.Takes(g.Human, k))),
            new("Raise an army", "Build a Barracks or an Archery Range and train 6 soldiers. Spears stop riders, archers beat spears, riders beat archers.", g => g.Human.Soldiers.Count() >= 6),
            new("Forge better weapons", "Build a Smithy. Blades and armor help all your troops.", g => g.Human.Upgrades.Any(u => Balance.Upgrades[u].At == BuildingKind.Smithy)),
            new("Reach the Stronghold Age", "Mine gold and stone, grow to 18 people and build your second landmark.", g => g.Human.Age >= Age.Stronghold),
            new("Keep water close", "From now on archers set buildings on fire. Dig a second well, so that every building lies in the circle of one, and let villagers work at both. They put out fires around their well on their own.", g => g.Human.Buildings.Count(b => b.Complete && b.Kind == BuildingKind.Well && b.Source.Workers > 0) >= 2),
            new("Open a tavern", "Your people are used to bread now and want something to drink with it. Make ale or wine, and build a tavern where most of your houses are: it serves everyone in the circle around it.", g => !g.Setup.Goods || g.Human.Served(ResourceKind.Drink) > .3f || g.Human.Age > Age.Kingdom),
            new("Guard your town", "Build a wall of stone with a gate. Press where it begins and pull to where it ends. Archers can climb it, and towers fit where two pieces meet.", g => g.Human.Buildings.Count(b => b.Complete && b.Info.Part == WallPart.Piece && b.Info.Stone) >= 3 && Any(g, BuildingKind.Gate)),
            new("Carry the war across the sea", "Build a Dock and a transport. Select troops, right click the ship to board, then right click land to go ashore.", g => g.Human.Ships.Any(s => s.Kind == UnitKind.Transport)),
            new("Pray for faith", "Build a temple. Right click it with villagers or monks: they pray, and when enough do, heaven helps everyone. Faith also pays for blessings.", g => g.Human.Patrons > 0),
            new("Call upon the heavens", "Click the temple and spend faith on a blessing.", g => g.Human.Blessings > 0),
            new("Reach the Kingdom Age", "28 people and your third landmark. It unlocks the special troops of your people.", g => g.Human.Age >= Age.Kingdom),
            new("Warm clothes", "Build a Weaver. Clothes for everyone make the cold easier to bear, and winter meals take less firewood.", g => !g.Setup.Goods || g.Human.Served(ResourceKind.Cloth) > .3f || g.Human.Age > Age.Kingdom),
            new("Get past their walls", "Build a Siege Workshop and a ram. Rams and catapults break walls, a siege tower brings your troops over them.", g => g.Human.Soldiers.Any(s => s.Kind is UnitKind.Ram or UnitKind.Catapult or UnitKind.SiegeTower)),
            new("Reach the Dominion Age", "40 people and the last landmark, the pride of your people.", g => g.Human.Age >= Age.Dominion),
        };
        public int Index { get; private set; }
        public int Count => Goals.Length;
        public Goal? Current => Index < Goals.Length ? Goals[Index] : null;
        public void Reset(int index = 0) => Index = index;
        public bool Update(Game game) { bool moved = false; while (Index < Goals.Length && Goals[Index].Done(game)) { Index++; moved = true; } return moved; }
    }
}
