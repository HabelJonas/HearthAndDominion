using System;
using System.IO;
using System.Linq;

namespace HearthAndDominion
{
    public enum Difficulty { Peaceful, Easy, Normal, Hard }

    /// <summary>What the player chose in the menu. It survives loading the scene again.</summary>
    public sealed class MatchSetup
    {
        public int Seed; public CivKind Human = CivKind.Germans, Rival = CivKind.Greeks; public Difficulty Difficulty = Difficulty.Normal; public bool ComputerControlsHuman;
        /// <summary>More peoples beside these two, all led by the computer. Games from before there could be more have none.</summary>
        public CivKind[] More { get => more ?? Array.Empty<CivKind>(); set => more = value; } CivKind[] more;
        /// <summary>Who stands on the side of the first people, one bit each. All others are their enemies, and fight each other as well unless they are in league.</summary>
        public int Friends; public bool Leagued;
        /// <summary>How wide the world is, and how many islands lie in it.</summary>
        public MapSize Size; public Isles Isles;
        public const int Most = 4;
        public int Peoples => 2 + More.Length; public CivKind CivOf(int people) => people == 0 ? Human : people == 1 ? Rival : More[people - 2];
        int SideOf(int people) => people == 0 || (Friends >> people & 1) != 0 ? 0 : Leagued ? 1 : people;
        public bool Allied(int a, int b) => SideOf(a) == SideOf(b);
        /// <summary>How many the first people has to beat.</summary>
        public int Enemies => Enumerable.Range(1, Peoples - 1).Count(i => SideOf(i) != 0);
        public void Join(int people, bool with) => Friends = with ? Friends | 1 << people : Friends & ~(1 << people);
        /// <summary>Another people for this place, or nobody. Then whoever comes after it moves up.</summary>
        public void Put(int people, CivKind? civ)
        {
            if (people == 0) Human = civ ?? Human; else if (people == 1) Rival = civ ?? Rival; else if (civ is { } c) { if (people >= Most) return; var all = More.ToList(); if (people - 2 < all.Count) all[people - 2] = c; else { all.Add(c); Join(1 + all.Count, false); } More = all.ToArray(); }
            else if (people < Peoples) { bool moves = people + 1 < Peoples && (Friends >> people + 1 & 1) != 0; More = More.Where((_, i) => i != people - 2).ToArray(); Join(people, moves); for (int i = Peoples; i < Most; i++) Join(i, false); }
        }
        public MatchSetup Copy() { var c = (MatchSetup)MemberwiseClone(); c.More = (CivKind[])More.Clone(); return c; }
        /// <summary>What a friend in the lobby has to know about it.</summary>
        public void Write(Wire w) { w.Bool(Versus); w.Byte((int)Human); w.Byte((int)Rival); w.Byte((int)Difficulty); w.Bool(Winters); w.Byte(Friends); w.Bool(Leagued); w.Byte((int)Size); w.Byte((int)Isles); w.Bool(Broad); w.Byte(More.Length); foreach (var c in More) w.Byte((int)c); }
        public static MatchSetup Read(Wire r)
        {
            var n = new MatchSetup { Versus = r.Bool(), Human = r.Pick<CivKind>(), Rival = r.Pick<CivKind>(), Difficulty = r.Pick<Difficulty>(), Winters = r.Bool(), Friends = r.Byte(), Leagued = r.Bool(), Size = r.Pick<MapSize>(), Isles = r.Pick<Isles>(), Broad = r.Bool(), Goods = true }; int more = r.Byte(); if (more > Most - 2) throw new InvalidDataException("too many peoples"); n.More = new CivKind[more]; for (int i = 0; i < more; i++) n.More[i] = r.Pick<CivKind>(); return n;
        }
        public static string League(bool on) => on ? "Stand together" : "Each on their own";
        /// <summary>A friend leads the second people, not the computer.</summary>
        public bool Versus;
        /// <summary>Three winters come, each harder than the one before, and the last one stays. Games from before there were winters go on without them.</summary>
        public bool Winters;
        /// <summary>People want bread, drinks and cloth, and work as well as they feel. Games from before there were goods go on without them.</summary>
        public bool Goods;
        /// <summary>Wide islands with room for big towns. Games from before there were any keep their narrow ones.</summary>
        public bool Broad;
        /// <summary>What a new match has when nobody has chosen anything.</summary>
        public static MatchSetup Usual => new() { Winters = true, Goods = true, Broad = true };
        public static MatchSetup Next = Usual;
        public static string About(Difficulty d, bool many) => !many ? About(d) : d switch { Difficulty.Peaceful => "The computers build, but never attack.", Difficulty.Easy => "The computers are slow and send small raids.", Difficulty.Normal => "Fair computers who come over the sea or over a land bridge.", _ => "The computers gather 25% faster and attack early." };
        public static string About(Difficulty d) => d switch { Difficulty.Peaceful => "The rival builds, but never attacks.", Difficulty.Easy => "The rival is slow and sends small raids.", Difficulty.Normal => "A fair rival who comes over the sea or over a land bridge.", _ => "The rival gathers 25% faster and attacks early." };
        public static string Snows(bool on) => on ? "Three" : "None";
        public static string About(bool winters) => winters ? "Three winters come, each harder than the one before, and the last one stays." : "The year stands still, and it never snows.";
    }
}
