using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>How the rival keeps its town from burning: wells all over it, on good ground, with people at each of them, and helping hands for every fire.</summary>
    public sealed partial class ComputerPlayer
    {
        /// <summary>From the Settlement Age on every part of the town should lie close to a well. Before that, one well is enough.</summary>
        bool Guards => Me.Age >= Age.Settlement && Me.VillagerCount > 12;
        /// <summary>How much it hurts when this burns down.</summary>
        static int Worth(Building b) => b.IsWall && b.Info.Closes ? 0 : b.Info.Landmark ? 4 : b.Kind is BuildingKind.Storehouse or BuildingKind.FisherHut or BuildingKind.HunterLodge or BuildingKind.Well ? 1 : 2;
        /// <summary>Digs a well when there is too little water, or when a part of the town lies too far from all the others.</summary>
        bool Dig()
        {
            int wells = Count(BuildingKind.Well); bool thirsty = wells < 1 + Me.People / (game.Setup.Winters ? 34 : 45); if (!thirsty && (!Guards || wells >= 2 + (int)Me.Age + Me.Buildings.Count(b => !b.Info.Closes) / 22)) return false; var info = Balance.Buildings[BuildingKind.Well]; if (thirsty ? !Me.Stock.Has(info.Cost) || Me.VillagerCount == 0 : !Affords(info.Cost)) return thirsty;
            var bare = Guards ? Me.Buildings.Where(b => Worth(b) > 0 && !Game.HasWell(Me, b.transform.position) && AtHome(b.transform.position)).ToList() : new(); if (!thirsty && bare.Sum(Worth) < 3) return false;
            float area = Game.WellArea(Me) - 4, bs = float.MinValue; Vector3 best = default; bool found = false; for (int i = 0; i < 60; i++)
            {
                float a = Range(0, Mathf.PI * 2); var mid = bare.Count > 0 && i % 4 > 0 ? bare[random.Next(bare.Count)].transform.position : Me.Home.transform.position; var p = game.Map.OnGround(mid + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (mid == Me.Home.transform.position ? Range(19, 48) : Range(8, 34)));
                if (OnRing(p, info.Radius) || !Within(p) || !game.CanPlace(Me, BuildingKind.Well, p, Look(p), out _)) continue; float score = game.Map.WellAt(p) * 14 + bare.Where(b => Game.Flat(b.transform.position, p) < area).Sum(Worth) * 1.5f - Game.Flat(p, Me.Home.transform.position) * (thirsty ? .22f : .06f); if (score > bs) { bs = score; best = p; found = true; }
            }
            return found && TryPut(BuildingKind.Well, best, Look(best));
        }

        /// <summary>From the first age with burning arrows on, somebody stays at every well.</summary>
        bool Watches => Guards && (Me.Age >= Age.Stronghold || Foes.Any(p => p.Age >= Age.Stronghold));
        /// <summary>May this villager leave for other work? Those who guard a well stay there.</summary>
        bool Spare(Villager v) => !Watches || v.GatheringKind != ResourceKind.Water || Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Well && b.Complete && b.Source.Crew.Contains(v)) is not { } well || well.Source.Crew.Count() > 1;
        /// <summary>Sends someone to a well where nobody draws water.</summary>
        void Watch()
        {
            if (!Watches) return; var well = Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Well && b.Complete && !b.CutOff && !b.Source.Crew.Any() && AtHome(b.transform.position)); if (!well) return;
            Me.Villagers.Where(v => v.Present && !v.IsHunter && v.Task is VillagerTask.Idle or VillagerTask.Gathering && v.Carrying < 3 && Spare(v) && game.SameShore(v.transform.position, well.transform.position)).OrderBy(v => Game.Flat(v.transform.position, well.transform.position) - (v.GatheringKind == ResourceKind.Water ? 40 : 0)).FirstOrDefault()?.Gather(well.Source);
        }

        /// <summary>Everyone close by runs for water, soldiers without work as well. While enemies stand around the fire, nobody is sent there.</summary>
        void Extinguish()
        {
            foreach (var b in Me.Buildings.Where(b => b.Burning && !b.CutOff).OrderByDescending(Worth).ToList())
            {
                if (b.Besieged) { foreach (var u in b.Helpers.ToList()) if (u is Villager v && v.Summoned) v.Stop(); continue; } if (!Game.HasWater(Me)) return; int wanted = Mathf.RoundToInt(Mathf.Clamp(2 + b.Fire * .5f, 3, 8) * (level == Difficulty.Easy ? .6f : 1)) - b.Helpers.Count; if (wanted <= 0) continue;
                foreach (var u in Me.Entities.OfType<Unit>().Where(u => u.CanDouse && u.Rested && u.Present && !u.Dousing && !u.Bound && !u.IsBoarding && (u is Villager v ? v.Task is VillagerTask.Idle or VillagerTask.Gathering or VillagerTask.Building : u is Soldier { IsIdle: true } s && !force.Contains(s)) && game.SameShore(u.transform.position, b.transform.position)).OrderBy(u => Game.Flat(u.transform.position, b.transform.position)).Take(wanted).ToList()) if (Game.Flat(u.transform.position, b.transform.position) < 130) u.Douse(b, true);
            }
        }
    }
}
