using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What an area around a building means.</summary>
    public enum Zone { Arrows, Weapon, Healing, Repairs, Trees, Water, Hunting, Sight, Tavern }

    /// <summary>How far something reaches. Near: closer than that it cannot shoot. Walls: measured from the walls of the building, not from its middle.</summary>
    public readonly struct Area
    {
        public readonly Zone Zone; public readonly float Far, Near; public readonly bool Walls;
        public Area(Zone zone, float far, float near = 0, bool walls = false) { Zone = zone; Far = far; Near = near; Walls = walls; }
        /// <summary>A few words for the panel. Weapons and arrows have their own line there.</summary>
        public string Text => Zone switch { Zone.Healing => $"Heals people within {Far:0} m", Zone.Repairs => $"Repairs siege weapons within {Far:0} m", Zone.Trees => $"Plants within {Far:0} m", Zone.Hunting => $"Hunters look within {Far:0} m", Zone.Sight => $"Sees {Far:0} m far", Zone.Tavern => $"Serves houses within {Far:0} m", _ => null };
    }

    public sealed partial class Building
    {
        /// <summary>The forester plants and counts trees this far around.</summary>
        public const float TreeRange = 27;
        static int ArrowsOf(BuildingKind kind, Player p) => Balance.Buildings[kind].Arrows + (kind == BuildingKind.Hearth ? (int)p.Of(Stat.HearthArrows) : kind == BuildingKind.Lookout ? (int)p.Of(Stat.LookoutArrows) : 0);
        /// <summary>How far the arrows of a building fly, measured from its walls.</summary>
        public static float ArrowReach(BuildingKind kind) => Balance.ArrowRange + (Balance.Buildings[kind].Part == WallPart.Tower || kind == BuildingKind.Castle ? 8 : 0);

        /// <summary>Everything that a building of this kind reaches. It also answers for buildings that are only planned (b is null) or not finished: then for the day they are.</summary>
        public static void AreasOf(BuildingKind kind, Player p, Building b, List<Area> into)
        {
            var i = Balance.Buildings[kind]; into.Clear(); if (i.Arm is { } a) into.Add(new Area(Zone.Weapon, a.Range, a.Near)); else if (ArrowsOf(kind, p) > 0) into.Add(new Area(Zone.Arrows, ArrowReach(kind), walls: true));
            else if (b && b.Guards.Count > 0) { float far = 0; foreach (var g in b.Guards) if (g.Here() && g.OnTop) far = Mathf.Max(far, g.Reach); if (far > 6) into.Add(new Area(Zone.Arrows, far, walls: true)); } // the archers on a wall
            if (i.HealRadius > 0) into.Add(new Area(kind == BuildingKind.SiegeWorkshop ? Zone.Repairs : Zone.Healing, i.HealRadius, walls: true)); if (kind == BuildingKind.ForesterLodge) into.Add(new Area(Zone.Trees, TreeRange)); if (kind == BuildingKind.Well) into.Add(new Area(Zone.Water, Game.WellArea(p))); if (i.Serves > 0) into.Add(new Area(Zone.Tavern, p.TavernReach));
            if (kind == BuildingKind.HunterLodge) into.Add(new Area(Zone.Hunting, Balance.PreyRange)); if (kind == BuildingKind.Lookout || i.Sight > 150) into.Add(new Area(Zone.Sight, i.Sight * (kind == BuildingKind.Lookout ? p.Of(Stat.LookoutSight) : 1)));
        }
    }
}
