using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// What heaven gives to a people that prays. Prayers bring faith, which pays for blessings. And while enough people pray, one patron after the other helps everyone.
    /// It comes slowly and goes even more slowly, so nothing is lost when people leave the church for a moment.
    /// </summary>
    public sealed partial class Player
    {
        /// <summary>From 0 to 3, one step for every patron. A patron comes when the step is full, and leaves only when it is empty again.</summary>
        public float Grace { get; private set; }
        /// <summary>How many patrons help right now.</summary>
        public int Patrons { get; private set; }
        float mending;

        /// <summary>How many prayers rise up now: a villager counts once, a monk three times. Coming: also those who are on the way.</summary>
        public int Prayers(bool coming = false) { int n = 0; foreach (var e in Entities) if (e is Building { Complete: true, Alive: true } b && b.Info.Prayers) n += b.Prayers(coming); return n; }
        /// <summary>For how many patrons that many prayers are enough.</summary>
        public int PatronsFor(int prayers) { int n = 0, people = People; while (n < Balance.Patrons && prayers >= Balance.PrayersFor(n + 1, people)) n++; return n; }
        /// <summary>All the faith that comes in, in one second.</summary>
        public float FaithRate { get { float f = 0; foreach (var e in Entities) if (e is Building { Complete: true, Alive: true } b) f += b.FaithRate; return f; } }

        void TickGrace(float dt)
        {
            int goal = PatronsFor(Prayers()), helping = Patrons; Grace = Mathf.MoveTowards(Grace, goal, dt / (goal > Grace ? Balance.GraceComes : Balance.GraceGoes)); while (Grace >= helping + 1) helping++; while (Grace <= helping - 1) helping--; Turn(helping);
            if (Of(Stat.Mending) <= 0 || (mending += dt) < 1) return; foreach (var e in Entities) if (e is Unit { Present: true, Life: < 1 } u && u.Class is not (UnitClass.Ship or UnitClass.Siege) && game.Clock - u.HurtAt > 6) u.Heal(Of(Stat.Mending) * mending); mending = 0;
        }
        /// <summary>A patron begins to help, or turns away.</summary>
        void Turn(int helping)
        {
            if (helping == Patrons) return; bool more = helping > Patrons; Patrons = helping; Recount(); var who = Civ.Patrons[more ? Patrons - 1 : Patrons]; game.Notify(this, more ? $"{who.Name} hears your prayers. {who.Text}" : $"{who.Name} turns away. Too few of your people pray."); if (!more) return;
            foreach (var e in Entities) if (e.Shown && (e is Unit { Present: true } || e is Building { Info: { Prayers: true } })) game.Effects.Rise(e.transform.position + Vector3.up * (e is Building b ? b.Height : 1.5f), new Color(1, .84f, .45f), e is Building ? 12 : 3); if (this == game.Human) Sounds.Patron(this);
        }
        internal void Told(float grace, int helping) { Grace = grace; Turn(helping); }
    }
}
