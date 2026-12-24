using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What a warning is about.</summary>
    public enum Peril { Enemies, Beasts, Fire }

    /// <summary>Fires in the towns: which wells protect a place, who hears of a fire, and where help is needed next.</summary>
    public sealed partial class Game
    {
        /// <summary>How far around their well people look after fires.</summary>
        public static float WellArea(Player p) => Balance.WellArea + p.Of(Stat.WellArea);
        /// <summary>Does this place lie in the area of a well? Wells that are still being dug count as well.</summary>
        public static bool HasWell(Player p, Vector3 at) { foreach (var b in p.Buildings) if (b.Kind == BuildingKind.Well && Flat(b.transform.position, at) <= WellArea(p)) return true; return false; }
        /// <summary>Is there a well to fetch water from?</summary>
        public static bool HasWater(Player p) { foreach (var b in p.Buildings) if (b.Kind == BuildingKind.Well && b.Complete) return true; return false; }
        /// <summary>The well with the shortest way from here over the well to the fire.</summary>
        public Building NearestWell(Player p, Vector3 from, Vector3 to)
        {
            Building best = null; float bd = float.MaxValue; foreach (var b in p.Buildings) { if (b.Kind != BuildingKind.Well || !b.Complete) continue; float d = Flat(from, b.transform.position) + Flat(b.transform.position, to); if (d < bd && SameShore(b.transform.position, to)) { bd = d; best = b; } } return best;
        }
        /// <summary>The fire that needs help most: a small one that is close by, so that at least that one is out soon.</summary>
        /// <param name="safe">Leaves out buildings with enemy soldiers close to them.</param>
        public Building NextFire(Player p, Vector3 near, float range, bool safe)
        {
            Building best = null; float bd = float.MaxValue; foreach (var b in p.Buildings) { if (!b.Burning || b.CutOff || b.Helpers.Count >= b.Fire + 2) continue; float far = Flat(b.transform.position, near), d = b.Fire + far / 8; if (far > range || d >= bd || safe && b.Besieged || !SameShore(b.transform.position, near)) continue; bd = d; best = b; } return best;
        }
        public static int Fires(Player p) { int n = 0; foreach (var b in p.Buildings) if (b.Burning) n++; return n; }
        public bool SoldiersNear(Building b, float range) { foreach (var p in Players) if (!p.Allied(b.Owner)) foreach (var e in p.Entities) if (e is Soldier { Present: true } s && b.Foot.Distance(s.transform.position) < range) return true; return false; }

        internal void Lit(Building b)
        {
            if (IsReplica || !b.Owner.IsHuman) return; int n = Fires(b.Owner); var at = b.transform.position; string text = $"{(n > 1 ? $"{n} of your buildings are" : $"Your {b.Title} is")} on fire! Send villagers with water."; ShowAlarm(b.Owner, at, text, Peril.Fire); Echo?.Alarm(b.Owner, at, text, Peril.Fire);
        }
        internal void PutOut(Building b) { if (Fires(b.Owner) == 0) Notify(b.Owner, "The fire is out."); }
    }
}
