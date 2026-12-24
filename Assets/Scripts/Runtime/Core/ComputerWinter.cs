using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>How the rival lives through the winters: it fills its stores in autumn, sows nothing while the fields rest, marches over the ice when that holds long enough, and is off it before it breaks.</summary>
    public sealed partial class ComputerPlayer
    {
        Year Year => game.Year;
        /// <summary>From this many seconds before a winter on it stores what the winter takes.</summary>
        const float Ahead = 230;
        /// <summary>What should lie in store for the meals to come.</summary>
        float Store(ResourceKind k)
        {
            float always = Me.MealNeed(k) * 5; if (!game.Setup.Winters || !Year.IsWinter && Year.Left > Ahead) return always; float need = game.Takes(Me, k);
            return Mathf.Max(always, k switch { ResourceKind.Food => need * 1.2f, ResourceKind.Water => need * (Year.Winter > 1 ? .8f : .5f), _ => need * (Year.Winter == Balance.Winters ? 1.6f : 1.2f) });
        }
        /// <summary>What nobody spends on troops or houses while it is cold: the next meals.</summary>
        float Kept(ResourceKind k) => Year.IsWinter ? Me.MealNeed(k) * 3 : Year.Season == Season.Autumn ? Store(k) * .35f : 0;
        /// <summary>A new field pays off only when there is time to work it.</summary>
        bool Sows => !Year.IsWinter && (Year.Winter == 0 || Year.Left > 100) || Year.IsWinter && Year.Left < 40;
        /// <summary>While the ice holds, and shortly before, a new ship would only lie in the harbour.</summary>
        bool Sails => !Year.Holds && (Year.Winter < 2 || Year.IsWinter && Year.Left < 60 || !Year.IsWinter && Year.Left > 90);
        /// <summary>A mild time is worth the most when the stores run low, and when it is long enough before spring.</summary>
        bool Freezes => game.WinterFor(Me) && Year.Passed > 25 && Year.Left > 50 && (Me.MealsLeft(ResourceKind.Food) < 6 || Me.MealsLeft(ResourceKind.Water) < 3 || Me.MealsLeft(ResourceKind.Wood) < 2);

        // ---------- over the ice ----------
        /// <summary>The ice cracks. From now on nobody steps on it any more.</summary>
        bool Cracks => Year.Thin > 0 && Year.Adrift <= 0 && Year.Winter > 1;
        /// <summary>Are these two places joined, by land or by ice that still holds for a while?</summary>
        bool Joined(Vector3 a, Vector3 b) => Cracks ? game.SameShore(a, b) : game.SameLand(a, b);
        /// <summary>The same island as the Hearth, without any ice between.</summary>
        bool AtHome(Vector3 p) => game.SameShore(p, Me.Home.Doorstep);
        const float March = 5.2f;
        /// <summary>The frozen sea is a way to the enemy, and it holds long enough to get there.</summary>
        bool OverIce => Foe.Home && game.Map.Nav.Frozen && !Cracks && !game.SameShore(Foe.Home.Doorstep, Me.Home.Doorstep) && game.SameLand(Foe.Home.Doorstep, Me.Home.Doorstep) && (Year.Great || Game.Flat(Foe.Home.Doorstep, Me.Home.Doorstep) * 1.25f / March < Year.Left - 6);
        bool wasFrozen;
        /// <summary>Everyone on thin ice goes to the closest shore, whatever they were doing. Those who are back on their own island after it has broken stay there.</summary>
        void MindTheIce()
        {
            if (Cracks) foreach (var e in Me.Entities) if (e is Unit { Present: true } u and not Ship && game.OnIce(u.transform.position) && game.Map.Nav.NearestShore(u.transform.position, 300, out var shore)) { if (u is Villager v) v.MoveTo(shore); else if (u is Fighter f) f.MoveTo(shore); else if (u is Monk m) m.MoveTo(shore); }
            bool frozen = game.Map.Nav.Frozen; if (wasFrozen && !frozen && Foe.Home && !game.SameLand(Foe.Home.Doorstep, Me.Home.Doorstep)) { force.RemoveAll(s => s.Present && AtHome(s.transform.position)); sent = force.Count; } wasFrozen = frozen;
            foreach (var s in Me.Ships) if (s.Stuck && s.Passengers.Count > 0 && !s.IsLanding && s.CanLand(Muster())) s.Land(stage == Stage.Sailing && convoy.Contains(s) && s.CanLand(Landing()) ? Landing() : Muster()); // whoever sits in a ship that is stuck gets out
        }
    }
}
