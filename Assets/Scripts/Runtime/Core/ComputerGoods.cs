using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>How the rival keeps its people happy: it builds the workshops as soon as an age allows them, and sends as many hands there as its town needs, but never while food or water run low.</summary>
    public sealed partial class ComputerPlayer
    {
        ResourceKind[] jobs; ResourceKind[] Jobs => jobs ??= game.Setup.Goods ? Balance.Gathered.Concat(Balance.Goods).ToArray() : Balance.Gathered;
        /// <summary>How many hands the workshops take from all other work.</summary>
        [Unsaved] float crafts;
        /// <summary>How many people should make this good right now.</summary>
        float Crafters(ResourceKind good)
        {
            if (!game.Setup.Goods || !Me.Knows(good) || Me.MealsLeft(ResourceKind.Food) < 3 || Me.MealsLeft(ResourceKind.Water) < 3) return 0; int places = 0; foreach (var b in Me.Buildings) if (b.Complete && b.Info.Makes == good) places += b.Source.Slots; if (places == 0) return 0;
            float need = Me.GoodNeed(good), meals = need > 0 ? Me.Stock[good] / need : 99; if (meals > 9) return 0; const float home = .6f; // the rest of the time they carry it home
            var better = good switch { ResourceKind.Bread => Stat.Baking, ResourceKind.Drink => Stat.Brewing, _ => Stat.Weaving }; float each = Balance.MakingRate(good) * Mathf.Pow(Balance.AgeWorkRate, (int)Me.Age) * Me.Of(Stat.Work) * Me.Of(better) * Me.Handicap * home;
            return Mathf.Min(places, need / Balance.MealSeconds / each * (meals > 5 ? .6f : meals < 1.5f ? 1.5f : 1.1f));
        }
        void Plan() { crafts = 0; if (game.Setup.Goods) foreach (var k in Balance.Goods) crafts += Crafters(k); }
        /// <summary>Taverns are needed where the houses are: another one, while a good part of the town still gets nothing to drink.</summary>
        int Taverns => 1 + (Me.People > 45 && Count(BuildingKind.Tavern) > 0 && Me.Reached < .62f ? Count(BuildingKind.Tavern) : 0);
        /// <summary>A place in the middle of houses that have no tavern yet.</summary>
        bool PlaceTavern()
        {
            var info = Balance.Buildings[BuildingKind.Tavern]; if (!Affords(info.Cost)) return false; float reach = Me.TavernReach; var homes = Me.Buildings.Where(b => b.Complete && b.Info.Housing > 0).ToList(); if (homes.Count == 0) return false; var taverns = Me.Buildings.Where(b => b.Info.Serves > 0).ToList();
            var dry = homes.Where(h => taverns.All(t => Game.Flat(t.transform.position, h.transform.position) > reach)).ToList(); if (dry.Count == 0) return false; Vector3 best = default; int most = 0; for (int i = 0; i < 40; i++)
            {
                var h = dry[random.Next(dry.Count)]; float a = Range(0, 6.28f); var p = game.Map.OnGround(h.transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Range(13, 36)); int n = dry.Count(d => Game.Flat(d.transform.position, p) < reach); if (n <= most || OnRing(p, info.Radius) || !AtHome(p) || !game.CanPlace(Me, BuildingKind.Tavern, p, Look(p), out _)) continue; most = n; best = p;
            }
            return most > 0 && TryPut(BuildingKind.Tavern, best, Look(best));
        }
    }
}
