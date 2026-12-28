using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Who says what: villagers, soldiers, sailors and priests answer in the language of their people, and a crier calls out the news.</summary>
    public sealed partial class Sounds
    {
        static string Tongue(CivKind k) => k == CivKind.Germans ? "de" : "gr";
        /// <summary>The voice of a trade. Villagers have one that fits their looks: every second one is a woman. Everyone always keeps the same one.</summary>
        static string VoiceOf(Unit u) => u switch
        {
            Animal => null, Villager { IsHunter: true } => "hunter1", Villager => "villager" + (u.Look switch { 0 => 1, 2 => 2, 4 => 3, 5 => 5, _ => 4 }), Monk => "monk1", Ship => "sailor1",
            _ => u.Kind switch { UnitKind.Spearman => "spearman" + (1 + u.Id % 2), UnitKind.Archer => "archer1", UnitKind.Rider => "rider1", UnitKind.Champion => "champion1", UnitKind.Beast => null, _ => "crew1" }
        };
        /// <summary>The first of these lines that this person knows, or null. People who have been won over still speak their own language.</summary>
        public static string LineOf(Unit u, params string[] what) { var v = VoiceOf(u); if (v == null) return null; string who = Tongue(Game.LookOf(u)) + "-" + v + "-"; foreach (var w in what) if (Knows(who + w)) return who + w; return null; }

        Slot mouth, visit, crier; AudioClip said, shown, called;
        /// <summary>Still busy with what it was given? Speakers are shared, and the next sound may have it already.</summary>
        static bool Busy(Slot s, AudioClip with) => s != null && with && s.Source.isPlaying && s.Source.clip == with;
        /// <summary>One of the own people speaks to the player. A new answer cuts off the one before.</summary>
        void Answer(Unit u, params string[] what)
        {
            if (LineOf(u, what) is not { } line) { if (u.Kind == UnitKind.Beast && u is Soldier) Play(RoarOf(u), Line.Voice, null, .5f, 0); return; }
            if (Busy(mouth, said)) mouth.Fade = .05f; mouth = Play(line, Line.Voice, null, 1, 0); said = mouth?.Source.clip;
        }
        /// <summary>A line that comes from where the person stands.</summary>
        static void Say(Unit u, float wait, params string[] what) { if (current && u && u.Shown && LineOf(u, what) is { } line && Game.Current.Fog.IsVisible(u.transform.position)) current.Play(line, Line.Voice, u.transform.position, .8f, wait); }

        // ---------- clicks ----------
        Unit poked; int pokes; float pokedAt;
        /// <summary>Somebody or something has been selected. Whoever is clicked again and again loses patience.</summary>
        public static void Greet(IReadOnlyList<Entity> who)
        {
            var s = current; if (!s || who.Count == 0 || !who[0].Here()) return; var first = who[0]; if (first is Building b) { s.Visit(b); return; } if (first is Animal a) { s.Play(CallOf(a), Line.Screen, null, .8f, 0); return; } if (first.Owner != Game.Current.Human) { Here("click"); return; }
            var speaker = first as Unit; if (who.Count > 1) { var fighters = who.Where(e => e is Soldier).ToList(); speaker = (fighters.Count > 0 ? fighters[Random.Range(0, fighters.Count)] : who[Random.Range(0, who.Count)]) as Unit; }
            float now = Time.unscaledTime; s.pokes = who.Count == 1 && s.poked == speaker && now - s.pokedAt < 2.5f ? s.pokes + 1 : 1; s.poked = speaker; s.pokedAt = now; bool enough = s.pokes > 4; if (enough) s.pokes = 0; s.Answer(speaker, enough ? "poke" : "select", "select");
        }
        /// <summary>Every kind of building has its own sound. A place where people still build sounds like work.</summary>
        void Visit(Building b)
        {
            if (Busy(visit, shown)) visit.Fade = .12f; visit = b.Complete ? Play(Of(b.Kind, b.Owner.Civ.Kind), Line.Screen, null, 1, 0) : Play(b.OfStone ? "chisel" : "hammer", Line.Screen, null, 1.2f, 0); shown = visit?.Source.clip;
        }
        public static string Of(BuildingKind k, CivKind civ) => "at-" + k.ToString().ToLowerInvariant() + (k == BuildingKind.Temple ? civ == CivKind.Germans ? "germans" : "greeks" : "");
        public static void Greet(ResourceNode n) { if (current && n) current.Play(n.IsCarcass ? "cut" : n.Kind switch { ResourceKind.Wood => "chop", ResourceKind.Stone => "pick", ResourceKind.Gold => "gold", ResourceKind.Water => "bucket", _ => "berries" }, Line.Screen, null, .8f, 0); }

        // ---------- answers to orders ----------
        readonly List<(Unit who, Errand what, string line)> told = new();
        /// <summary>One of the own people has got an order. When all orders of this moment are given, one of them answers for everybody.</summary>
        public static void Told(Unit u, Errand e) { if (current && u) current.told.Add((u, e, null)); }
        public static void Told(IEnumerable<Unit> who, string line) { if (current) foreach (var u in who) if (u) current.told.Add((u, null, line)); }
        void Reply()
        {
            if (told.Count == 0) return; bool Fights((Unit who, Errand what, string line) t) => t.what != null && (t.what.Deed == Deed.Attack && t.who is not Monk && t.what.Who is not Animal || t.what.Deed == Deed.Walk && t.what.Fight && t.who is Fighter); int fighters = 0; foreach (var t in told) if (t.who && Fights(t) && t.who.IsSoldier) fighters++;
            var pick = told[Random.Range(0, told.Count)]; if (fighters > 0) { int n = Random.Range(0, fighters); foreach (var t in told) if (t.who && Fights(t) && t.who.IsSoldier && n-- == 0) pick = t; } told.Clear(); var (u, e, line) = pick; if (!u) return; if (e == null) { Answer(u, line, "select"); return; }
            if (fighters >= 8 && Rarely("battle cry", 12) && Play(Tongue(Game.LookOf(u)) + "-cry", Line.Voice, null, 1, 0) != null) { if (Busy(mouth, said)) mouth.Fade = .05f; return; } // many soldiers who are sent into a fight shout together
            Answer(u, Fights(pick) ? "fight" : e.Deed switch { Deed.Attack => e.Who is Animal ? "hunt" : "convert", Deed.Gather => JobOf(e), Deed.Work => e.Who is Building { Complete: true } at ? at.Kind == BuildingKind.ForesterLodge && at.Life >= 1 ? "wood" : "repair" : "build", Deed.Board => "board", Deed.Heal => "heal", Deed.Pray => "pray", Deed.Fetch => "relic", Deed.Man => "wall", Deed.Douse => "douse", Deed.Land => "land", _ => "move" }, e.Deed == Deed.Attack ? "fight" : "move", "select");
        }
        static string JobOf(Errand e) => !e.Node ? "move" : e.Node.IsCarcass ? "food" : e.Node.Owner ? e.Node.Owner.Kind switch { BuildingKind.Farm => "farm", BuildingKind.Well => "water", BuildingKind.FisherHut => "fish", _ => "build" } : e.Kind.ToString().ToLowerInvariant();

        /// <summary>A few words, so that one hears how loud the voices are.</summary>
        public static void Sample() { var s = current; if (!s || Busy(s.crier, s.called)) return; var g = Game.Current; var civ = g && g.Players.Count > 0 ? g.Human.Civ.Kind : MatchSetup.Next.Human; s.crier = s.Play(Tongue(civ) + "-villager1-select", Line.Voice, null, 1, 0); s.called = s.crier?.Source.clip; }

        // ---------- the crier ----------
        readonly Queue<(string name, float at, float until)> news = new();
        /// <summary>The crier of the own people calls something out. The same news is not repeated for a while.</summary>
        public static void Cry(string what, float wait = 0, float pause = 7)
        {
            var s = current; var g = Game.Current; if (!s || !g || g.Players.Count == 0) return; string name = Tongue(g.Human.Civ.Kind) + "-crier1-" + what; float now = Time.unscaledTime; if (!Knows(name) || s.news.Count > 1 || !s.Rarely(name, pause)) return; s.news.Enqueue((name, now + wait, now + wait + 6));
        }
        void Tell()
        {
            if (news.Count == 0 || Busy(crier, called)) return; var (name, at, until) = news.Peek(); float now = Time.unscaledTime; if (now < at) return; news.Dequeue(); if (now > until) return; crier = Play(name, Line.Voice, null, 1, 0); called = crier?.Source.clip;
        }
    }
}
