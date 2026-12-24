using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Troops, hunters, monks, ships and the end of a match.</summary>
    public sealed class FightTests : MatchBase
    {
        List<Soldier> Line(Player p, UnitKind kind, int count, Vector3 at, Vector3 side) { var list = new List<Soldier>(); for (int i = 0; i < count; i++) list.Add((Soldier)game.SpawnUnit(p, kind, game.Map.OnGround(at + side * ((i % 6 - 2.5f) * 1.7f) + Vector3.Cross(side, Vector3.up) * (i / 6) * 1.7f))); return list; }
        static float Price(Player p, UnitKind k) { var c = p.CostOf(k); return c.Wood + c.Food + c.Stone + c.Gold * 1.4f; }

        /// <summary>Lets two groups of the same price fight in the open. Returns what is left of both, from 0 to 1.</summary>
        (float a, float b) Duel(Player a, UnitKind ka, Player b, UnitKind kb, float budget)
        {
            var at = Field(Me, 20); int na = Mathf.Max(1, Mathf.RoundToInt(budget / Price(a, ka))), nb = Mathf.Max(1, Mathf.RoundToInt(budget / Price(b, kb))); var la = Line(a, ka, na, at - Vector3.forward * 13, Vector3.right); var lb = Line(b, kb, nb, at + Vector3.forward * 13, Vector3.left);
            foreach (var s in la) s.AttackMove(at + Vector3.forward * 13); foreach (var s in lb) s.AttackMove(at - Vector3.forward * 13); float Left(List<Soldier> l) => l.Where(s => s && s.Alive).Sum(s => s.Life) / l.Count; bool over = Run(120, () => !la.Any(s => s && s.Alive) || !lb.Any(s => s && s.Alive)); var result = (Left(la), Left(lb));
            Debug.Log($"PLAYTEST duel {a.Civ.Kind} {na} {ka} : {nb} {kb} {b.Civ.Kind} -> {result.Item1:0.00} : {result.Item2:0.00}"); Assert.IsTrue(over, "the fight ends"); foreach (var s in la.Concat(lb)) if (s && s.Alive) { s.Owner.Entities.Remove(s); Object.Destroy(s.gameObject); } Run(3); return result;
        }

        [UnityTest]
        public IEnumerator SpearsBeatRidersBeatArchersBeatSpears([Values(CivKind.Germans, CivKind.Greeks)] CivKind me, [Values(CivKind.Germans, CivKind.Greeks)] CivKind foe)
        {
            yield return Settled(2, me, foe); Calm(); game.Fog.Revealed = true; foreach (var p in game.Players) p.Reach(Age.Kingdom);
            var a = Duel(Me, UnitKind.Spearman, Foe, UnitKind.Rider, 900); var b = Duel(Me, UnitKind.Rider, Foe, UnitKind.Archer, 900); var c = Duel(Me, UnitKind.Archer, Foe, UnitKind.Spearman, 900); var d = Duel(Me, UnitKind.Champion, Foe, UnitKind.Spearman, 1100); Duel(Me, UnitKind.Beast, Foe, UnitKind.Champion, 900);
            Assert.Greater(a.a, a.b, "spears beat riders"); Assert.Greater(b.a, b.b, "riders beat archers"); Assert.Greater(c.a, c.b, "archers beat spears");
        }

        [UnityTest]
        public IEnumerator HuntersBringMeatAndWolvesAreDangerous()
        {
            yield return Settled(3); Assert.Greater(game.Wild.Entities.OfType<Animal>().Count(a => a.Animal_ == AnimalKind.Deer), 10, "deer on the islands"); Assert.IsTrue(game.Wild.Entities.OfType<Animal>().Any(a => a.Animal_ == AnimalKind.Wolf), "wolves"); Assert.IsTrue(game.Wild.Entities.OfType<Animal>().Any(a => a.Animal_ == AnimalKind.Boar), "boars");
            var lodge = Put(Me, BuildingKind.HunterLodge, 24, true); Assert.IsTrue(lodge.Train(UnitKind.Hunter)); Assert.IsTrue(Run(60, () => Have(Me, UnitKind.Hunter) == 1)); var hunter = Me.Villagers.First(v => v.IsHunter); float food = Me.Stock[ResourceKind.Food]; Me.Stock.Add(ResourceKind.Water, 999); bool shot = false, carried = false;
            Assert.IsTrue(Run(240, () => { shot |= game.ShotsInAir > 0; carried |= hunter.Carrying > 0; return Me.Stock[ResourceKind.Food] > food; }), $"meat arrives: {hunter.Status}, shot {shot}, carried {carried}, at {hunter.transform.position}"); Assert.IsTrue(shot, "with a bow");
            var worker = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); var deer = game.FindPrey(Me, worker.transform.position, 400, false); Assert.IsNotNull(deer); worker.Hunt(deer); Assert.IsTrue(Run(200, () => worker.Carrying > 0), "villagers hunt deer too: " + worker.Status);
            var wolf = game.Wild.Entities.OfType<Animal>().First(a => a.Animal_ == AnimalKind.Wolf); var victim = (Villager)game.SpawnUnit(Me, UnitKind.Villager, game.Map.OnGround(wolf.Herd.Home)); Assert.IsTrue(Run(25, () => !victim.Here() || victim.Life < .95f), "a wolf bites");
        }

        [UnityTest]
        public IEnumerator MonksPrayHealConvertAndCarryRelics([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(7, civ, CivKind.Greeks); Calm(); Me.Reach(Age.Stronghold); var temple = Put(Me, BuildingKind.Temple, 26, true); for (int i = 0; i < 3; i++) temple.Train(UnitKind.Monk); Assert.IsTrue(Run(150, () => Me.Monks.Count() == 3), "monks arrive"); foreach (var m in Me.Monks) Assert.IsTrue(m.Pray(temple)); Assert.IsTrue(Run(40, () => Me.Monks.All(m => m.IsPraying)), "they pray: " + string.Join(", ", Me.Monks.Select(m => m.Status)));
            float faith = Me.Stock[ResourceKind.Faith]; Run(30); Assert.Greater(Me.Stock[ResourceKind.Faith], faith + 5, "prayers bring faith");
            var monk = Me.Monks.First(); var field = Field(Me); var hurt = Make<Soldier>(Me, UnitKind.Spearman, field); hurt.Hurt(hurt.MaxHealth * .6f, null); float life = hurt.Life; monk.HealUnit(hurt); Assert.IsTrue(Run(60, () => hurt.Life > life + .3f), "monks heal: " + monk.Status);
            var enemy = Make<Soldier>(Foe, UnitKind.Archer, field + Vector3.right * 14); foreach (var s in Me.Soldiers) s.Hold(); Object.Destroy(hurt.gameObject); Me.Entities.Remove(hurt); monk.transform.position = game.Map.OnGround(field); enemy.Hold(); Assert.IsTrue(monk.Convert(enemy)); Assert.IsTrue(Run(40, () => enemy.Owner == Me || !monk.Here()), "a monk wins over an enemy"); Assert.AreSame(Me, enemy.Owner); Assert.Contains(enemy, Me.Entities); Assert.IsFalse(Foe.Entities.Contains(enemy));
            Assert.Greater(game.Relics.Count, 1, "relics on the map"); var relic = game.Relics[0]; relic.transform.position = game.Map.OnGround(field); var bearer = Me.Monks.Last(); bearer.Fetch(relic); Assert.IsTrue(Run(60, () => bearer.Carrying == relic), "picks it up: " + bearer.Status); Assert.IsTrue(Run(90, () => { if (bearer.IsIdle && bearer.Carrying) bearer.BringRelic(temple); return relic.Home == temple; }), "brings it home: " + bearer.Status); float gold = Me.Stock[ResourceKind.Gold]; Run(20); Assert.Greater(Me.Stock[ResourceKind.Gold], gold, "relics bring gold");
            foreach (var b in game.BlessingsOf(Me))
            {
                Assert.IsNull(game.WhyNot(Me, b), b.ToString()); float had = Me.Stock[ResourceKind.Faith]; Vector3? at = null; Entity target = null; if (b == Blessing.Thunder) target = Make<Soldier>(Foe, UnitKind.Spearman, field); if (b == Blessing.Storm) target = Foe.Ship; if (target) at = target.transform.position; float before = target ? target.Life : 0;
                Assert.IsTrue(game.Cast(Me, b, at), b + " is cast"); Assert.Less(Me.Stock[ResourceKind.Faith], had, "costs faith"); Run(.2f); if (target) Assert.IsTrue(!target.Here() || target.Life < before, b + " hurts"); Run(3);
            }
        }

        [UnityTest]
        public IEnumerator ShipsCarryTroopsAndLandThem([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(1, civ, CivKind.Germans); Calm(); Me.Reach(Age.Settlement); game.Fog.Revealed = true; var dock = Put(Me, BuildingKind.Dock, 24, true); Assert.IsTrue(dock.Train(UnitKind.Transport)); Assert.IsTrue(dock.Train(UnitKind.Warship)); Assert.IsTrue(Run(150, () => Have(Me, UnitKind.Transport) == 1 && Have(Me, UnitKind.Warship) == 1), "ships are built"); var ship = Me.Ships.First(s => s.Kind == UnitKind.Transport);
            var troops = Line(Me, UnitKind.Spearman, 8, Field(Me, 8, 25), Vector3.right); var controls = Object.FindAnyObjectByType<Controls>(); controls.Select(troops.Cast<Entity>().ToArray()); controls.Command(ship, null, ship.transform.position); Assert.IsTrue(Run(90, () => troops.All(t => t.Aboard == ship)), $"all go on board: {string.Join(", ", troops.GroupBy(t => t.Status).Select(g => g.Key + " x" + g.Count()))}, ship {ship.Status}"); Assert.AreEqual(8, ship.Passengers.Count); Assert.IsTrue(troops.All(t => !t.Present));
            var house = Put(Foe, BuildingKind.House, 30, true); controls.Select(ship); controls.Command(null, null, game.Map.OnGround(house.Doorstep)); Assert.IsTrue(ship.IsLanding, "right click on land lands the troops: " + ship.Status); Assert.IsTrue(Run(240, () => ship.Passengers.Count == 0), "everyone goes ashore: " + ship.Status); Run(10); Assert.IsTrue(troops.All(t => t.Present && game.Map.Nav.NearestOn(t.transform.position, Foe.Home.Doorstep, 18, out var ground) && Game.Flat(ground, t.transform.position) < 15), "on the rival's island, the last ones may still wade");
            foreach (var t in troops) t.Assault(house); Assert.IsTrue(Run(240, () => !Foe.Buildings.Contains(house)), $"they tear a house down, {troops.Count(t => t && t.Alive)} alive, house {(house ? house.Life : 0):0.00}"); Assert.IsTrue(game.Map.Nav.IsWalkable(house ? house.transform.position : game.Map.OnGround(Foe.Home.Doorstep)), "the ground is free again");
            // whoever is on board goes down with the ship
            var second = Line(Me, UnitKind.Archer, 3, Field(Me, 8, 25), Vector3.right); foreach (var s in second) s.StepAboard(ship, ship.transform, Vector3.zero); foreach (var s in second) if (!ship.Passengers.Contains(s)) ship.Passengers.Add(s); int soldiers = Me.Soldiers.Count(); ship.Hurt(1e6f, null); Run(.3f); Assert.AreEqual(soldiers - 3, Me.Soldiers.Count(), "they are lost with the ship"); Assert.IsFalse(Me.Ships.Contains(ship));
            var mine = Me.Ships.First(s => s.Kind == UnitKind.Warship); game.Map.Nav.Nearest(mine.transform.position + Vector3.right * 40, true, 60, out var sea); var theirs = (Ship)game.SpawnUnit(Foe, UnitKind.Transport, sea); mine.Assault(theirs); Assert.IsTrue(Run(150, () => !theirs.Here()), "a warship sinks a transport");
        }

        [UnityTest]
        public IEnumerator TowersShootAndVillagersRepair()
        {
            yield return Settled(4); Calm(); Me.Reach(Age.Settlement); game.Fog.Revealed = true; var tower = Put(Me, BuildingKind.Lookout, 24, true); Assert.AreEqual(0, tower.Arrows); Assert.IsTrue(tower.Make(Upgrade.ArrowSlits)); Run(60); Assert.AreEqual(3, tower.Arrows, "arrow slits");
            var raider = Make<Soldier>(Foe, UnitKind.Spearman, tower.transform.position + tower.transform.forward * 18); Assert.IsTrue(Run(60, () => !raider.Here()), "the tower shoots attackers"); tower.Hurt(tower.MaxHealth * .5f, null); var v = Make<Villager>(Me, UnitKind.Villager, tower.Doorstep); v.Build(tower); float life = tower.Life; Assert.IsTrue(Run(60, () => tower.Life > .95f), $"villagers repair: {tower.Life:0.00} from {life:0.00}, {v.Status}");
        }

        [UnityTest]
        public IEnumerator TheLastFireDecidesTheMatch([Values(true, false)] bool win)
        {
            yield return Settled(5); var loser = win ? Foe : Me; Assert.IsNull(game.Winner); Run(2); Assert.IsNull(game.Winner); loser.Hearth.Hurt(1e9f, null); Run(3); Assert.IsFalse((bool)loser.Hearth); Assert.AreSame(win ? Me : Foe, game.Winner, "the match is decided"); yield return null; Assert.IsTrue(Object.FindAnyObjectByType<Hud>().Blocking, "the end screen shows"); Run(5);
        }

        [UnityTest]
        public IEnumerator ALandmarkKeepsThePeopleAlive()
        {
            yield return Settled(5); Calm(); for (int i = 0; i < 12; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Me.Recount(); var mark = Put(Me, Me.LandmarksFor(Age.Settlement).First(), 34, true); Me.Hearth.Hurt(1e9f, null); Run(3); Assert.IsNull(game.Winner, "a landmark is left"); Assert.AreSame(mark, Me.Home); mark.Hurt(1e9f, null); Run(3); Assert.AreSame(Foe, game.Winner);
        }

        [UnityTest]
        public IEnumerator BigArmiesMarchWithoutGettingStuck()
        {
            yield return Settled(2); Calm(); var from = Me.Home.Doorstep; var troops = Line(Me, UnitKind.Spearman, 24, Field(Me, 14, 30), Vector3.right).Concat(Line(Me, UnitKind.Rider, 12, Field(Me, 14, 40), Vector3.right)).ToList(); var to = Field(Me, 10, 120); var controls = Object.FindAnyObjectByType<Controls>(); controls.Select(troops.Cast<Entity>().ToArray()); controls.Command(null, null, to);
            var watch = System.Diagnostics.Stopwatch.StartNew(); int ticks = 0; Assert.IsTrue(Run(120, () => { ticks++; return troops.All(t => !t.IsMoving); }), "everyone arrives, still walking: " + troops.Count(t => t.IsMoving)); Debug.Log($"PLAYTEST march: 36 troops, {watch.Elapsed.TotalMilliseconds / ticks:0.00} ms per tick"); Run(2); Assert.Less(troops.Max(t => Game.Flat(t.transform.position, to)), 30, "together at the goal");
            for (int i = 0; i < troops.Count; i++) for (int j = 0; j < i; j++) Assert.Greater(Game.Flat(troops[i].transform.position, troops[j].transform.position), .5f, "nobody stands inside another");
        }
    }

    /// <summary>The computer plays both sides for a long time.</summary>
    public sealed class LongTests : MatchBase
    {
        readonly List<Vector3> home = new();
        /// <summary>People on the home island who cannot get to their Hearth, because walls or buildings are in the way.</summary>
        int Locked(Player p) => !p.Home ? 0 : p.Entities.OfType<Unit>().Count(u => u.Present && u is not Ship && !u.OnTop && !u.Climbs && game.SameLand(u.transform.position, p.Home.Doorstep) && !(game.Map.Nav.FindPath(u.transform.position, p.Home.Doorstep, false, home, null, .8f, p.Index) && game.Map.Nav.Arrives));

        [UnityTest, Timeout(170000)]
        public IEnumerator ComputersPlayAWholeMatch([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            var civs = new[] { (CivKind.Germans, CivKind.Greeks), (CivKind.Greeks, CivKind.Germans), (CivKind.Germans, CivKind.Germans), (CivKind.Greeks, CivKind.Greeks) }[seed % 4]; yield return Load(seed, true, civs.Item1, civs.Item2, seed % 3 == 0 ? Difficulty.Hard : Difficulty.Normal); game.Fog.Revealed = true; var times = new[] { new List<string>(), new List<string>() }; var last = new[] { -1, -1 }; var watch = System.Diagnostics.Stopwatch.StartNew(); float fought = 0, slowest = 0; var pious = new float[2]; string slowAt = "";
            var alight = new HashSet<Building>(); int[] lit = new int[2], gone = new int[2]; bool Fires() { foreach (var p in game.Players) foreach (var b in p.Buildings) if (b.Burning && alight.Add(b)) lit[p.Index]++; alight.RemoveWhere(b => { if (b.Here() && b.Burning) return false; if (!b.Here()) gone[b.Owner.Index]++; return true; }); return false; }
            string Open(Player p) => string.Concat(p.Buildings.Where(b => !b.Complete && !b.Info.Closes).Select(b => $", unfinished {b.Kind} {b.Progress * 100:0}% with {b.Builders} builders {Game.Flat(b.transform.position, p.Home ? p.Home.transform.position : default):0} m away{(b.CutOff ? ", cut off" : "")}")) + $", {p.Buildings.Count(b => b.Info.Prayers)} temples, {p.Prayers(true)} pray, {p.Patrons} patrons";
            for (int step = 0; step < 270 && game.Winner == null && watch.Elapsed.TotalSeconds < 140; step++)
            {
                var nav = game.Map.Nav; int asked = nav.Searches; double before = nav.Milliseconds; float began = (float)watch.Elapsed.TotalSeconds; Run(10, Fires); float took = (float)watch.Elapsed.TotalSeconds - began; if (took > slowest) { slowest = took; slowAt = $"{took * 100:0} ms for every second at min {game.Clock / 60:0.0}, {nav.Searches - asked} path searches with {nav.Milliseconds - before:0} ms"; if (took > .6f) Debug.Log($"PLAYTEST seed {seed} SLOW {slowAt}"); }
                for (int i = 0; i < 2; i++) { var p = game.Players[i]; int now = p.Home && p.Home.Complete ? (int)p.Age : -1; if (now > last[i]) { last[i] = now; times[i].Add($"{Balance.Roman((Age)now)} {game.Clock / 60:0.0}"); } if (pious[i] == 0 && p.Patrons > 0) pious[i] = game.Clock / 60; } if (fought == 0 && game.Players.Any(p => p.Losses > 0 && p.Defeats > 0)) fought = game.Clock;
                if (step % 60 == 59) for (int i = 0; i < 2; i++) { var p = game.Players[i]; Debug.Log($"PLAYTEST seed {seed} min {game.Clock / 60:00} {p.Name} {p.Civ.Kind}: {p.Age}, {p.VillagerCount} workers {p.Villagers.Count(v => v.IsIdle)} idle, {p.Soldiers.Count()} troops, {p.Ships.Count()} ships, {p.Monks.Count()} monks, {p.Buildings.Count()} buildings, {p.Upgrades.Count} improvements, stock {string.Join("/", Balance.Resources.Select(k => Mathf.RoundToInt(p.Stock[k])))}, lost {p.Losses} beat {p.Defeats}, {lit[i]} fires took {gone[i]} buildings, {p.Buildings.Count(b => b.Kind == BuildingKind.Well)} wells, {p.Gatherers(ResourceKind.Water)} fetch water, {p.Buildings.Count(b => b.Info.Closes)} walls, {p.Buildings.Count(b => b.Info.Part == WallPart.Tower)} towers, {p.Soldiers.Count(s => s.IsSiege)} siege weapons, {p.Soldiers.Count(s => s.OnTop)} on walls, {Locked(p)} locked in, {game.Computers.First(c => c.Me == p).Mood}{Open(p)}"); } yield return null;
            }
            Debug.Log($"PLAYTEST seed {seed} END {game.Clock / 60:0} min in {watch.Elapsed.TotalSeconds:0} s, winner {(game.Winner == null ? "none" : game.Winner.Name)}, first blood {fought / 60:0.0} | You {string.Join(", ", times[0])} | Rival {string.Join(", ", times[1])} | landings {string.Join("/", game.Computers.Select(c => c.Landings))} | first patron {pious[0]:0.0}/{pious[1]:0.0} | slowest: {slowAt} | {game.Map.Nav.DeadEnds} dead ends");
            for (int i = 0; i < 2; i++) Assert.GreaterOrEqual(last[i], game.Winner != null ? 1 : 3, game.Players[i].Name + " grows through the ages: " + string.Join(", ", times[i])); Assert.Greater(game.Computers.Sum(c => c.Landings), 0, "somebody attacks");
        }

        /// <summary>When a land bridge joins both homes, the rival walks over it and needs no ships.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator TheRivalComesOverTheLandBridge()
        {
            yield return Load(1, true, CivKind.Greeks, CivKind.Germans); game.Computers.RemoveAll(c => c.Me == Me); game.Fog.Revealed = true; var rival = game.Computers[0]; var sites = game.Map.Bridges.Select(b => (a: game.Map.HearthSites(b.A), b: game.Map.HearthSites(b.B))).First(p => p.a.Count > 0 && p.b.Count > 0); HearthSite mine = sites.a[0], theirs = sites.b[0]; Assert.IsTrue(game.SameLand(mine.Position, theirs.Position));
            Assert.IsTrue(Me.Ship.Found(mine)); Assert.IsTrue(Foe.Ship.Found(theirs)); Run(200, () => Me.Hearth && Me.Hearth.Complete && Foe.Hearth); Assert.IsTrue(game.SameLand(Me.Home.Doorstep, Foe.Home.Doorstep), "one land"); Rich(Me); for (int i = 0; i < 3; i++) Put(Me, BuildingKind.House, 26, true); for (int i = 0; i < 10; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep);
            bool sailed = false, crossed = false; float first = 0; var watch = System.Diagnostics.Stopwatch.StartNew(); while (Me.Losses == 0 && game.Clock < 60 * 40 && watch.Elapsed.TotalSeconds < 130) { Run(5, () => { sailed |= Foe.Soldiers.Any(s => s.Aboard); crossed |= Foe.Soldiers.Any(s => s.Present && game.Map.OnBridge(s.transform.position)); return Me.Losses > 0; }); if (first == 0 && rival.Landings > 0) first = game.Clock; yield return null; }
            Debug.Log($"PLAYTEST by land: first attack {first / 60:0.0}, first loss {game.Clock / 60:0.0} min, crossed {crossed}, sailed {sailed}, {Foe.CountOf(UnitKind.Transport)} transports, {watch.Elapsed.TotalSeconds:0} s"); Assert.Greater(Me.Losses, 0, "they arrive"); Assert.IsTrue(crossed, "over the bridge"); Assert.IsFalse(sailed, "on foot");
        }

        /// <summary>One soldier is left of an attack across the sea. The others do not wait at home until that one has fallen as well.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator ALostAttackIsFollowedByTheNext()
        {
            yield return Load(2, true, CivKind.Greeks, CivKind.Germans); game.Computers.RemoveAll(c => c.Me == Me); game.Fog.Revealed = true; var rival = game.Computers[0]; Island far = game.Map.IslandAt(game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).OrderBy(s => Game.Flat(s.Anchorage, Foe.Ship.transform.position)).First().Position);
            var site = game.Map.Islands.Where(i => i != far).SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(Me.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, Me.Ship.transform.position)).First(); Assert.IsTrue(Me.Ship.Found(site)); Run(200, () => Me.Hearth && Me.Hearth.Complete);
            for (int i = 0; i < 160 && rival.Landings == 0; i++) { Run(10); yield return null; } Assert.AreEqual(1, rival.Landings, "the first attack"); Run(5); var there = Foe.Soldiers.Where(s => s.Present && game.SameLand(s.transform.position, Me.Home.Doorstep)).ToList(); Assert.Greater(there.Count, 4); var left = there[0]; foreach (var s in there.Skip(1)) s.Hurt(99999, null);
            float then = game.Clock; for (int i = 0; i < 80 && rival.Landings < 2; i++) { Run(10, () => { left.Heal(9999); Me.Home.Heal(9999); return false; }); yield return null; } Debug.Log($"PLAYTEST next attack after {(game.Clock - then) / 60:0.0} min, {rival.Mood}, the one who was left {(left.Here() ? "lives" : "is gone")}"); Assert.IsTrue(left.Here()); Assert.AreEqual(2, rival.Landings, "the next attack");
        }

        /// <summary>A player who settles but never fights back: the rival comes at its time and finishes the match, a peaceful one never does.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator TheRivalFinishesAPassivePlayer([Values] Difficulty level)
        {
            yield return Load(2, true, CivKind.Greeks, CivKind.Germans, level); game.Computers.RemoveAll(c => c.Me == Me); game.Fog.Revealed = true; var rival = game.Computers[0]; Island far = game.Map.IslandAt(game.Map.Islands.SelectMany(i => game.Map.HearthSites(i)).OrderBy(s => Game.Flat(s.Anchorage, Foe.Ship.transform.position)).First().Position);
            var site = game.Map.Islands.Where(i => i != far).SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(Me.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, Me.Ship.transform.position)).First(); Assert.IsTrue(Me.Ship.Found(site)); Run(200, () => Me.Hearth && Me.Hearth.Complete); Rich(Me); for (int i = 0; i < 4; i++) Put(Me, BuildingKind.House, 26, true); for (int i = 0; i < 14; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep);
            float landed = 0, lost = 0; var watch = System.Diagnostics.Stopwatch.StartNew(); while (game.Winner == null && game.Clock < 60 * 55 && watch.Elapsed.TotalSeconds < 130) { Run(10); if (landed == 0 && rival.Landings > 0) landed = game.Clock; if (lost == 0 && Me.Losses > 0) lost = game.Clock; yield return null; }
            Debug.Log($"PLAYTEST passive {level}: first attack {landed / 60:0.0}, first loss {lost / 60:0.0}, {rival.Landings} attacks, winner {(game.Winner == null ? "none" : game.Winner.Name)} after {game.Clock / 60:0.0} min, rival in the {Foe.Age} Age with {Foe.Soldiers.Count()} troops, {Me.Buildings.Count()} buildings left, {watch.Elapsed.TotalSeconds:0} s");
            if (level == Difficulty.Peaceful) { Assert.IsNull(game.Winner); Assert.AreEqual(0, rival.Landings, "stays at home"); } else Assert.AreEqual(Foe, game.Winner, "the rival wins");
        }
    }
}
