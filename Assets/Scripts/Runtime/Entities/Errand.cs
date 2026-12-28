using UnityEngine;

namespace HearthAndDominion
{
    public enum Deed { Walk, Attack, Board, Land, Unload, Gather, Work, Return, Fetch, Heal, Pray, Man, Douse, Resume }

    /// <summary>One order: what to do, where, and with whom. It can wait in a queue and in a saved game.</summary>
    public sealed partial class Errand
    {
        public Deed Deed; public Vector3 At; public string Text; public Entity Who; public ResourceNode Node; public ResourceKind Kind; public Relic Relic;
        /// <summary>For walks: attack on the way, and march at the speed of the slowest.</summary>
        public bool Fight; public float? Pace;
        /// <summary>It stood in the queue, so nobody has prepared anything for it.</summary>
        public bool Waited;

        /// <summary>False when the order makes no sense any more.</summary>
        public bool Start(Unit u, Game game)
        {
            switch (Deed)
            {
                case Deed.Walk: if (u is Fighter f) { if (Fight) f.AttackMove(At); else f.MoveTo(At); } else if (u is Villager v) v.MoveTo(At); else if (u is Monk m) m.MoveTo(At); u.Pace = Pace; return true;
                case Deed.Attack: return Attack(u);
                case Deed.Board: if (Who is not Ship boat || !boat.Here() || !u.Board(boat)) return false; if (Waited && boat.IsIdle) boat.Approach(u.transform.position); return true;
                case Deed.Land: return u is Ship s && s.Land(At);
                case Deed.Unload: return u is Ship c && c.Unload(Who as Building);
                case Deed.Gather: return u is Villager g && g.Gather(Node ? Node : game.FindNode(u.Owner, Kind, At, 60, null, g.IsHunter));
                case Deed.Work: return u is Villager w && Work(w, Who as Building);
                case Deed.Return: if (u is not Villager r) return false; r.ReturnLoad(); return r.Carrying > 0;
                case Deed.Fetch: if (u is not Monk p || !Relic || Relic.Carrier || Relic.Home) return false; p.Fetch(Relic); return true;
                case Deed.Heal: if (u is not Monk h || Who is not Unit hurt || !hurt.Here()) return false; h.HealUnit(hurt); return true;
                case Deed.Pray: return Who is Building temple && (u is Monk o ? o.Carrying ? o.BringRelic(temple) : o.Pray(temple) : u is Villager lay && lay.Pray(temple));
                case Deed.Resume: return u is Villager back && back.Rise();
                case Deed.Man: return Who is Building wall && (u is Villager bow ? bow.Guard(wall) : u.Man(wall));
                case Deed.Douse: return u.Douse(Who as Building, true);
                default: return false;
            }
        }
        bool Attack(Unit u)
        {
            if (!Who) return false; if (u is Monk m) return Who is Unit sinner && m.Convert(sinner); if (u is Villager v && Who is Animal prey) { v.Hunt(prey); return true; }
            if (!Who.Here()) return false; if (u is Fighter f) f.Assault(Who); else if (u is Villager w) w.Fight(Who); return true;
        }
        /// <summary>Builds or repairs, and works there once it stands.</summary>
        static bool Work(Villager v, Building b) { if (!b.Here()) return false; if (b.Burning) return v.Douse(b, true); if (b.Complete && b.Life >= 1) return b.Source ? v.Gather(b.Source) : v.Tend(b); v.Build(b); return v.Task == VillagerTask.Building; }
    }
}
