using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>In a match of several peoples the war goes on after one of them is beaten. Soldiers who are left on that shore would stand there for ever, so a free ship brings them home for the next attack.</summary>
    public sealed partial class ComputerPlayer
    {
        Ship ferry; float ferried;
        IEnumerable<Soldier> Stranded => Me.Soldiers.Where(s => s.Present && s.IsIdle && !s.Bound && !force.Contains(s) && !game.SameLand(s.transform.position, Me.Home.Doorstep) && !Foe.Buildings.Any(b => Joined(b.transform.position, s.transform.position)));

        void BringHome()
        {
            if (game.Players.Count < 3 || !Me.Home) return; if (ferry && (!ferry.Here() || ferry.Stuck)) ferry = null;
            if (!ferry)
            {
                if (stage != Stage.Home || (int)since % 10 != 0) return; var left = Stranded.ToList(); if (left.Count == 0) return; ferry = Me.Ships.FirstOrDefault(s => s.Kind == UnitKind.Transport && s.Passengers.Count == 0 && !s.IsMoving && !s.Stuck); if (!ferry) return;
                ferried = 0; int seats = ferry.Info.Cargo; var at = left[0].transform.position; ferry.Forget(); ferry.Approach(at); foreach (var s in left.OrderBy(s => Game.Flat(s.transform.position, at))) if (seats >= s.Info.People && Game.Flat(s.transform.position, at) < 90) { seats -= s.Info.People; s.Board(ferry); } return;
            }
            ferried += 1; bool coming = Me.Soldiers.Any(s => s.IsBoarding && !force.Contains(s)); if (ferry.Passengers.Count > 0) { if ((!coming || ferried > 110) && !ferry.IsLanding && !ferry.IsMoving) ferry.Land(Muster()); } else if (ferried > 150 || !coming && ferried > 6) ferry = null;
        }
    }
}
