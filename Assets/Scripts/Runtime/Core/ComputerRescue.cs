using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Walls, houses and cliffs together sometimes close a yard with people in it. The rival looks after its people one after the other, and lets out whoever finds no way home.</summary>
    public sealed partial class ComputerPlayer
    {
        int asked; float torn = -99;
        /// <summary>How often somebody had to be let out.</summary>
        public int Rescues { get; private set; }

        /// <summary>Two people every second, so that even in a big town nobody waits for long.</summary>
        void Rescue()
        {
            if (!Me.Home || !Me.Home.Complete) return; var home = Door(); var all = Me.Entities.Where(e => e is Unit { Present: true } u and not Ship && !u.OnTop && !u.Climbs && game.SameShore(u.transform.position, home)).ToList(); if (all.Count == 0) return;
            for (int i = 0; i < 2; i++) { var who = (Unit)all[asked++ % all.Count]; if (Way(who.transform.position, home)) continue; LetOut(who, home); return; }
        }

        /// <summary>The doorstep, or the closest open place if a steep bank lies there. Otherwise everybody would count as shut in, and buildings would be torn down for nothing.</summary>
        Vector3 Door() { var d = Me.Home.Doorstep; return game.Map.Nav.IsWalkable(d, Me.Index) || !game.Map.Nav.Nearest(d, false, 16, out var p, Me.Index) ? d : game.Map.OnGround(p); }

        /// <summary>First a gate or a hole in the wall beside them. When no wall can be opened, the cheapest building around them has to go that would give them their way back.</summary>
        void LetOut(Unit who, Vector3 home)
        {
            var lost = who.transform.position; var site = Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Gate && !b.Complete && !b.CutOff && b.Foot.Distance(lost) < 80); if (site) { if (site.Builders == 0) Send(site, 3); return; } // a gate for them is on its way
            if (OpenWall(lost, home, p => Way(lost, p))) { Rescues++; return; }
            if (game.Clock - torn < 6) return; torn = game.Clock; if (game.Map.Nav.Fence(lost, Me.Index) is not { } fence) return; if (fence.Count == 0) { if (game.Map.Nav.Beyond(lost, home, Me.Index, out var outside)) { who.Scramble(outside); Rescues++; } torn = -99; return; } // nothing but steep ground around them: they climb over it
            float Worth(Building b) => b.Info.Cost.Wood + b.Info.Cost.Stone + b.Info.Cost.Gold * 1.5f + (b.Info.Part == WallPart.Gate ? 9999 : 0);
            var around = Me.Buildings.Where(b => b != Me.Home && !b.Info.Landmark && b.Kind != BuildingKind.Hearth && fence.Exists(b.Is)).OrderBy(Worth).ToList(); foreach (var b in around) { b.Fence(false); bool free = Way(lost, home); b.Fence(true); if (free) { Leave(b); Rescues++; return; } }
            if (around.OrderBy(b => b.Info.Part == WallPart.Piece ? 0 : 1).FirstOrDefault(b => b.Info.Part is WallPart.Piece or WallPart.Tower) is { } wall) { Leave(wall); Rescues++; } // one yard lies inside another: the next one comes later
        }

        /// <summary>Opens a piece of the wall that has home on one side and the lost ones on the other.</summary>
        bool OpenWall(Vector3 lost, Vector3 home, System.Func<Vector3, bool> meets)
        {
            foreach (var w in Me.Buildings.Where(b => b.Info.Part == WallPart.Piece).OrderBy(b => b.Foot.Distance(lost)).Take(24).ToList()) foreach (float far in Sides)
            {
                Vector3 p = w.Foot.Center + w.Foot.Forward * far, q = w.Foot.Center - w.Foot.Forward * far; if (!Free(p) || !Free(q)) continue; bool inside = Way(p, home); if (inside == Way(q, home) || !meets(inside ? q : p)) continue;
                var gate = Affords(InfoOf(BuildingKind.Gate).Cost) ? game.PlaceGate(Me, BuildingKind.Gate, w.transform.position, Outward(w.transform.position)) : null; if (gate) Send(gate, 3); else Leave(w); return true;
            }
            return false;
        }
        static readonly float[] Sides = { 5, 3 };
        /// <summary>Was something torn down here so that people get through?</summary>
        bool IsHole(Vector3 p, float room) => holes.Exists(h => Game.Flat(h, p) < room);
    }
}
