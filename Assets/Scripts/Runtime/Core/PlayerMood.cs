using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// How a people feels, from 0 to 100. Bread, drinks and cloth lift the mood, winters, hunger and the dead push it down. Happy people work faster, and others come to live with them. Unhappy people get slow, and in the end they leave.
    /// It always moves slowly towards the sum of all reasons, so there is time to do something about it.
    /// </summary>
    public sealed partial class Player
    {
        /// <summary>One reason to feel good or bad. Icon: a picture of the display.</summary>
        public readonly struct Feeling { public readonly string Icon, Text; public readonly float Points; public Feeling(string icon, string text, float points) { Icon = icon; Text = text; Points = points; } }

        /// <summary>The mood right now.</summary>
        public float Spirits { get; private set; } = Balance.PlainMood;
        /// <summary>Where the mood goes, if nothing changes.</summary>
        [field: Unsaved] public float Leaning { get; private set; } = Balance.PlainMood;
        /// <summary>For the dead and for lost houses. It passes with time.</summary>
        public float Grief { get; private set; }
        readonly float[] served = new float[3]; float comes, goes, told = -999; int level; [Unsaved] float since; [Unsaved] readonly List<Feeling> feelings = new();
        /// <summary>Animals have no mood, and neither have people in matches from before there were goods.</summary>
        public bool Cares => Civ != null && game.Setup.Goods;
        /// <summary>The part of all people who had this good with their last meal.</summary>
        public float Served(ResourceKind good) => served[good - ResourceKind.Bread];
        public bool Knows(ResourceKind good) => Age >= Balance.AgeOf(good);
        /// <summary>People have had it for a whole age, and are not happy without it any more.</summary>
        public bool Expects(ResourceKind good) => Age > Balance.AgeOf(good);
        public float MoodRate => Cares ? Balance.WorkIn(Spirits) : 1;

        // ---------- goods ----------
        /// <summary>What everybody together would like to have at a meal.</summary>
        float Wished(ResourceKind good) => People * Balance.PerMeal(good);
        /// <summary>What goes out of the store at a meal. Only those who live close to a tavern get something to drink.</summary>
        public float GoodNeed(ResourceKind good) => !Cares || !Knows(good) ? 0 : Wished(good) * (good == ResourceKind.Drink ? Reached : 1);
        public float TavernReach => Balance.TavernRange + Of(Stat.TavernArea);
        /// <summary>The part of all beds that are close enough to a tavern.</summary>
        public float Reached
        {
            get
            {
                float all = 0, near = 0; foreach (var b in Buildings) { if (!b.Complete || Beds(b) is not (> 0 and var beds)) continue; all += beds; foreach (var t in Buildings) if (t.Complete && t.Info.Serves > 0 && Game.Flat(t.transform.position, b.transform.position) <= TavernReach) { near += beds; break; } } return all > 0 ? near / all : 0;
            }
        }
        /// <summary>Everyone takes what there is.</summary>
        void Share()
        {
            if (!Cares) return; foreach (var k in Balance.Goods) { float wished = Wished(k), had = Mathf.Min(GoodNeed(k), Stock[k]); Stock.Consume(k, had); served[k - ResourceKind.Bread] = wished > 0 ? Mathf.Clamp01(had / wished) : 0; }
        }
        /// <summary>A workshop needs something from the store. It leaves enough there for the next two meals.</summary>
        float Spare(ResourceKind k) => Mathf.Max(0, Stock[k] - MealNeed(k) * Balance.WorkshopLeaves);
        public bool Supplies(ResourceKind good) => Balance.MadeFrom(good) is not { } from || Spare(from.Kind) > .5f;
        /// <summary>Takes what is needed to make so much of a good, and says how much of it can be made.</summary>
        public float Supply(ResourceKind good, float wanted)
        {
            if (Balance.MadeFrom(good) is not { } from) return wanted; float use = Mathf.Min(wanted * from.Each, Spare(from.Kind)); Stock.Consume(from.Kind, use); return use / from.Each;
        }

        // ---------- mood ----------
        public void Mourn(Entity e) { if (Cares) Grief = Mathf.Min(Balance.MostGrief, Grief + (e is Building b ? b.IsWall ? 0 : Balance.RuinHurts : e is Unit u ? Balance.DeathHurts * u.Info.People : 0)); }
        /// <summary>Every reason that counts right now, the everyday life first.</summary>
        public IReadOnlyList<Feeling> Feelings()
        {
            feelings.Clear(); void Say(string icon, string text, float points) { if (Mathf.Abs(points) >= .5f) feelings.Add(new Feeling("icon-" + icon, text, points)); } Say("house", "Everyday life", Balance.PlainMood);
            foreach (var k in Balance.Goods)
            {
                if (!Knows(k)) continue; float s = Served(k), points = s * Balance.GoodCheers - (Expects(k) ? (1 - s) * Balance.GoodMissed : 0); string name = Balance.NameOf(k, Civ), icon = Balance.IconOf(k, Civ)[5..], some = $"{Mathf.RoundToInt(s * 100)}%"; Say(icon, s > .99f ? k switch { ResourceKind.Bread => "Bread on every table", ResourceKind.Drink => $"{char.ToUpper(name[0])}{name[1..]} for everyone", _ => "Warm clothes for everyone" } : s > .01f ? k == ResourceKind.Cloth ? $"Warm clothes for {some}" : $"{char.ToUpper(name[0])}{name[1..]} for {some}" : k == ResourceKind.Cloth ? "Old and thin clothes" : $"No {name}, and people miss it", points);
            }
            if (Of(Stat.Cheer) > 0) Say("minstrels", "Music in the taverns", HasComplete(BuildingKind.Tavern) ? Of(Stat.Cheer) : 0); if (Patrons > 0) Say(Civ.Patrons[Patrons - 1].Icon[5..], Patrons == 1 ? $"{Civ.Patrons[0].Name} is with them" : $"{Patrons} patrons are with them", Patrons * Balance.PatronCheers);
            int marks = 0; foreach (var b in Buildings) if (b.Complete && b.Info.Landmark) marks++; if (marks > 0) Say("landmarks", marks == 1 ? "Proud of a landmark" : $"Proud of {marks} landmarks", marks * Balance.LandmarkCheers);
            if (People > Balance.SmallTown) Say("crowd", $"Crowded: {People} people", -(People - Balance.SmallTown) / Balance.Crowd); if (People > Housing) Say("nobed", $"{People - Housing} without a bed", -Balance.NoBedHurts); if (game.WinterFor(this)) { bool warm = Served(ResourceKind.Cloth) > .5f; Say(game.Year.Great ? "greatwinter" : "winter", warm ? "Winter, but in warm clothes" : "Cold and dark winter days", -Balance.WinterMood(game.Year.Winter) * (1 - .5f * Served(ResourceKind.Cloth))); }
            if (Hungry) Say("food", "Hungry", -Balance.NeedHurts); if (Thirsty) Say("water", "Thirsty", -Balance.NeedHurts); if (Cold) Say("wood", "No fire at home", -Balance.NeedHurts); Say("grief", "Grief for the lost", -Grief); return feelings;
        }

        void TickMood(float dt)
        {
            if (!Cares || !Home || !Home.Complete || People == 0) return; Grief = Mathf.Max(0, Grief - dt / Balance.GriefSeconds); if ((since += dt) < 1) return; float t = since; since = 0;
            float goal = 0; foreach (var f in Feelings()) goal += f.Points; Leaning = Mathf.Clamp(goal, 0, 100); Spirits = Mathf.MoveTowards(Spirits, Leaning, Balance.MoodMoves * t); Judge();
            if (Spirits >= Balance.Joy && !Hungry && !Thirsty && !Cold && VillagerCount < Balance.Settlers && People + Waiting < Housing) { if ((comes += t / Balance.NextSettler(Spirits)) >= 1) { comes = 0; game.Welcome(this); } } else comes = Mathf.Max(0, comes - t / 60);
            if (Spirits < Balance.Anger && VillagerCount > Balance.Loyal) { if ((goes += t / Balance.StaySeconds) >= 1) { goes = 0; game.Part(this); } } else goes = Mathf.Max(0, goes - t / 60);
        }
        /// <summary>Those who are being trained have a bed already.</summary>
        int Waiting { get { int n = 0; foreach (var b in Buildings) foreach (var q in b.Queue) n += Info(q).People; return n; } }
        /// <summary>Says when the mood has changed for good or bad. A little to and fro is not worth a word.</summary>
        void Judge()
        {
            int now = Spirits >= Balance.Joy ? 1 : Spirits < Balance.Anger ? -2 : Spirits < Balance.Fine ? -1 : 0; if (level == 1 && Spirits > Balance.Joy - 5) now = 1; if (level == -1 && Spirits >= Balance.Anger && Spirits < Balance.Fine + 5) now = -1; if (level == -2 && Spirits < Balance.Anger + 5) now = -2; if (now == level) return; bool worse = now < level; level = now; if (this == game.Human) Sounds.Mood(now, worse);
            if (now == 1) game.Notify(this, "Your people are happy. They work faster, and others come to live with you as long as there are free beds."); else if (now == -1 && worse) game.Notify(this, "Your people are unhappy and work more slowly. Point at the mood at the top to see why."); else if (now == -2) game.Notify(this, "Your people have had enough. If nothing changes, they leave.");
        }
        /// <summary>A word for a mood.</summary>
        public static string MoodName(float mood) => mood >= 85 ? "Cheerful" : mood >= Balance.Joy ? "Happy" : mood >= Balance.Fine ? "Content" : mood >= Balance.Anger ? "Unhappy" : "Angry";
        /// <summary>One message about newcomers, or about those who leave, is enough for a while.</summary>
        internal bool Tells(float pause) { if (game.Clock - told < pause) return false; told = game.Clock; return true; }
        internal void Told(float mood, float grief, float bread, float drink, float cloth) { Spirits = mood; Grief = grief; served[0] = bread; served[1] = drink; served[2] = cloth; if (!Cares || !Home) return; float goal = 0; foreach (var f in Feelings()) goal += f.Points; Leaning = Mathf.Clamp(goal, 0, 100); Judge(); }
    }
}
