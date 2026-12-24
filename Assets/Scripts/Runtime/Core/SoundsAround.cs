using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What sounds by itself: sea, wind and ice, crows and a few birds, marching feet, hooves and wheels, animals and priests, and the news of the own people. Both computers of a shared match find out by looking at the same world.</summary>
    public sealed partial class Sounds
    {
        readonly Dictionary<string, float> next = new(), last = new();
        /// <summary>True when it is time for this again. The first time is never at once.</summary>
        bool Due(string what, float from, float to) { float now = Time.time; bool known = next.TryGetValue(what, out float at); if (known && now < at && at - now < 60) return false; next[what] = now + Random.Range(from, to); return known; }
        /// <summary>True when this has not happened for some seconds.</summary>
        bool Rarely(string what, float pause) { float now = Time.unscaledTime; if (last.TryGetValue(what, out float at) && now - at < pause) return false; last[what] = now; return true; }
        readonly List<Unit> some = new(); float shore, frost, woods, height, look;

        // ---------- sea, wind and animals ----------
        void Around(Game g)
        {
            float low = Mathf.InverseLerp(190, 40, view); if ((look -= .2f) <= 0) { look = 1; Explore(g); }
            var y = g.Year; float snow = y.Snow, storm = g.World.Seasons ? g.World.Seasons.Storm : 0; bool white = snow > .5f;
            Keep("waves", 0, (shore * .24f + .02f * (1 - frost)) * Mathf.Lerp(.55f, 1, low), 0); Keep("wind", 0, (.055f + .11f * (1 - low) + .09f * height) * (1 + .5f * snow), 0); if (storm > .02f) Keep("blizzard", 0, storm * (.1f + .05f * (1 - low) + .08f * height), 0); if (y.Ice > 0) Icy(g, y);
            if (woods > .1f && low > .2f && snow < .2f && Due("bird", 6, 19 - woods * 6)) At("bird", ear + Scatter(view * .5f), woods * low * .7f); if (view < 170 && Due("crow", 4, 13) && g.Crows.Around(ear, view, out var crow) > 0) At("crow", crow, .9f); if (woods > .3f && Due("far howl", white ? 30 : 70, white ? 80 : 190)) At("howl", ear + Scatter(view), .3f); if (shore > .2f && Due("gull", 7, 22)) At("gull", ear + Scatter(view * .5f), shore); if (Due("gust", white ? 5 : 9, white ? 15 : 26)) At("gust", ear + Scatter(view * .3f), .5f + .5f * height);
            Moving(g); Living(g); Trades(g); Working(g, low);
        }
        /// <summary>Ice sings while it grows and whenever the wind bends it. In the end it cracks from one shore to the other.</summary>
        void Icy(Game g, Year y)
        {
            if (frost < .04f || y.Adrift > 0 || y.Winter < 2) return; bool grows = y.Passed < Year.Grown(y.Winter); if (y.Thin > 0) { if (Due("ice cracks", .6f, 2.6f - 1.9f * y.Thin) && Somewhere(g, y, out var there)) At("icecrack", there, .6f + .4f * y.Thin); }
            else if (Due("ice sings", grows ? 2 : 6, grows ? 6 : 17) && Somewhere(g, y, out var at)) At(grows && Random.value < .35f ? "icecrack" : "icesong", at, .5f + .5f * frost);
        }
        /// <summary>A place on the ice one looks at.</summary>
        bool Somewhere(Game g, Year y, out Vector3 at) { at = default; for (int i = 0; i < 9; i++) { at = ear + Scatter(view * .6f); if (g.Map.Nav.Covers(at, y.Ice)) return true; } return false; }
        /// <summary>Behind the menu there is only the sea.</summary>
        void AtSea() { Keep("waves", 0, .14f, 0); Keep("wind", 0, .07f, 0); if (Due("gull", 9, 25)) Play("gull", Line.Screen, null, .6f, 0); }
        static Vector3 Scatter(float far) { var d = Random.insideUnitCircle * far; return new Vector3(d.x, 0, d.y); }
        /// <summary>How much open water, ice, wood and high ground there is around the place one looks at.</summary>
        void Explore(Game g)
        {
            int water = 0, ice = 0, trees = 0; float top = 0, far = g.Year.Adrift > 0 ? 0 : g.Year.Ice; for (int i = 0; i < 24; i++) { var p = ear + Quaternion.Euler(0, i * 45 + i / 8 * 15, 0) * Vector3.forward * view * (.16f + .2f * (i / 8)); float h = g.Map.HeightAt(p); if (h < 0) { if (g.Map.Nav.Covers(p, far)) ice++; else water++; } top = Mathf.Max(top, h); }
            foreach (var n in g.Nodes) if (n.Kind == ResourceKind.Wood && Game.Flat(n.Position, ear) < 42) trees++; shore = Mathf.Clamp01(water / 15f); frost = Mathf.Clamp01(ice / 15f); height = Mathf.InverseLerp(12, 42, top); woods = Mathf.Clamp01(trees / 16f);
        }

        /// <summary>Everyone of a kind who can be seen and heard from here.</summary>
        List<Unit> Who(Game g, System.Predicate<Unit> wanted, float far = 1) { some.Clear(); foreach (var p in g.Players) foreach (var e in p.Entities) if (e is Unit { Present: true, Shown: true } u && wanted(u) && Near(u.transform.position, far, out _) > .05f) some.Add(u); return some; }
        static Unit Any(List<Unit> list) => list[Random.Range(0, list.Count)];
        void Moving(Game g)
        {
            if (view > 170) return; bool white = g.Year.Snow > .5f;
            if (Due("march", 1.66f, 1.7f)) { var feet = Who(g, u => u.Class is UnitClass.Infantry or UnitClass.Ranged && u.IsMoving && !u.Climbs); if (feet.Count > 2) { var mid = Vector3.zero; foreach (var u in feet) mid += u.transform.position; mid /= feet.Count; At(white ? "snowmarch" : "march", g.Fog.IsVisible(mid) ? mid : feet[0].transform.position, Mathf.Clamp(.3f + feet.Count * .04f, .3f, 1.1f)); } }
            if (Due("gallop", .82f, .86f)) { var riders = Who(g, u => u.Class == UnitClass.Cavalry && u.IsMoving); for (int i = 0; i < Mathf.Min(2, riders.Count); i++) At("gallop", Any(riders).transform.position, riders.Count > 4 ? 1 : .7f, i * .19f); }
            if (Due("wheels", 1.1f, 1.35f)) { var carts = Who(g, u => u.Class == UnitClass.Siege && u.IsMoving); if (carts.Count > 0) At("wheels", Any(carts).transform.position, carts.Count > 2 ? 1 : .8f); }
            if (Due("ships", 1.2f, 2.6f)) { var ships = Who(g, u => u is Ship && u.IsMoving); if (ships.Count > 0) At("splash", Any(ships).transform.position); }
            if (Due("shouts", 3.5f, 9)) { var brawl = Who(g, u => u.IsSoldier && u.IsStriking); if (brawl.Count > 3) Say(Any(brawl), 0, "fight"); }
        }
        void Living(Game g)
        {
            if (view > 150) return;
            if (Due("animal", 3.5f, 9)) { some.Clear(); foreach (var e in g.Wild.Entities) if (e is Animal { Present: true, Shown: true } a && Near(a.transform.position, 1, out _) > .1f) some.Add(a); if (some.Count > 0 && Any(some) is Animal one) At(CallOf(one), one.transform.position); }
            if (Due("horse", 7, 18)) { var idle = Who(g, u => u.Class == UnitClass.Cavalry && !u.IsMoving, .8f); if (idle.Count > 0) At(Random.value < .7f ? "snort" : "whinny", Any(idle).transform.position, .7f); }
            bool white = g.Year.Snow > .5f; if (Due("farm", white ? 18 : 5, white ? 45 : 14)) { Building farm = null; float bd = 90; foreach (var p in g.Players) foreach (var e in p.Entities) if (e is Building { Kind: BuildingKind.Farm, Complete: true, Shown: true } b && Game.Flat(b.transform.position, ear) is var d && d < bd) { bd = d; farm = b; } if (farm) At(!white && Random.value < .65f ? "hen" : "cow", farm.transform.position, white ? .55f : 1); }
        }
        /// <summary>Sheep at the weavers, and song and laughter from every tavern that has something to pour.</summary>
        void Trades(Game g)
        {
            if (!g.Setup.Goods || view > 150) return; if (Due("sheep", 6, 17) && Closest(g, BuildingKind.Weaver, 80) is { } fold) At("baa", fold.transform.position, .9f);
            if (Due("tavern", 4.5f, 8) && Closest(g, BuildingKind.Tavern, 75) is { } inn && !inn.Burning && inn.Owner.Served(ResourceKind.Drink) > 0) At("tavern", inn.transform.position, .55f + .45f * Mathf.InverseLerp(Balance.Anger, Balance.Joy, inn.Owner.Spirits));
        }
        Building Closest(Game g, BuildingKind kind, float far) { Building best = null; foreach (var p in g.Players) foreach (var e in p.Entities) if (e is Building { Complete: true, Shown: true } b && b.Kind == kind && Game.Flat(b.transform.position, ear) is var d && d < far) { far = d; best = b; } return best; }
        static string CallOf(Animal a) => a.Animal_ switch { AnimalKind.Deer => "bleat", AnimalKind.Boar => "grunt", _ => a.IsMoving || Random.value < .6f ? "growl" : "howl" };
        /// <summary>Hearth fires and burning houses, priests, and the smithy and the workshops while they make something.</summary>
        void Working(Game g, float low)
        {
            if (view > 170) return; float heat = 0, lean = 0; foreach (var p in g.Players) foreach (var e in p.Entities)
            {
                if (!e.Shown || !e.Present) continue; var at = e.transform.position; if (e is Monk m) { if (m.Doing == Act.Bless && Near(at, .9f, out _) > .1f && Due("heals", 1.8f, 3.2f)) At("heal", at); else if (m.Doing == Act.Preach && Near(at, 1, out _) > .1f && Due("preaches", 2.4f, 4.2f)) Say(m, 0, "convert"); continue; }
                if (e is not Building { Complete: true } b) continue; bool burns = b.Burning; if ((b.Kind == BuildingKind.Hearth || burns) && g.Fog.IsVisible(at)) { float l = Near(at, burns ? 1.1f : .7f, out float side) * (burns ? .2f + .25f * b.Heat : .2f * low); heat += l * l; lean += side * l * l; }
                if (b.Praying > 0 && Near(at, .9f, out _) > .1f && Due("prayer", 6, 11)) At("prayer", at); if (b.Making != null && b.Kind is BuildingKind.Smithy or BuildingKind.Workshop or BuildingKind.SiegeWorkshop && b.Making != null && Near(at, .8f, out _) > .1f && Due(b.Kind.ToString(), .8f, 1.5f)) At(b.Kind == BuildingKind.Smithy ? "anvil" : "saw", at);
            }
            Keep("fire", 0, Mathf.Min(.42f, Mathf.Sqrt(heat)), heat > 0 ? lean / heat : 0); // all fires together are one sound
        }

        // ---------- news ----------
        object seen; Age age; int theirs; Year then; float glow; int upgrades, relics; bool hungry, thirsty, cold, calm; readonly HashSet<int> known = new(), built = new();
        /// <summary>Compares the own people with how they were a moment ago.</summary>
        void News(Game g)
        {
            var me = g.Human; int others = 0; foreach (var p in g.Players) if (p != me) others += (int)p.Age; bool first = !ReferenceEquals(seen, g); if (first) { seen = g; known.Clear(); built.Clear(); next.Clear(); age = me.Age; theirs = others; upgrades = me.Upgrades.Count; relics = Relics(g, me); hungry = me.Hungry; thirsty = me.Thirsty; cold = me.Cold; then = g.Year; glow = 1; calm = true; look = 0; }
            if (me.Age > age) { age = me.Age; MusicPlayer.Hush(5); Here("age" + PeopleOf(me)); Cry("age", 2.6f); } if (others > theirs) { theirs = others; Here("notice"); } if (me.Upgrades.Count > upgrades) Here("better"); upgrades = me.Upgrades.Count; int now = Relics(g, me); if (now > relics) Here("relic"); relics = now;
            if (me.Hungry && !hungry) { Here("hungry"); Cry("hunger", .8f, 25); } else if (me.Thirsty && !thirsty) { Here("hungry"); Cry("thirst", .8f, 25); } hungry = me.Hungry; thirsty = me.Thirsty;
            Turned(g.Year); float fire = me.Home ? me.Home.Life : 1; if (me.Cold && g.Year.Great && fire < glow - .04f) Here("fadingfire"); else if (me.Cold && !cold) Here("hungry"); cold = me.Cold; glow = fire;
            foreach (var e in me.Entities)
            {
                if (e is Building b) { if (b.Complete && built.Add(b.Id) && !first) { if (b.IsWall && b.Info.Closes) At("place", b.transform.position, .5f); else Here("built"); } }
                else if (e is Unit u && known.Add(u.Id) && !first) { if (u.Class == UnitClass.Myth) At(RoarOf(u), u.transform.position); else { Here("ready"); if (Rarely("born", 5)) Say(u, .25f, "born"); } }
            }
            if (Due("lookout", .9f, 1.1f)) LookOut(g, me);
        }
        /// <summary>Every season has a sign of its own. The great winter silences the music for a while, and in the spring after a hard winter the ice breaks first.</summary>
        void Turned(Year y)
        {
            if (y.Same(then)) { then = y; return; } bool breaks = y.Season == Season.Spring && y.Winter > 2; then = y; if (breaks) Here("icebreak", .45f + .55f * Mathf.Max(frost, shore)); if (y.Great) MusicPlayer.Hush(7);
            if (y.Season != Season.Summer) Here(y.Great ? "greatwinter" : y.Season.ToString().ToLowerInvariant(), 1, breaks ? 3.4f : 0);
        }
        /// <summary>Enemies who come ashore close to the own town.</summary>
        void LookOut(Game g, Player me)
        {
            int foes = 0; foreach (var foe in g.Players) if (!foe.Allied(me)) foreach (var u in foe.Entities) if (u is Soldier { Present: true, Shown: true } s) { bool town = false, ship = false; foreach (var e in me.Entities) if (e is Building { Alive: true, IsWall: false } b && Game.Flat(b.transform.position, s.transform.position) < 60) { town = true; break; } if (town) foreach (var e in foe.Entities) if (e is Ship { Present: true } x && Game.Flat(x.transform.position, s.transform.position) < 60) { ship = true; break; } if (ship) foes++; }
            if (foes == 0) calm = true; else if (foes > 2 && calm) { calm = false; Cry("landing", 0, 60); }
        }
        static int Relics(Game g, Player p) { int n = 0; foreach (var r in g.Relics) if (r.Home && r.Home.Owner == p) n++; return n; }
        static string PeopleOf(Player p) => p.Civ.Kind == CivKind.Germans ? "germans" : "greeks";
        static string RoarOf(Unit u) => u.Info.Legs == 0 ? "roar" : "bellow";
    }
}
