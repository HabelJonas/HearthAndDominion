using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The rival. It settles, grows through all five ages, researches, prays, defends itself and lands troops on your shore. It pays the same costs and uses the same commands as a person.</summary>
    public sealed partial class ComputerPlayer
    {
        public readonly Player Me; readonly Game game; readonly Dice random; readonly Difficulty level; float timer, retry, rebalance, plan, war, scout;
        /// <summary>The people this computer wages war on at the moment. It keeps to one enemy until that one is beaten, or until another one is more of a danger.</summary>
        Player Foe { get { if (foe == null || foe.Defeated || foe.Allied(Me)) foe = Rival(); return foe; } }
        Player foe; float[] grudges; IEnumerable<Player> Foes => game.Players.Where(p => !p.Allied(Me) && !p.Defeated);
        /// <summary>The closest one comes first, those with a small army before those with a large one, and whoever attacks this people or its allies before all others.</summary>
        Player Rival() => Foes.OrderBy(p => (p.Home && Me.Home ? Game.Flat(p.Home.transform.position, Me.Home.transform.position) * (game.SameShore(p.Home.Doorstep, Me.Home.Doorstep) ? .5f : 1) : 900) + p.Soldiers.Count() * 6 - Mathf.Min(500, grudges?[p.Index] ?? 0)).FirstOrDefault() ?? game.Players.First(p => p != Me);
        void Resent(Player who, float much) { if (who.IsWild || who.Allied(Me)) return; grudges ??= new float[MatchSetup.Most]; grudges[who.Index] += much; }
        /// <summary>For tests and tuning: what the computer is up to.</summary>
        public string Mood => $"{stage}, {force.Count} in the field, {Landings} landings, {Fortress}{(gap ? gathered ? ", storms" : ", gathers" : "")}"; public int Landings { get; private set; }

        public ComputerPlayer(Game game, Player player, Difficulty difficulty)
        {
            this.game = game; Me = player; level = difficulty; random = new Dice(game.Seed * 7 + player.Index); player.Handicap = difficulty switch { Difficulty.Easy => .78f, Difficulty.Peaceful => .9f, Difficulty.Hard => 1.25f, _ => 1 };
        }
        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

        public void Tick(float dt)
        {
            if ((timer += dt) < .5f) return; float t = timer; timer = 0; retry -= t; rebalance -= t; plan -= t; war -= t; scout -= t;
            if (!Me.Home) { Settle(); return; } if (!Me.Home.Complete) return;
            Extinguish(); Assign(); if (plan <= 0) { plan = 1; Grow(); Build(); Rescue(); Fortify(); Research(); Recruit(); Arm(); Worship(); Trade(); } Sea(); if (war <= 0) { war = 1; War(); Garrison(); }
        }

        // ---------- a home ----------
        void Settle()
        {
            var ship = Me.Ship; if (!ship.Here() || ship.IsFounding || retry > 0) return;
            retry = 5; HearthSite? best = null; float bd = float.MaxValue;
            foreach (var island in game.Map.Islands)
                foreach (var s in game.Map.HearthSites(island))
                {
                    float d = Vector3.Distance(ship.transform.position, s.Anchorage) + (game.Players.Exists(p => p != Me && p.Home && game.Map.IslandAt(p.Home.transform.position) == island) ? 2000 : 0);
                    if (!game.IsHearthNear(s.Position) && game.Map.Nav.SameRegion(ship.transform.position, s.Anchorage) && d < bd) { bd = d; best = s; }
                }
            if (best.HasValue) ship.Found(best.Value);
        }

        // ---------- work ----------
        static readonly float[][] Shares = { new[] { .43f, .32f, .12f, .13f, 0 }, new[] { .34f, .31f, .09f, .12f, .14f }, new[] { .29f, .32f, .09f, .13f, .17f }, new[] { .25f, .33f, .09f, .13f, .20f }, new[] { .25f, .35f, .10f, .08f, .22f } };
        BuildingKind? NextLandmark => Me.NextAge == Me.Age ? null : Me.LandmarksFor(Me.NextAge).ElementAt((game.Seed + Me.Index + (int)Me.Age) % 2);
        float Goal(ResourceKind k) { var c = NextLandmark is { } l && !Me.LandmarkInWork ? Balance.Buildings[l].Cost : new Cost(250, 250, 0, 120, 200); return Mathf.Max(60, c[k]) * .8f + 60 + Store(k) + (k == ResourceKind.Stone && Fortifies ? 240 : 0); }
        float Wanted(ResourceKind k, int hands) { if (k >= ResourceKind.Bread) return Crafters(k); float full = Me.Stock[k] / Goal(k); return (hands - crafts) * Shares[(int)Me.Age][(int)k] * (full > 4 ? .02f : full > 2.5f ? .15f : full > 1.4f ? .5f : full < .3f ? 1.7f : full < .7f ? 1.25f : 1) + (Me.Uses(k) && Me.MealsLeft(k) < 4 ? 2 : 0); }

        ResourceNode Job(ResourceKind k) => game.FindNode(Me, k, Me.Home.Doorstep, 130) ?? game.FindNode(Me, k, Me.Home.Doorstep, 260);
        ResourceNode NextJob(int hands) { foreach (var k in Jobs.OrderByDescending(k => Wanted(k, hands) - Me.Gatherers(k))) { if (k >= ResourceKind.Bread && Wanted(k, hands) - Me.Gatherers(k) < .4f) continue; var n = Job(k); if (n) return n; } return null; }

        void Assign()
        {
            var workers = Me.Villagers.Where(v => !v.IsHunter && v.Present).ToList(); int hands = workers.Count, building = workers.Count(v => v.Task == VillagerTask.Building), masons = workers.Count(v => v.Site && v.Site.IsWall); if (!workers.Exists(v => v.IsIdle) && rebalance > 0) return; Plan();
            foreach (var v in workers)
            {
                if (!v.IsIdle) continue; if (!AtHome(v.transform.position)) { if (game.Map.Nav.Frozen && !Cracks && game.SameLand(v.transform.position, Me.Home.Doorstep)) v.MoveTo(Me.Home.Doorstep); continue; }
                var site = Me.Buildings.Where(b => !b.Complete && !b.CutOff && b.Kind != BuildingKind.Hearth && (!b.IsWall || masons < 3 + hands / 12) && b.Builders < (b.Info.Landmark ? 6 : b.Info.Part == WallPart.Piece ? 1 : 2)).OrderBy(b => b.Foot.Distance(v.transform.position) + (b.Info.Closes ? 40 : 0)).FirstOrDefault(); if (site && building < hands * .5f + 1) { v.Build(site); building++; if (site.IsWall) masons++; continue; }
                var node = NextJob(hands); if (node) v.Gather(node);
            }
            if (rebalance > 0) return; rebalance = 5; Watch(); // now and then one villager moves to where hands are missing
            var low = Jobs.OrderByDescending(k => Wanted(k, hands) - Me.Gatherers(k)).First(k => k < ResourceKind.Bread && !Year.IsWinter || k == ResourceKind.Gold || Job(k)); var high = Jobs.OrderBy(k => Wanted(k, hands) - Me.Gatherers(k)).First(); float room = low >= ResourceKind.Bread ? .4f : .8f; if (Wanted(low, hands) - Me.Gatherers(low) > room && Me.Gatherers(high) - Wanted(high, hands) > room) { var mover = workers.FirstOrDefault(v => v.GatheringKind == high && v.Task == VillagerTask.Gathering && v.Carrying < 1 && Spare(v)); var target = Job(low); if (mover && target) mover.Gather(target); }
            var hurt = Me.Buildings.FirstOrDefault(b => b.Complete && !b.Burning && !b.Fades && !b.CutOff && b.Life < .7f && game.Clock - b.HurtAt > 12 && b.Builders < 2); if (hurt) workers.OrderBy(v => hurt.Foot.Distance(v.transform.position)).FirstOrDefault(v => v.Task == VillagerTask.Gathering)?.Build(hurt);
            var mark = Me.LandmarkInWork; if (mark && !mark.CutOff && mark.Builders < Mathf.Min(6, hands / 4)) workers.Where(v => v.Task == VillagerTask.Gathering && v.Carrying < 2).OrderBy(v => mark.Foot.Distance(v.transform.position)).FirstOrDefault()?.Build(mark);
        }

        static readonly int[] Hands = { 13, 24, 34, 42, 46 };
        /// <summary>Minutes before which the computer does not start the next landmark, so that every age has its time.</summary>
        static readonly float[] Patience = { 4.5f, 10, 17, 26 };
        bool MayAdvance => Me.Age < Age.Dominion && game.Clock > 60 * Patience[(int)Me.Age] * level switch { Difficulty.Easy => 1.5f, Difficulty.Peaceful => 1.2f, Difficulty.Hard => .75f, _ => 1 } && (Me.Age == Age.Landfall || level == Difficulty.Peaceful || Me.Soldiers.Count() >= Strength[(int)Me.Age] * Zeal * .4f);
        /// <summary>True while everything is kept for the next landmark.</summary>
        bool Saving => NextLandmark is { } l && !Me.LandmarkInWork && Me.People >= Balance.Buildings[l].People && !alarmed && MayAdvance;
        /// <summary>Nobody can pray yet, although a church is allowed. It comes first, and what it costs is not spent on walls or troops. Otherwise there would never be enough stone for it.</summary>
        bool Godless => Me.Age >= Age.Stronghold && !alarmed && !Me.Buildings.Any(b => b.Info.Prayers);
        bool Affords(Cost c, float spare = 1) { Cost keep = Saving ? Balance.Buildings[NextLandmark.Value].Cost : default, church = Godless ? Balance.Buildings[BuildingKind.Temple].Cost : default; foreach (var k in Balance.Resources) if (c[k] > 0 && Me.Stock[k] < c[k] * spare + keep[k] + church[k] + Kept(k)) return false; return true; }

        void Grow()
        {
            if (Year.IsWinter && Me.MealsLeft(ResourceKind.Food) < 5) return; int waiting = Me.Buildings.Sum(b => b.Queue.Count(q => q == UnitKind.Villager)), hands = Me.VillagerCount + waiting;
            if (hands >= Hands[(int)Me.Age] * (level == Difficulty.Easy ? .75f : 1)) return; int need = NextLandmark is { } l ? Balance.Buildings[l].People : 0;
            foreach (var b in Me.Buildings) if (b.Complete && b.Queued == 0 && b.Trains.Contains(UnitKind.Villager) && (Me.People + waiting < need || Affords(Me.CostOf(UnitKind.Villager)))) { b.Train(UnitKind.Villager); waiting++; }
            var lodge = Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.HunterLodge && b.Complete); if (lodge && lodge.Queued == 0 && Me.CountOf(UnitKind.Hunter) < (Me.Age == Age.Landfall ? 2 : game.Setup.Winters ? 5 : 4) && game.FindPrey(Me, lodge.transform.position, 140, true) && Affords(Me.CostOf(UnitKind.Hunter))) lodge.Train(UnitKind.Hunter);
        }

        // ---------- building ----------
        int Count(BuildingKind k) => Me.Buildings.Count(b => b.Kind == k);
        /// <summary>How often a place was free, but had no way to it. After a few of those the search goes on another time.</summary>
        [Unsaved] int closed;
        /// <summary>How often in a row no place was found for a building. The longer the search lasts, the farther away from home it goes.</summary>
        [Unsaved] Dictionary<BuildingKind, int> searched; // empty after loading as well, so it is made when it is needed
        /// <summary>A building site that nobody gets to is given up. It would keep everything else waiting, a landmark even the next age.</summary>
        void GiveUp() { var lost = Me.Buildings.FirstOrDefault(b => !b.Complete && b.CutOff && !b.Info.Closes && b.Kind != BuildingKind.Hearth && (b.Progress < .05f || !Open(Me.Home.Doorstep, b))); if (lost) game.Demolish(lost); }
        void Build()
        {
            GiveUp(); int sites = Me.Buildings.Count(b => !b.Complete && !b.Info.Closes), people = Me.People; if (sites >= (Me.VillagerCount > 20 ? 3 : Me.VillagerCount > 9 ? 2 : 1)) return; int soon = people + Me.Buildings.Sum(b => b.Queued);
            if (Dig()) return;
            int coming = Me.Buildings.Count(b => !b.Complete && b.Info.Housing > 0) * 5; if (soon >= Me.Housing + coming - (Me.Age == Age.Landfall ? 1 : 4) && Me.Housing + coming < Balance.MaxPeople) { Place(BuildingKind.House, 24, 90, false); return; }
            if (NextLandmark is { } l && MayAdvance && game.WhyNot(Me, l) == null && Me.Stock.Has(Balance.Buildings[l].Cost)) { if (Place(l, 34, Me.Buildings.Count(b => !b.IsWall) > 25 ? 230 : 130, false)) return; }
            foreach (var (kind, count, near, far) in Wishes(people)) if (Count(kind) < count) { if (kind == BuildingKind.Tavern ? PlaceTavern() : Place(kind, near, far, kind != BuildingKind.Temple || !Godless)) return; if (!Me.Stock.Has(Balance.Buildings[kind].Cost) && random.Next(2) == 0) return; }
            if (Towers()) return; if (people > 8 && random.Next(3) == 0) Store();
        }

        IEnumerable<(BuildingKind, int, float, float)> Wishes(int people)
        {
            if (people >= 6) yield return (BuildingKind.FisherHut, people > 30 ? game.Setup.Winters ? 3 : 2 : 1, 24, 100); if (people >= 7) yield return (BuildingKind.HunterLodge, 1, 24, 70); if (people >= 9) yield return (BuildingKind.Workshop, 1, 22, 65); if (Me.Age == Age.Landfall) yield break;
            if (Me.Age >= Age.Stronghold) yield return (BuildingKind.Temple, 1, 26, 90); // first of all, while there is room for it: prayers help with everything else
            if (Sows) yield return (BuildingKind.Farm, Mathf.Clamp(people / 9, 1, 7), 24, 100); if (game.Setup.Goods && people >= 15) yield return (BuildingKind.Bakery, 1, 22, 70); yield return (BuildingKind.Barracks, 1, 26, 75); yield return (BuildingKind.ArcheryRange, 1, 26, 80); if (Sails) yield return (BuildingKind.Dock, 1, 26, 130); yield return (BuildingKind.ForesterLodge, 1 + (int)Me.Age / 2, 26, 80); yield return (BuildingKind.Smithy, 1, 26, 80); yield return (BuildingKind.Lookout, 1, 30, 60);
            if (Me.Age == Age.Settlement) yield break; if (game.Setup.Goods) { yield return (BuildingKind.Tavern, Taverns, 20, 70); yield return (BuildingKind.Brewery, 1, 24, 80); if (Me.Age >= Age.Kingdom) yield return (BuildingKind.Weaver, 1, 24, 90); } yield return (BuildingKind.Stable, 1, 28, 90); yield return (BuildingKind.Lookout, 2, 30, 70); if (level != Difficulty.Peaceful) yield return (BuildingKind.SiegeWorkshop, 1, 30, 100); if (Me.Age == Age.Stronghold) yield break; if (level != Difficulty.Easy) yield return (BuildingKind.Castle, 1, 40, 130);
            if (game.Setup.Goods && people > 70) { yield return (BuildingKind.Brewery, 2, 24, 100); yield return (BuildingKind.Bakery, 2, 24, 100); yield return (BuildingKind.Weaver, 2, 24, 110); } yield return (BuildingKind.Barracks, 2, 28, 110); yield return (BuildingKind.ArcheryRange, 2, 28, 110); yield return (BuildingKind.Stable, 2, 28, 110);
        }

        /// <summary>A storehouse where villagers walk too far.</summary>
        void Store()
        {
            var info = Balance.Buildings[BuildingKind.Storehouse]; if (!Affords(info.Cost)) return;
            foreach (var k in new[] { ResourceKind.Wood, ResourceKind.Stone, ResourceKind.Gold })
            {
                if (Me.Gatherers(k) < 2) continue; var v = Me.Villagers.FirstOrDefault(x => x.GatheringKind == k); var n = v ? game.FindNode(Me, k, v.transform.position, 30) : null; if (!n) continue; var drop = game.NearestDropOff(Me, n.transform.position, k); if (drop && drop.Foot.Distance(n.transform.position) < 30) continue;
                for (int i = 0; i < 30; i++) { float a = Range(0, 6.28f); var p = game.Map.OnGround(n.transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Range(9, 18)); if (TryPut(BuildingKind.Storehouse, p, Look(p))) return; }
            }
        }

        Quaternion Look(Vector3 p) { var d = Me.Home.transform.position - p; d.y = 0; return d.sqrMagnitude > 1 ? Quaternion.LookRotation(d) : Quaternion.identity; }
        bool Place(BuildingKind kind, float near, float far, bool patient)
        {
            var info = Balance.Buildings[kind]; if (game.WhyNot(Me, kind) != null) return false; if (patient ? !Affords(info.Cost) : !Me.Stock.Has(info.Cost)) return false;
            closed = 0; searched ??= new(); int failed = searched.GetValueOrDefault(kind); far = Mathf.Max(far, Mathf.Min(far * (1 + failed * .04f), 240)); int tries = info.Landmark ? 200 : info.Radius > 9 ? 90 : 26; for (int i = 0; i < tries && closed < 4; i++)
            {
                float a = Range(0, Mathf.PI * 2), d = Mathf.Lerp(near, far, Mathf.Pow((float)random.NextDouble(), 1.4f)); var p = game.Map.OnGround(Me.Home.transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d);
                var turn = Look(p); if (Balance.AtShore(kind) && !game.Map.FindShoreSite(kind, p, 22, out p, out turn) || i < tries * .7f && !Balance.AtShore(kind) && !Within(p) || IsHole(p, info.Radius + 6)) continue; if (TryPut(kind, p, turn)) { searched.Remove(kind); return true; }
            }
            searched[kind] = failed + 1; return false;
        }
        bool TryPut(BuildingKind kind, Vector3 p, Quaternion turn)
        {
            if (!Suits(kind, ref p, ref turn)) return false; if (!Way(Me.Home.Doorstep, p)) { closed++; return false; } var b = game.PlaceBuilding(Me, kind, p, turn); if (!b) return false; int n = b.Info.Landmark ? Mathf.Clamp(Me.VillagerCount / 4, 2, 6) : 2;
            foreach (var v in Me.Villagers.Where(v => v.Present && !v.IsHunter && v.Task is VillagerTask.Idle or VillagerTask.Gathering && game.SameShore(v.transform.position, p)).OrderBy(v => Game.Flat(v.transform.position, p) + v.Carrying * 2).Take(n).ToList()) v.Build(b);
            if (b.Trains.Any()) b.RallyPoint = kind == BuildingKind.Dock || b.Trains.Contains(UnitKind.Villager) || b.Info.Prayers || kind == BuildingKind.HunterLodge ? null : Muster(); return true;
        }
        /// <summary>Puts it on its squares and asks whether it is a good place.</summary>
        bool Suits(BuildingKind kind, ref Vector3 p, ref Quaternion turn) { Game.Fit(kind, ref p, ref turn); return (Balance.AtShore(kind) || !OnRing(kind, p, turn)) && AtHome(p) && !Crammed(kind, p, turn) && game.CanPlace(Me, kind, p, turn, out _); }
        /// <summary>The rival leaves a way between its buildings, a wider one around the large ones.</summary>
        bool Crammed(BuildingKind kind, Vector3 p, Quaternion turn) { var foot = Game.FootOf(kind, p, turn); foreach (var b in Me.Buildings) if (foot.Overlaps(b.Foot, Raster.Side * (InfoOf(kind).Radius > 7 && b.Info.Radius > 7 ? 2 : 1) - .1f)) return true; return Buries(kind, p, turn, foot); }
        /// <summary>A building on a slope stands on levelled ground, and the bank of it must not bury the doorstep of the Hearth.</summary>
        bool Buries(BuildingKind kind, Vector3 p, Quaternion turn, Footprint foot) { if (!Me.Home || foot.Distance(Me.Home.Doorstep) > 10) return false; game.Level(kind, p, turn, out float level); return Mathf.Abs(level - Me.Home.transform.position.y) > 1.5f; }
        Vector3 Muster() { var h = Me.Home; game.Map.Nav.NearestOn(h.Doorstep + (h.Doorstep - h.transform.position).normalized * 14, h.Doorstep, 40, out var p); return game.Map.OnGround(p); }

        // ---------- improvements ----------
        static readonly Upgrade[] Favourites = { Upgrade.Axes, Upgrade.Picks, Upgrade.Boots, Upgrade.HuntingBows, Upgrade.DeepShaft, Upgrade.Baskets, Upgrade.FamilyRooms, Upgrade.Plough, Upgrade.Nets, Upgrade.Blades1, Upgrade.Armor1, Upgrade.TownWatch, Upgrade.GreatFire, Upgrade.TiledStoves, Upgrade.Minstrels, Upgrade.StoneOvens, Upgrade.Blades2, Upgrade.Armor2, Upgrade.Devotion, Upgrade.Fletching, Upgrade.ShieldWall, Upgrade.Handcarts, Upgrade.SteelTools, Upgrade.CropRotation, Upgrade.BroadLooms, Upgrade.GreatVats, Upgrade.Cellars, Upgrade.Cisterns, Upgrade.FireBrigade, Upgrade.Breeding, Upgrade.Blades3, Upgrade.Armor3, Upgrade.Drill, Upgrade.FireArrows, Upgrade.Stirrups, Upgrade.StrongHulls, Upgrade.BigSails, Upgrade.Masonry, Upgrade.SiegeCraft, Upgrade.ThickWalls, Upgrade.Winches, Upgrade.Battlements, Upgrade.Herbs, Upgrade.Nursery, Upgrade.ArrowSlits, Upgrade.GameKeeping, Upgrade.Sermons, Upgrade.Spyglass };
        void Research()
        {
            if (Me.Buildings.Count(b => b.Making != null) >= 1 + (int)Me.Age) return;
            foreach (var u in Favourites) { if (Me.Upgrades.Contains(u) || Balance.Upgrades[u].Age > Me.Age || !Affords(Me.CostOf(u), 1.25f)) continue; var shop = Me.Buildings.FirstOrDefault(b => b.CanMake(u)); if (shop && shop.Make(u)) return; }
        }

        // ---------- merchants ----------
        void Trade()
        {
            if (Me.WhyNotTrade() != null) return; var s = Me.Stock; for (int i = 0; i < Balance.Trades.Length; i++)
            {
                var t = Balance.Trades[i]; if (t.Sell ? s[t.Kind] > Goal(t.Kind) * 2.2f + t.Amount && s[ResourceKind.Gold] < Goal(ResourceKind.Gold) * 2 && Me.PriceOf(i) > t.Gold * .5f : s[t.Kind] < Goal(t.Kind) * .5f && s[ResourceKind.Gold] > Goal(ResourceKind.Gold) * .8f + Me.PriceOf(i) && Me.PriceOf(i) < t.Gold * 1.6f) Me.Trade(i);
            }
        }

        // ---------- faith ----------
        void Worship()
        {
            var temple = Me.Buildings.FirstOrDefault(b => b.Complete && b.Info.Prayers); if (!temple) return; var monks = Me.Monks.Where(m => m.Present).ToList();
            var school = Me.Buildings.FirstOrDefault(b => b.Trains.Contains(UnitKind.Monk) && b.Queued == 0 && b.WhyNot(UnitKind.Monk) == null); if (school && Me.CountOf(UnitKind.Monk) < Mathf.Min(6, 1 + (int)Me.Age) && Affords(Me.CostOf(UnitKind.Monk))) school.Train(UnitKind.Monk);
            foreach (var m in monks)
            {
                if (m.Carrying) { if (m.IsIdle) m.BringRelic(game.NearestTemple(Me, m.transform.position)); continue; }
                var foe = m.Rest <= 0 && m.Converting == null ? Foes.SelectMany(p => p.Entities).FirstOrDefault(e => e is Soldier { Present: true } && Monk.CanConvert(e) && Game.Flat(e.transform.position, m.transform.position) < 24) : null; if (foe) { m.Convert((Unit)foe); continue; }
                if (!m.IsIdle && !m.IsPraying) continue; var relic = game.Relics.FirstOrDefault(r => !r.Carrier && !r.Home && (Year.Great ? game.SameLand(r.transform.position, m.transform.position) : game.SameShore(r.transform.position, m.transform.position))); if (relic && monks.IndexOf(m) == 0) m.Fetch(relic); else if (m.IsIdle) { foreach (var b in Me.Buildings) if (b.Praying < Balance.PrayerPlaces && m.Pray(b)) break; }
            }
            Congregate(temple); float faith = Me.Stock[ResourceKind.Faith]; var beast = Me.Buildings.FirstOrDefault(b => b.Trains.Contains(UnitKind.Beast) && b.Queued == 0); if (beast && beast.WhyNot(UnitKind.Beast) == null && level != Difficulty.Peaceful && Affords(Me.CostOf(UnitKind.Beast)) && beast.Train(UnitKind.Beast)) return; bool fights = Me.Soldiers.Count(s => s.IsAttacking) > 4;
            foreach (var kind in game.BlessingsOf(Me))
            {
                if (game.WhyNot(Me, kind) != null) continue; Vector3? at = null;
                bool now = kind switch
                {
                    Blessing.MartinsSummer or Blessing.Persephone => Freezes, Blessing.Harvest => faith > (game.WinterFor(Me) ? 290 : 170) && !Me.Blessed, Blessing.Healing => Me.Soldiers.Count(s => s.Life < .55f) > 5, Blessing.Wrath => fights && !Me.Blessed, Blessing.Gift => faith > (game.WinterFor(Me) ? 270 : 180) || Me.MealsLeft(ResourceKind.Food) < 2 || Me.MealsLeft(ResourceKind.Water) < 2,
                    Blessing.Thunder => level != Difficulty.Peaceful && (at = Crowd()) != null, Blessing.Storm => level != Difficulty.Peaceful && (at = Fleet()) != null, _ => false
                };
                if (now && game.Cast(Me, kind, at)) return;
            }
        }
        /// <summary>Villagers pray for as many patrons as pay off: help with the work always does, help in a war only when there is one. Monks do most of it, and nobody prays on an empty stomach.</summary>
        bool devout; void Congregate(Building temple)
        {
            int meals = Mathf.Min(Me.MealsLeft(ResourceKind.Food), Me.MealsLeft(ResourceKind.Water)); if (Me.VillagerCount < 12 || meals < 2) devout = false; else if (meals > 3) devout = true; int want = !devout ? 0 : level == Difficulty.Easy ? 1 : alarmed || force.Count > 0 ? 3 : 2, need = want == 0 ? 0 : Balance.PrayersFor(want, Me.People), have = Me.Prayers(true);
            if (have < need && temple.Praying < Balance.PrayerPlaces - 1) Me.Villagers.Where(v => v.Present && !v.IsHunter && v.Task is VillagerTask.Idle or VillagerTask.Gathering && v.Carrying < 4 && Spare(v) && game.SameShore(v.transform.position, temple.transform.position)).OrderBy(v => Game.Flat(v.transform.position, temple.transform.position)).FirstOrDefault()?.Pray(temple);
            else if (have > need + (need > 0 ? 1 : 0)) foreach (var b in Me.Buildings) if (b.Congregation.OfType<Villager>().FirstOrDefault() is { } lay) { lay.Rise(); return; }
        }
        Vector3? Crowd() { foreach (var p in Foes) foreach (var s in p.Soldiers) if (s.Present && s.IsAttacking && p.Soldiers.Count(o => o.Present && Game.Flat(o.transform.position, s.transform.position) < 10) > 4) return s.transform.position; return null; }
        Vector3? Fleet() { foreach (var p in Foes) foreach (var s in p.Ships) if (Me.Ships.Any(o => Game.Flat(o.transform.position, s.transform.position) < 60) || Game.Flat(s.transform.position, Me.Home.transform.position) < 90) return s.transform.position; return null; }

        // ---------- army ----------
        static readonly int[] Strength = { 0, 9, 20, 32, 46 };
        float Zeal => level switch { Difficulty.Easy => .6f, Difficulty.Peaceful => .4f, Difficulty.Hard => 1.15f, _ => 1 };
        void Recruit()
        {
            int have = Me.Soldiers.Count(s => !s.IsSiege) + Me.Buildings.Sum(b => b.Queue.Count(q => q >= UnitKind.Spearman && q <= UnitKind.Champion)); bool urgent = alarmed && have < 40; if (have >= Strength[(int)Me.Age] * Zeal && !urgent) return; if (Saving && !urgent && have > Strength[(int)Me.Age] * Zeal * .5f) return;
            float horse = 0, foot = 0, bows = 0, all = 1; foreach (var s in Foes.SelectMany(p => p.Soldiers)) { all++; if (s.Class == UnitClass.Cavalry) horse++; else if (s.Class == UnitClass.Infantry) foot++; else if (s.Class == UnitClass.Ranged) bows++; } // answer what the enemy brings
            var want = new Dictionary<UnitKind, float> { [UnitKind.Spearman] = .36f + horse / all * .5f, [UnitKind.Archer] = .36f + foot / all * .4f, [UnitKind.Rider] = .2f + bows / all * .4f, [UnitKind.Champion] = .3f };
            foreach (var (kind, share) in want.OrderByDescending(w => w.Value - Me.CountOf(w.Key) / (have + 1f))) { var b = Me.Buildings.Where(b => b.Queued < 2 && b.WhyNot(kind) == null).OrderBy(b => b.Queued).FirstOrDefault(); if (b && (urgent ? Me.Stock.Has(Me.CostOf(kind)) : Affords(Me.CostOf(kind))) && b.Train(kind)) { b.RallyPoint ??= Muster(); return; } }
        }

        void Sea()
        {
            if (Me.Ship.Here() && !Me.Ship.Stuck && !Me.Ship.IsMoving && !Me.Ship.IsFounding && Me.Ship.Passengers.Count == 0 && !Me.Ship.IsLanding && stage == Stage.Home && scout <= 0 && !Me.Ship.IsUnloading) { scout = 2; if (Me.Ship.Loaded > 150 && Me.Ship.Unload()) return; Flotsam best = null; float bd = 260; foreach (var f in game.Flotsam) { float d = Game.Flat(f.transform.position, Me.Ship.transform.position); if (d < bd) { bd = d; best = f; } } if (best) Me.Ship.SailTo(best.transform.position); else if (Me.Ship.Loaded > 1) Me.Ship.Unload(); }
        }

        enum Stage { Home, Boarding, Sailing, Fighting }
        Stage stage; readonly List<Soldier> force = new(); readonly List<Ship> convoy = new(); float since, restless, follow; bool alarmed; float alarmTime = -99; Vector3 alarmAt; Entity goal;

        public void Alarm(Entity e, Entity by)
        {
            if (!by.Here() || !Me.Home || (by is Animal && e is not Villager and not Monk) || Game.Flat(e.transform.position, Me.Home.transform.position) > (e is Soldier ? 130 : 210)) return; if (by is not Animal) { alarmed = true; alarmTime = game.Clock; alarmAt = by.transform.position; Resent(by.Owner, 6); } // what happens far away is no danger to the home
            if (!game.SameLand(e.transform.position, Me.Home.Doorstep)) return; if (game.Clock - lastCall < 2) return; lastCall = game.Clock; foreach (var s in Me.Soldiers) if (s.IsIdle && !s.Bound && !force.Contains(s) && game.CanFight(s, by)) s.AttackMove(by.transform.position);
        }
        float lastCall = -9, lastHelp = -99;
        /// <summary>An ally is attacked. Whoever does that becomes the next goal, and if one can walk there, half of the idle soldiers come at once.</summary>
        public void Help(Entity e, Entity by)
        {
            if (!by.Here() || by is Animal || !Me.Home) return; Resent(by.Owner, 3); if (alarmed || game.Clock - lastHelp < 12 || level == Difficulty.Peaceful || Game.Flat(e.transform.position, Me.Home.transform.position) > 420 || !game.SameLand(e.transform.position, Me.Home.Doorstep)) return; lastHelp = game.Clock;
            var idle = Me.Soldiers.Where(s => s.Present && s.IsIdle && !s.Bound && !force.Contains(s) && game.CanFight(s, by)).ToList(); foreach (var s in idle.Take(idle.Count / 2)) s.AttackMove(by.transform.position);
        }

        void War()
        {
            since += 1; if (alarmed && game.Clock - alarmTime > 25) alarmed = false; force.RemoveAll(s => !s || !s.Alive || s.Owner != Me); convoy.RemoveAll(s => !s.Here()); MindTheIce();
            if (level == Difficulty.Peaceful || !Foe.Home && Foe.Buildings.Count() == 0) return;
            switch (stage)
            {
                case Stage.Home: if (game.Players.Count > 2 && ((int)since) % 20 == 0) { foe = Rival(); if (grudges != null) for (int i = 0; i < grudges.Length; i++) grudges[i] *= .9f; } Prepare(); break;
                case Stage.Boarding: Embark(); break;
                case Stage.Sailing:
                    if (convoy.TrueForAll(s => s.Passengers.Count == 0) || since > 120) { stage = Stage.Fighting; since = 0; Landings++; sent = force.Count; foreach (var s in convoy) if (s.Passengers.Count == 0) s.Approach(Muster()); } else foreach (var s in convoy) if (s.Passengers.Count > 0 && !s.IsLanding && !s.IsMoving) SetCourse(s); break;
                case Stage.Fighting: Fight(); break;
            }
            Linger(); BringHome();
        }
        readonly List<Soldier> rest = new(); int sent;
        /// <summary>The few who are left of an attack across the sea go on alone, and the next wave takes them along.</summary>
        void Linger()
        {
            rest.RemoveAll(s => !s.Here() || s.Owner != Me || force.Contains(s)); if (rest.Count == 0) return; var ahead = stage == Stage.Fighting ? force.FirstOrDefault(s => s.Here()) : null;
            foreach (var s in rest) if (ahead && Joined(s.transform.position, ahead.transform.position)) force.Add(s); else if (s.IsIdle && Foe.Buildings.Where(b => !Holds(b) && Joined(b.transform.position, s.transform.position)).OrderBy(b => b.Foot.Distance(s.transform.position)).FirstOrDefault() is { } next) s.Assault(next);
        }

        bool ByLand => Foe.Home && (game.SameShore(Foe.Home.Doorstep, Me.Home.Doorstep) || Year.Great && game.Map.Nav.Frozen && game.SameLand(Foe.Home.Doorstep, Me.Home.Doorstep));
        void Prepare()
        {
            var ready = Me.Soldiers.Where(s => s.Present && !s.Bound && s.Life > .5f && game.SameLand(s.transform.position, Me.Home.Doorstep)).ToList(); float first = level switch { Difficulty.Easy => 1020, Difficulty.Hard => 560, _ => 720 }; int size = Mathf.RoundToInt((level == Difficulty.Hard ? 8 : 9) + 6 * Mathf.Max(0, (int)Me.Age - 1) + Landings * 2); float calm = Mathf.Clamp(1.4f - since / 600, .55f, 1); // after four quiet minutes a smaller army has to do, or the war would end once there is no room for more people
            bool ice = OverIce; if (!ByLand && Sails && Me.Age > Age.Landfall) Fleet(ready.Sum(s => s.Info.People)); if (alarmed || game.Clock < first) return; bool weak = Me.Age >= Age.Kingdom && level != Difficulty.Easy && ready.Count > Foe.Soldiers.Count() * 1.5f + 4; // time to strike
            if (since < (level == Difficulty.Easy ? 260 : weak || ice && !Year.Great ? 45 : 130) || ready.Count < Mathf.Min(size * Zeal, 38) * Mathf.Min(calm, weak || ice ? .7f : 1) || Unarmed(ready)) return; if (ice && !Year.Great) ready.RemoveAll(s => s.Info.Speed < March); ready.RemoveAll(s => !Way(s.transform.position, Muster())); if (ready.Count < 4) return;
            force.Clear(); convoy.Clear(); since = 0; goal = gap = null; gathered = false; camp = default; wave.Clear(); waited = stormed = 0; int guard = Me.Age >= Age.Stronghold ? ready.Count / 6 : 0; foreach (var s in ready.OrderByDescending(s => s.Life).Take(ready.Count - guard)) force.Add(s);
            if (ByLand || ice) { stage = Stage.Fighting; Landings++; sent = force.Count; return; } var ships = Me.Ships.Where(s => s.Room == s.Info.Cargo && s.Kind == UnitKind.Transport && !s.Stuck && s != ferry).ToList(); if (ships.Count == 0) { force.Clear(); return; }
            int k = 0; foreach (var ship in ships) { int seats = ship.Info.Cargo; var crew = new List<Soldier>(); while (k < force.Count && seats >= force[k].Info.People) { seats -= force[k].Info.People; crew.Add(force[k++]); } if (crew.Count == 0) break; convoy.Add(ship); var mid = crew.Aggregate(Vector3.zero, (s, c) => s + c.transform.position) / crew.Count; ship.Approach(mid); foreach (var c in crew) c.Board(ship); }
            if (k < force.Count) force.RemoveRange(k, force.Count - k); stage = Stage.Boarding;
        }

        void Fleet(int soldiers)
        {
            var dock = Me.Buildings.FirstOrDefault(b => b.Kind == BuildingKind.Dock && b.Complete); if (!dock || dock.Queued > 0) return; int transports = Me.CountOf(UnitKind.Transport), warships = Me.CountOf(UnitKind.Warship);
            if (transports < Mathf.Clamp((soldiers + 6) / 14, soldiers > 4 ? 1 : 0, 3)) { if (Affords(Me.CostOf(UnitKind.Transport))) dock.Train(UnitKind.Transport); } else if (warships < Mathf.Min(4, (int)Me.Age) && transports > 0 && Affords(Me.CostOf(UnitKind.Warship), 1.4f)) dock.Train(UnitKind.Warship);
        }

        void Embark()
        {
            bool all = force.TrueForAll(s => s.Aboard); if (!all && since < 75) { foreach (var s in force) if (!s.Aboard && !s.IsBoarding) { var ship = convoy.FirstOrDefault(c => c.HasRoomFor(s)); if (ship) s.Board(ship); } return; }
            force.RemoveAll(s => !s.Aboard); foreach (var s in Me.Soldiers) if (s.IsBoarding) s.Stop(); if (force.Count < 4) { foreach (var s in convoy) s.Land(Muster()); stage = Stage.Home; since = 0; force.Clear(); return; }
            foreach (var s in convoy) SetCourse(s); foreach (var w in Me.Ships.Where(s => s.Kind == UnitKind.Warship)) if (Foe.Home) w.AttackMove(Landing()); stage = Stage.Sailing; since = 0;
        }
        /// <summary>A place at the edge of the enemy's settlement, not right in front of the Hearth, and with few towers around.</summary>
        Vector3 Landing() { if (goal.Here()) return goal.transform.position; var guns = Foe.Buildings.Where(b => Shoots(b) > 0).ToList(); var list = Foe.Buildings.Where(b => b.Kind != BuildingKind.Hearth && (!Foe.Home || game.SameLand(b.transform.position, Foe.Home.Doorstep))).OrderByDescending(b => (Foe.Home ? Mathf.Min(70, Game.Flat(b.transform.position, Foe.Home.transform.position)) + Range(0, 25) : Range(0, 9)) - 20 * guns.Count(g => Game.Flat(g.transform.position, b.transform.position) < Shoots(g))).ToList(); goal = list.Count > 0 ? list[0] : Foe.Home; return goal ? goal.transform.position : Me.Home.Doorstep; }
        void SetCourse(Ship s) { if (!s.Land(Landing())) { goal = Foe.Home; if (!s.Land(Landing())) s.Land(Muster()); } }

        /// <summary>Walls, gates and the towers on them are no goal of their own: they fall when they are in the way.</summary>
        bool Holds(Building b) => b.Info.Closes || b.Info.Part == WallPart.Tower && Foe.Buildings.Any(w => w.Info.Closes && w.Foot.Distance(b.Foot.Center) < 2);

        void Fight()
        {
            var active = force.Where(s => s.Present).ToList(); if (active.Count == 0) { stage = Stage.Home; since = 0; force.Clear(); return; } if (!ByLand && since > 45 && active.Count < 5 && active.Count * 2 < sent) { rest.AddRange(active); stage = Stage.Home; since = 0; force.Clear(); return; } if ((restless -= 1) > 0) return; restless = 3; var mid = active.Aggregate(Vector3.zero, (s, c) => s + c.transform.position) / active.Count;
            if (ByLand && since > 40 && (follow -= 3) <= 0 && (!gap || gathered || active.Count < 18)) { follow = 30; var fresh = Me.Soldiers.Where(s => s.Present && !s.Bound && s.IsIdle && !force.Contains(s) && s.Life > .5f && Game.Flat(s.transform.position, Me.Home.transform.position) < 130).ToList(); if (fresh.Count >= 8 && !alarmed) force.AddRange(fresh.Take(fresh.Count - 3).Where(s => Way(s.transform.position, Muster())).ToList()); }
            if (Cracks) { active.RemoveAll(s => game.OnIce(s.transform.position)); if (active.Count == 0) return; } var targets = Foe.Buildings.Where(b => !Holds(b) && Joined(b.transform.position, active[0].transform.position)).ToList(); if (targets.Count == 0) { if (since > 40) { stage = Stage.Home; since = 0; force.Clear(); } return; }
            Building Aim() => targets.OrderBy(b => b.Foot.Distance(mid) + (b.Kind == BuildingKind.Hearth || b.Info.Landmark ? FoeWalls > 5 ? -60 : active.Count > 14 ? -30 : 45 : 0) + (b.Arrows > 0 || b.Info.Arm != null ? 15 : 0)).First();
            var next = Aim(); if (Besiege(active, next, mid)) return; int all = active.Count; active = Together(active); if (active.Count == 0) return; if (active.Count < all) { mid = active.Aggregate(Vector3.zero, (s, c) => s + c.transform.position) / active.Count; next = Aim(); } float pace = active.Min(s => s.Info.Speed); foreach (var s in active) { if (s.IsAttacking) s.Pace = null; if (s.Climbs || s.IsSiege && Engines(s, mid) || !s.IsIdle && (s.IsAttacking || s.IsMoving || s.Breach)) continue; if (s.Distance(next.transform.position) > 40) { s.AttackMove(next.Foot.Edge(s.transform.position, 3)); s.Pace = pace; } else if (s.LightsFires && level != Difficulty.Easy) s.AttackMove(next.Foot.Edge(s.transform.position, 3)); else s.Assault(next); } // archers go from house to house
            foreach (var w in Me.Ships) if (w.Kind == UnitKind.Warship && w.IsIdle && Foe.Home) w.AttackMove(mid);
        }
    }
}
