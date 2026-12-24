namespace HearthAndDominion
{
    public enum Difficulty { Peaceful, Easy, Normal, Hard }

    /// <summary>What the player chose in the menu. It survives loading the scene again.</summary>
    public sealed class MatchSetup
    {
        public int Seed; public CivKind Human = CivKind.Germans, Rival = CivKind.Greeks; public Difficulty Difficulty = Difficulty.Normal; public bool ComputerControlsHuman;
        /// <summary>A friend leads the second people, not the computer.</summary>
        public bool Versus;
        /// <summary>Three winters come, each harder than the one before, and the last one stays. Games from before there were winters go on without them.</summary>
        public bool Winters;
        /// <summary>People want bread, drinks and cloth, and work as well as they feel. Games from before there were goods go on without them.</summary>
        public bool Goods;
        public static MatchSetup Next = new() { Winters = true, Goods = true };
        public static string About(Difficulty d) => d switch { Difficulty.Peaceful => "The rival builds, but never attacks.", Difficulty.Easy => "The rival is slow and sends small raids.", Difficulty.Normal => "A fair rival who comes over the sea or over a land bridge.", _ => "The rival gathers 25% faster and attacks early." };
        public static string Snows(bool on) => on ? "Three" : "None";
        public static string About(bool winters) => winters ? "Three winters come, each harder than the one before, and the last one stays." : "The year stands still, and it never snows.";
    }
}
