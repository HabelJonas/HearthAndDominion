using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>People who come to live in a happy town, and people who leave an unhappy one. They arrive and go over the beach.</summary>
    public sealed partial class Game
    {
        /// <summary>A beach that one can walk to from the Hearth, not too close and not too far. If there is none, the door of the Hearth.</summary>
        Vector3 Beach(Building home)
        {
            var from = home.transform.position; int first = random.Next(24); for (int i = 0; i < 48; i++)
            {
                float a = (first + i * 5 % 24) * Mathf.PI / 12, d = 26 + i / 24 * 22 + i % 3 * 4; if (!Map.Nav.NearestShore(from + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (d + 10), 30, out var p)) continue; p = Map.OnGround(p); float far = Flat(p, from);
                if (far < 20 || far > 75 || p.y > 2.2f || !Map.Nav.IsWalkable(p, home.Owner.Index) || !SameShore(p, home.Doorstep) || !(Map.Nav.FindPath(p, home.Doorstep, false, trial, null, .8f, home.Owner.Index) && Map.Nav.Arrives)) continue; return p;
            }
            return home.Doorstep;
        }
        [Unsaved] readonly System.Collections.Generic.List<Vector3> trial = new();

        /// <summary>Somebody has heard how well people live here, and stays.</summary>
        internal void Welcome(Player p)
        {
            var home = p.Home; if (!home) return; var at = Beach(home); var v = (Villager)SpawnUnit(p, UnitKind.Villager, at); v.transform.rotation = Quaternion.LookRotation(home.Doorstep - at == Vector3.zero ? Vector3.forward : Vector3.Scale(home.Doorstep - at, new Vector3(1, 0, 1))); home.Receive(v);
            if (p.Tells(90)) Notify(p, "Newcomers have come ashore. They have heard how well one lives with your people.");
        }
        /// <summary>One of the villagers has had enough and goes down to the beach. The closest to it goes first.</summary>
        internal void Part(Player p)
        {
            var home = p.Home; if (!home) return; var beach = Beach(home); Villager who = null; float best = float.MaxValue; foreach (var e in p.Entities)
            {
                if (e is not Villager { Present: true, IsBoarding: false, IsHunter: false } v || v.IsLeaving) continue; float d = Flat(v.transform.position, beach) + (v.Task == VillagerTask.Building ? 40 : 0) - (v.IsIdle ? 60 : 0); if (d < best) { best = d; who = v; }
            }
            if (!who || !who.Depart(beach)) return; if (p.Tells(60)) Notify(p, "One of your villagers leaves. More will follow, until your people feel better.");
        }
    }
}
