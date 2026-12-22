namespace HearthAndDominion
{
    public enum Difficulty { Peaceful, Easy, Normal, Hard }

    /// <summary>What the player chose in the menu. It survives loading the scene again.</summary>
    public sealed class MatchSetup
    {
        public int Seed; public CivKind Human = CivKind.Germans, Rival = CivKind.Greeks; public Difficulty Difficulty = Difficulty.Normal; public bool ComputerControlsHuman;
        /// <summary>A friend leads the second people, not the computer.</summary>
        public bool Versus;
        public static MatchSetup Next = new();
        public static string About(Difficulty d) => d switch { Difficulty.Peaceful => "The rival builds, but never attacks.", Difficulty.Easy => "The rival is slow and sends small raids.", Difficulty.Normal => "A fair rival who comes over the sea or over a land bridge.", _ => "The rival gathers 25% faster and attacks early." };
    }
}
