using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Owns the match: map, players and the simulation step. Humans, computers and tests all use the same commands.</summary>
    public sealed partial class Game : MonoBehaviour
    {
        public GameAssets Assets;
        [Unsaved] public bool AutoStart = true;

        public static Game Current { get; private set; }
        [field: Unsaved] public MatchSetup Setup { get; private set; }
        public int Seed => Setup.Seed;
        [field: Unsaved] public IslandMap Map { get; private set; }
        /// <summary>What the person at this screen sees. On the computer of a host there is another one for a friend who plays against them.</summary>
        public FogOfWar Fog => eyes[Seat]; [Unsaved] readonly FogOfWar[] eyes = new FogOfWar[MatchSetup.Most];
        /// <summary>Which people the person at this screen leads. Set before the match begins.</summary>
        [Unsaved] public int Seat;
        public bool Knows(Player p, Vector3 at) => p.KnowsMap || (eyes[p.Index] ?? Fog).IsExplored(at);
        public WorldView World { get; private set; }
        public readonly List<Player> Players = new();
        /// <summary>Owner of all animals. Not one of the players.</summary>
        public Player Wild { get; private set; }
        public readonly List<ResourceNode> Nodes = new();
        public readonly List<Herd> Herds = new();
        public readonly List<Relic> Relics = new();
        /// <summary>The people of the person at this screen.</summary>
        public Player Human => Players[Seat];
        /// <summary>Has the side of the person at this screen won?</summary>
        public bool Won => Winner != null && Winner.Allied(Human);
        public float Clock { get; private set; }
        [field: Unsaved] public bool Running { get; private set; }
        public event Action<string> Message;
        /// <summary>Small floating numbers: where, text, resource, gain or loss.</summary>
        public event Action<Vector3, string, ResourceKind, bool> PopupShown;
        /// <summary>Something of the human is under attack or on fire: where and what.</summary>
        public event Action<Vector3, string, Peril> Alarmed;
        public event Action<Player> AgeUp;
        public event Action Ended;
        public Player Winner { get; private set; }
        public readonly List<Flotsam> Flotsam = new();
        public Effects Effects { get; private set; } public Crows Crows { get; private set; }
        readonly List<ResourceNode> living = new(); // saplings
        [Unsaved] readonly List<Deck> decks = new(); Dice random; float flotsamTimer;
        public event Action Started;
        public readonly List<ComputerPlayer> Computers = new();
        float fogTimer, fadeTimer, ruleTimer;
        public int Roll(int max) => random.Next(max);
        int lastId, lastThing; public int NextId() => ++lastId;
        /// <summary>Numbers for sources and crates, so that two computers can speak about the same one.</summary>
        public int NextThing() => ++lastThing;
        [Unsaved] readonly Dictionary<int, Entity> everyone = new();
        /// <summary>Null when nobody has this number any more.</summary>
        public Entity Find(int id) => everyone.TryGetValue(id, out var e) && e ? e : null;
        [Unsaved] readonly Dictionary<int, ResourceNode> sources = new();
        public ResourceNode FindSource(int id) => sources.TryGetValue(id, out var n) && n ? n : null;
        public void Used(ResourceNode n) { Nodes.Remove(n); if (!n.Owner) { sources.Remove(n.Id); Echo?.Used(n); } }

        void Awake() => Current = this;
        void OnDestroy() { foreach (var e in eyes) e?.Dispose(); if (Current == this) Current = null; }

        public void Begin(int seed, bool computerControlsHuman = false) => Begin(new MatchSetup { Seed = seed, ComputerControlsHuman = computerControlsHuman });
        public void Begin(MatchSetup setup)
        {
            Setup = setup; if (setup.Seed == 0) setup.Seed = Environment.TickCount & 0xffff | 1; Map = new IslandMap(setup); Build(); random = new Dice(setup.Seed);
            foreach (var n in Map.Nodes) AddNode(n);
            foreach (var h in Map.Herds) Herds.Add(new Herd(this, h.Kind, h.Position, h.Count));
            foreach (var r in Map.Relics) AddRelic(r);
            foreach (var d in Map.Decor) AddDecor(new DecorSpawn(d.Model, d.Position - Vector3.up * (d.Model.StartsWith("Rock") ? .25f : d.Model.StartsWith("Old") ? .12f : .06f), d.Size, d.Turn));
            for (int i = 0; i < Players.Count; i++)
            {
                var ship = (Ship)SpawnUnit(Players[i], UnitKind.Hearthbearer, Map.Starts[i]); Players[i].Ship = ship;
                ship.transform.rotation = Quaternion.LookRotation(-new Vector3(Map.Starts[i].x, 0, Map.Starts[i].z).normalized);
            }
            for (int i = 0; i < Balance.FlotsamCount; i++) AddFlotsam(i < Players.Count * 2 ? Map.Starts[i % Players.Count] : null);
            if (!setup.Versus) Computers.Add(new ComputerPlayer(this, Players[1], setup.Difficulty)); if (setup.ComputerControlsHuman) { Players[0].KnowsMap = true; Computers.Add(new ComputerPlayer(this, Players[0], setup.Difficulty)); }
            for (int i = 2; i < Players.Count; i++) Computers.Add(new ComputerPlayer(this, Players[i], setup.Difficulty));
            Open();
        }
        /// <summary>Blue, red, ochre and plum: dark enough for this world, and still easy to tell apart.</summary>
        public static readonly Color[] Colors = { new(.09f, .27f, .58f), new(.66f, .09f, .06f), new(.80f, .52f, .07f), new(.40f, .11f, .43f) };
        /// <summary>With two peoples there is only you and the rival. In larger matches everyone has a name of their own.</summary>
        internal string NameFor(int i) { if (i == Seat) return "You"; if (Setup.Peoples == 2) return "Rival"; int before = 0; for (int k = 0; k < i; k++) if (Setup.CivOf(k) == Setup.CivOf(i)) before++; return Civilization.Of(Setup.CivOf(i)).Leaders[before]; }
        /// <summary>The land, the sea and the peoples, still without anything that lives.</summary>
        void Build()
        {
            eyes[0] = new FogOfWar(Seat == 0); if (Setup.Versus || Seat == 1) eyes[1] = new FogOfWar(Seat == 1); World = new GameObject("World").AddComponent<WorldView>(); World.transform.SetParent(transform, false); World.Build(Map, Assets); Effects = new GameObject("Effects").AddComponent<Effects>(); Effects.transform.SetParent(transform, false); Effects.Setup(Assets.Paint, Assets.Cloud); Effects.Glow = Assets.Bars; Crows = new GameObject("Crows").AddComponent<Crows>(); Crows.transform.SetParent(transform, false); Crows.Setup(this);
            for (int i = 0; i < Setup.Peoples; i++) Players.Add(new Player(this, i, NameFor(i), Colors[i], i == 0 || i == 1 && Setup.Versus, Civilization.Of(Setup.CivOf(i)))); Wild = new Player(this, NavGrid.Nobody, "Wild", Color.gray, false, null); foreach (var p in Players) foreach (var o in Players) if (p.Allied(o)) Map.Nav.Befriend(p.Index, o.Index);
            nature = new GameObject("Nature").transform; nature.SetParent(transform, false); if (Session.Current) Session.Current.Introduce(this);
        }
        void Open() { Turn(true); Running = true; UpdateFog(); Fog.Fade(10); Started?.Invoke(); }
        /// <summary>A person takes over this people, or leaves it to the computer.</summary>
        public void Occupy(int side, bool person)
        {
            var p = Players[side]; if (p.IsHuman == person || side == 0) return; p.IsHuman = Setup.Versus = person; p.KnowsMap = !person; Computers.RemoveAll(c => c.Me == p);
            if (person) { p.Handicap = 1; eyes[side] ??= new FogOfWar(side == Seat); eyes[side].Recalculate(p, Players); } else Computers.Add(new ComputerPlayer(this, p, Setup.Difficulty));
        }
        [Unsaved] readonly List<(DecorSpawn what, int handle)> decor = new(); Transform nature;

        public ResourceNode AddNode(NodeSpawn spawn, float growth = 1)
        {
            var node = new GameObject(spawn.Model).AddComponent<ResourceNode>(); node.transform.SetParent(nature, false); node.Setup(this, spawn, growth); Nodes.Add(node); sources[node.Id] = node; if (growth < 1) { living.Add(node); ClearScenery(d => d.Model == "Stump" && Flat(d.Position, spawn.Position) < 1); } Echo?.Born(node); return node;
        }

        /// <summary>What only stands there to be looked at.</summary>
        public IEnumerable<DecorSpawn> Scenery { get { foreach (var d in decor) yield return d.what; } }
        internal void ClearScenery(Predicate<DecorSpawn> inTheWay) { for (int i = decor.Count - 1; i >= 0; i--) if (inTheWay(decor[i].what)) { World.Forest.Remove(decor[i].handle); Crows.Leave(decor[i].what.Position); decor.RemoveAt(i); } Effects.Tidy(p => inTheWay(new DecorSpawn("Rubble", p, 1, 0))); }
        public void AddDecor(DecorSpawn d) { Echo?.Born(d); decor.Add((d, World.Forest.Add(d.Model, d.Position, d.Size, d.Turn, d.Model is "Rock" or "RockLarge" or "Bush" or "BushDry" or "Log" or "Stump" || d.Model.StartsWith("Old") || d.Model.StartsWith("Dead")))); }
        Relic AddRelic(Vector3 at) { var relic = new GameObject("Relic").AddComponent<Relic>(); relic.transform.SetParent(transform, false); relic.Setup(this, at); Relics.Add(relic); return relic; }

        public ResourceNode AddCarcass(Animal a) { var node = AddCarcass(new NodeSpawn(a.Info.Model, ResourceKind.Food, a.transform.position, a.Meat), (a.Info.Scale, a.transform.eulerAngles.y), a.GiveBody()); node.SetShown(Fog.IsExplored(a.transform.position)); return node; }
        ResourceNode AddCarcass(NodeSpawn spawn, (float, float) lying, Limbs body) { var node = new GameObject("Carcass").AddComponent<ResourceNode>(); node.transform.SetParent(nature, false); node.Setup(this, spawn, 1, lying, body); Nodes.Add(node); sources[node.Id] = node; Echo?.Know(node); return node; }

        void AddFlotsam(Vector3? near = null)
        {
            for (int i = 0; i < 200; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2, d = 55 + (float)random.NextDouble() * 70; var p = near is { } n ? n + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d : new Vector3((float)random.NextDouble() - .5f, 0, (float)random.NextDouble() - .5f) * (IslandMap.Size - 120); p.y = 0;
                if (!Map.Nav.IsSailable(p) || !Map.Nav.SameRegion(p, Map.Starts[0]) || Flotsam.Exists(f => Flat(f.transform.position, p) < 45)) continue;
                bool seen = false; foreach (var o in Players) foreach (var s in o.Ships) seen |= Flat(s.transform.position, p) < 45; if (seen) continue;
                var go = new GameObject("Flotsam").AddComponent<Flotsam>(); go.transform.SetParent(transform, false); go.transform.position = p; var kind = Balance.Resources[random.Next(4)]; go.Setup(this, kind, kind == ResourceKind.Wood ? 50 : kind == ResourceKind.Stone ? 30 : 40); Flotsam.Add(go); Echo?.Born(go); return;
            }
        }
        public Flotsam AddFlotsam(Vector3 at, ResourceKind kind, int amount) { var go = new GameObject("Flotsam").AddComponent<Flotsam>(); go.transform.SetParent(transform, false); go.transform.position = at; go.Setup(this, kind, amount); Flotsam.Add(go); go.SetShown(Fog.IsVisible(at)); Echo?.Born(go); return go; }

        /// <summary>Height of the ground, of the ice or of a pier, whichever is higher.</summary>
        public float FloorAt(Vector3 p) { float h = Mathf.Max(Map.Nav.IsIce(p) ? Balance.IceTop : -1.1f, Map.HeightAt(p)); foreach (var d in decks) if (d.Contains(p)) h = Mathf.Max(h, d.Height); return h; }
        /// <summary>The land this place belongs to, also for people on a pier or in shallow water.</summary>
        public Vector3 Footing(Vector3 p) => Map.Nav.OnLand(p) || (OnDeck(p, out p) && Map.Nav.OnLand(p)) ? p : Map.Nav.Nearest(p, false, 50, out var q) ? q : p;
        /// <summary>Can one walk from one place to the other, also over the ice?</summary>
        public bool SameLand(Vector3 a, Vector3 b) => Map.Nav.SameRegion(Footing(a), Footing(b));
        public bool OnDeck(Vector3 p, out Vector3 landEnd) { foreach (var d in decks) if (d.Contains(p)) { landEnd = d.LandEnd; return true; } landEnd = p; return false; }
        public void AddDeck(Deck deck) => decks.Add(deck);
        public void Popup(Player player, Vector3 at, string text, ResourceKind kind, bool gain) { if (IsReplica) return; if (player == Human) PopupShown?.Invoke(at, text, kind, gain); if (player.IsHuman) Echo?.Popup(player, at, text, kind, gain); }

        public T Spawn<T>(string name, Player owner, Vector3 position) where T : Entity
        {
            var e = new GameObject($"{name} ({owner.Name})").AddComponent<T>(); e.transform.SetParent(transform, false); e.transform.position = position; e.Attach(this, owner); owner.Entities.Add(e); everyone[e.Id] = e; return e;
        }

        /// <summary>One place that knows which class each kind of unit is.</summary>
        public Unit SpawnUnit(Player owner, UnitKind kind, Vector3 at) => SpawnUnit(owner, kind, at, owner.Info(kind));
        Unit SpawnUnit(Player owner, UnitKind kind, Vector3 at, UnitInfo info)
        {
            Unit u = kind switch { UnitKind.Villager or UnitKind.Hunter => Spawn<Villager>(info.Name, owner, at), UnitKind.Monk => Spawn<Monk>(info.Name, owner, at), UnitKind.Transport or UnitKind.Warship or UnitKind.Hearthbearer => Spawn<Ship>(info.Name, owner, at), _ => Spawn<Soldier>(info.Name, owner, at) }; u.Setup(kind, info); Echo?.Born(u); return u;
        }

        [Unsaved] readonly System.Diagnostics.Stopwatch watch = new();
        /// <summary>How long the rules of the last frame took to work out.</summary>
        [field: Unsaved] public double TickMilliseconds { get; private set; }
        void Update()
        {
            if (!Running) return;
            watch.Restart(); if (IsReplica) Replica.Step(Time.unscaledDeltaTime); else Tick(Mathf.Min(Time.deltaTime, .1f)); TickMilliseconds = watch.Elapsed.TotalMilliseconds;
            if ((fadeTimer += Time.deltaTime) > .04f) { Fog.Fade(fadeTimer); fadeTimer = 0; }
        }

        public void Tick(float dt)
        {
            Clock += dt; Turn(); TickStoves(dt); TickCrates(dt);
            foreach (var p in Players) { p.Tick(dt); for (int i = 0; i < p.Entities.Count; i++) if (p.Entities[i].Present) p.Entities[i].Tick(dt); }
            for (int i = 0; i < Wild.Entities.Count; i++) if (Wild.Entities[i].Alive) Wild.Entities[i].Tick(dt); foreach (var h in Herds) h.Tick(dt);
            GrowTrees(dt);
            if (Flotsam.Count < Balance.FlotsamCount && (flotsamTimer += dt) > Balance.FlotsamSeconds) { flotsamTimer = 0; AddFlotsam(); }
            TickShots(dt); KeepApart(dt); Bury();
            foreach (var c in Computers) if (!c.Me.Defeated && Winner == null) c.Tick(dt);
            if ((fogTimer += dt) > .2f) { fogTimer = 0; UpdateFog(); }
            if ((ruleTimer += dt) > 1) { ruleTimer = 0; CheckEnd(); Record(); }
        }

        void Record() { foreach (var p in Players) p.Past.Note(p, Clock); }
        void GrowTrees(float dt) { for (int i = living.Count - 1; i >= 0; i--) if (!living[i] || living[i].Amount <= 0) living.RemoveAt(i); else if (living[i].Live(dt)) living.RemoveAt(i); }

        /// <summary>A people is beaten when its Hearth and all its landmarks are gone.</summary>
        void CheckEnd()
        {
            foreach (var p in Players)
            {
                if (p.Defeated || Winner != null) continue; if (p.Home) p.Founded = true; bool alive = HasFire(p) || (!p.Founded && p.Ships.Any(s => s.Kind == UnitKind.Hearthbearer)); if (alive) continue;
                Fall(p);
            }
        }
        static bool HasFire(Player p) => p.Home || p.Buildings.Any(b => b.Kind == BuildingKind.Hearth || b.Info.Landmark);
        /// <summary>One people is out. The match is over as soon as all who are left stand together, or when no person and none of their allies is left. Until then the others go on, and what the beaten people had falls to ruins.</summary>
        void Fall(Player p)
        {
            p.Defeated = true; var left = Players.Where(o => !o.Defeated).OrderByDescending(o => (o.IsHuman ? 10000 : 0) + o.People).ToList(); bool over = left.TrueForAll(o => o.Allied(left[0])) || !left.Exists(o => Players.Exists(h => h.IsHuman && h.Allied(o))); if (over) Winner = left[0];
            foreach (var o in Players) if (o == p) Notify(o, $"Your last fire has gone out.{(!over && left.Exists(a => a.Allied(p)) ? " Your allies fight on." : "")}"); else Notify(o, $"{p.Person ?? (Players.Count > 2 ? p.Name : "The rival")}'s last fire has gone out.{(over && o.Allied(Winner) ? " The sea is yours." : "")}");
            if (over) { Echo?.End(Winner); Ended?.Invoke(); return; } foreach (var e in p.Entities.ToList()) if (e is Unit u) Lost(u); else if (e is Building b) Died(b, null);
        }

        void UpdateFog()
        {
            for (int i = 0; i < 2; i++) if (i == Seat || !IsReplica && Players[i].IsHuman) eyes[i]?.Recalculate(Players[i], Players);
            foreach (var n in Nodes) n.SetShown(Fog.IsExplored(n.Position));
            foreach (var f in Flotsam) f.SetShown(Fog.IsVisible(f.transform.position));
            foreach (var r in Relics) r.SetShown(Fog.IsExplored(r.transform.position), Fog.IsVisible(r.transform.position));
            var theirs = IsReplica || Seat > 1 ? null : eyes[1 - Seat]; foreach (var p in Players) { if (p != Human) foreach (var e in p.Entities) e.UpdateSeen(Fog.IsVisible(e.transform.position)); if (theirs != null && p.Index != 1 - Seat) foreach (var e in p.Entities) if (e is Building b) b.Noticed(theirs.IsVisible(b.transform.position)); } foreach (var e in Wild.Entities) e.UpdateSeen(Fog.IsVisible(e.transform.position));
        }

        /// <summary>A message for the person who leads this people, wherever they sit.</summary>
        public void Notify(Player player, string text) { if (player is not { IsHuman: true } || IsReplica) return; if (player == Human) Message?.Invoke(text); Echo?.Say(player, text); }
        /// <summary>Lets the other side know what this people does.</summary>
        public void Spread(Player about, string what) { foreach (var p in Players) if (p != about) Notify(p, about.Called + what); }
        /// <summary>Allies help each other out with goods. It says why that does not work right now, or nothing.</summary>
        public string WhyNoGift(Player from, Player to, ResourceKind kind) => from == to || !from.Allied(to) || to.Defeated || Array.IndexOf(Balance.Gathered, kind) < 0 ? "You can only give to an ally." : !from.Founded || !to.Founded ? "Both of you need a Hearth first." : from.Stock[kind] < Balance.GiftSize ? $"You do not have {Balance.GiftSize}{Balance.Unit(kind)} {Balance.NameOf(kind)}." : null;
        public bool Gift(Player from, Player to, ResourceKind kind)
        {
            if (WhyNoGift(from, to, kind) != null) return false; from.Stock.Consume(kind, Balance.GiftSize); to.Stock.Add(kind, Balance.GiftSize); string what = $"{Balance.GiftSize}{Balance.Unit(kind)} {Balance.NameOf(kind)}"; Notify(to, $"{from.Called} sends you {what}."); Notify(from, $"You sent {what} to {to.Called}."); return true;
        }
        public void AgeReached(Player p)
        {
            bool fire = p.Age == Age.Stronghold; Notify(p, $"The {Balance.AgeName(p.Age)} has begun.{(fire ? " Your archers now set buildings on fire." : "")}"); Spread(p, $" has reached the {Balance.AgeName(p.Age)}.{(fire ? " Their archers can set buildings on fire now, so keep wells and villagers near your houses." : "")}"); AgeUp?.Invoke(p);
        }
        public void Finished(Building b)
        {
            if (b.Kind == BuildingKind.Hearth) Notify(b.Owner, "Your Hearth is lit. Create villagers, for hunger will not wait."); else if (!b.Info.Closes || b.Info.Part == WallPart.Gate) Notify(b.Owner, $"{b.Title} finished."); else if (!b.Owner.Buildings.Any(o => o.Info.Closes && !o.Complete)) Notify(b.Owner, "Your walls are finished.");
            if (b.Info.Landmark) { Spread(b.Owner, $" has completed the {b.Title}."); b.Owner.Reach(b.Info.Age); }
        }
        public void Trained(Building at, Unit u) { if (u is not Villager) Notify(at.Owner, $"{u.Title} ready."); }

        // ---------- rules ----------
        public bool IsHearthNear(Vector3 p) { foreach (var o in Players) if (o.Hearth && Flat(o.Hearth.transform.position, p) < IslandMap.MinHearthDistance) return true; return false; }
        public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        public Building FoundHearth(Player player, HearthSite site)
        {
            var info = Balance.Buildings[BuildingKind.Hearth];
            if (player.Hearth || IsHearthNear(site.Position) || player.Founded && !HasFire(player) || !player.Stock.Pay(info.Cost)) return null;
            player.Hearth = Construct(player, BuildingKind.Hearth, site.Position, site.Rotation, IslandMap.HearthLevel);
            Notify(player, "Your crew is building the Hearth."); return player.Hearth;
        }

        public bool CanPlace(Player player, BuildingKind kind, Vector3 p, out string reason) => CanPlace(player, kind, p, Quaternion.identity, out reason);
        /// <summary>With clear, resources in the way do not matter: they are lost when the building is placed.</summary>
        public bool CanPlace(Player player, BuildingKind kind, Vector3 p, Quaternion turn, out string reason, bool clear = false)
        {
            var info = Balance.Buildings[kind]; if (info.Part != WallPart.None) { Fit(kind, ref p, ref turn); return CanPlaceWall(player, kind, p, turn, out reason, clear); } reason = WhyNot(player, kind); if (reason != null) return false;
            if (!player.Stock.Has(info.Cost)) reason = "Not enough resources";
            else if (!Knows(player, p)) reason = "Unexplored";
            else if (!Settled(player, p)) reason = "Bring villagers to this island first";
            if (reason != null) return false;
            Fit(kind, ref p, ref turn); float wide = Mathf.Max(info.Plot.x, info.Plot.y) * Raster.Side / 2; if (Map.OnBridge(p, wide)) { reason = "The land bridge must stay free"; return false; }
            if (Balance.AtShore(kind)) { if (!Map.TryShoreSite(kind, p, out _, out _, Raster.Quarter(turn))) { reason = "Must stand right at the shore"; return false; } if (kind == BuildingKind.Dock && !(Map.Nav.Nearest(p + turn * Vector3.forward * 30, true, 30, out var w) && Map.Nav.SameRegion(w, Map.Starts[player.Index]))) { reason = Map.Nav.Frozen ? "The sea is frozen here" : "Ships cannot reach this shore"; return false; } }
            else if (!FlatEnough(FootOf(kind, p, turn), wide, out reason)) return false;
            var ground = FootOf(kind, p, turn); reason = Crowded(kind, p, turn, ground); if (reason != null) return false; if (!Level(kind, p, turn, out _)) { reason = "The building beside it stands too high or too low"; return false; }
            if (!clear && InTheWay(kind, p, turn) > 0) { reason = "Resources are in the way"; return false; }
            foreach (var r in Relics) if (!r.Home && !r.Carrier && ground.Distance(r.transform.position) < 3) { reason = "A holy place is in the way"; return false; }
            if (Computers.Exists(c => c.Me == player) && Map.Nav.Seals(ground)) { reason = "This would block the only way through"; return false; }
            return true;
        }

        /// <summary>How many bushes and deposits stand where this building would be.</summary>
        public int InTheWay(BuildingKind kind, Vector3 p, Quaternion turn) { var info = Balance.Buildings[kind]; Fit(kind, ref p, ref turn); var foot = FootOf(kind, p, turn); int count = 0; foreach (var n in Nodes) if (n.Kind != ResourceKind.Wood && !n.IsCarcass && !n.Owner && foot.Distance(n.Position) < n.Radius + .6f) count++; return count; }

        /// <summary>Rules that do not depend on the place. Null when the building is allowed.</summary>
        public string WhyNot(Player player, BuildingKind kind)
        {
            var info = Balance.Buildings[kind]; if (!player.Home || !player.Home.Complete) return "Found your Hearth first"; if (!Offers(kind)) return "There are no goods in this match";
            if (!info.Landmark) return info.Age > player.Age ? $"Needs the {Balance.AgeName(info.Age)}" : null;
            if (Array.IndexOf(player.Civ.Landmarks, kind) < 0) return "Belongs to another people"; if (info.Age != player.Age + 1) return info.Age <= player.Age ? "You already reached this age" : $"Reach the {Balance.AgeName(info.Age - 1)} first";
            if (player.LandmarkInWork) return "Another landmark is being built"; if (player.People < info.People) return $"Needs {info.People} people, you have {player.People}"; return null;
        }
        bool Settled(Player player, Vector3 p) { if (player.Home && SameLand(p, player.Home.Doorstep)) return true; foreach (var v in player.Villagers) if (v.Present && SameLand(v.transform.position, p)) return true; return false; }

        /// <summary>Where a neighbour has levelled the ground at its edge it does not count: that says nothing about the slope, and Level looks after the step between the two. Its bank reaches further, so beside others the ground may be steeper.</summary>
        bool FlatEnough(Footprint foot, float radius, out string reason)
        {
            float low = float.MaxValue, min = float.MaxValue, max = float.MinValue; reason = null; var beside = Beside(foot).ToList(); for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) { var p = foot.World(x * foot.X, z * foot.Z); float h = Map.HeightAt(p); low = Mathf.Min(low, h); if (beside.Exists(b => b.Foot.Distance(p) < 1)) continue; min = Mathf.Min(min, h); max = Mathf.Max(max, h); }
            if (low < 1f) { reason = "Too close to the sea"; return false; }
            if (max - min > 2 + (beside.Count > 0 ? Mathf.Max(8, radius) : radius) * .42f) { reason = "Too steep"; return false; }
            return true;
        }

        public Building PlaceBuilding(Player player, BuildingKind kind, Vector3 p, Quaternion rotation, bool clear = false)
        {
            if (kind == BuildingKind.Hearth || !Placeable(player, kind, ref p, ref rotation, clear) || !player.Stock.Pay(Balance.Buildings[kind].Cost)) return null;
            if (Balance.Buildings[kind].Part != WallPart.None) return RaiseWall(player, kind, p, rotation); Level(kind, p, rotation, out float level); var b = Construct(player, kind, p, rotation, level); if (b.Info.Landmark) Spread(player, $" has started to build the {b.Title}."); return b;
        }

        /// <summary>Puts it on its squares, and asks whether it can stand there.</summary>
        bool Placeable(Player player, BuildingKind kind, ref Vector3 p, ref Quaternion turn, bool clear) { Fit(kind, ref p, ref turn); return CanPlace(player, kind, p, turn, out _, clear); }

        /// <summary>Trees and carcasses on the ground of the building go. A friend's computer waits to be told which, for a carcass may lie a step further on there.</summary>
        Building Construct(Player player, BuildingKind kind, Vector3 p, Quaternion rotation, float level)
        {
            var info = Balance.Buildings[kind]; bool hearth = kind == BuildingKind.Hearth, shore = Balance.AtShore(kind); p.y = level; var foot = FootOf(kind, p, rotation);
            if (!IsReplica) for (int i = Nodes.Count - 1; i >= 0; i--) if (Nodes[i] is { } n && !n.Owner && foot.Distance(n.Position) is var d && (d < (hearth ? 6 : 1.9f) && (hearth || n.Kind == ResourceKind.Wood || n.IsCarcass) || !shore && d < n.Radius + .6f)) n.Remove();
            ClearScenery(x => foot.Distance(x.Position) < (hearth ? 6 : 1.6f) + x.Room); Grade(kind, p, rotation, level);
            var b = Spawn<Building>(info.Name, player, p); b.transform.rotation = rotation; b.Setup(kind); b.Block(true); MakeRoom(b); Echo?.Born(b, level); return b;
        }

        /// <summary>Nobody gets walled in.</summary>
        /// <summary>Whoever stands where the building goes up steps aside. A friend's computer hears from the host where they stand now.</summary>
        internal void MakeRoom(Building b) { if (!IsReplica && b.Foot.Solid) foreach (var side in Sides) foreach (var e in side.Entities) if (e is Unit { Present: true, OnTop: false } u && u is not Ship && b.House.Contains(u.transform.position, .4f)) u.transform.position = Map.OnGround(b.House.Edge(u.transform.position, .6f)); }

        public void RemoveBuilding(Building b) { b.Block(false); decks.RemoveAll(d => d.Owner == b); if (b.Owner.Hearth == b) b.Owner.Hearth = null; }

        /// <summary>Sources that somebody of a side could not get to, and until when nobody of that side is sent there. Otherwise the closest one would be tried again and again.</summary>
        [Unsaved] readonly Dictionary<(int side, ResourceNode node), float> outOfReach = new();
        public void NoWayTo(Player player, ResourceNode node) { if (!node) return; if (outOfReach.Count > 60) foreach (var old in outOfReach.Where(o => o.Value < Clock || !o.Key.node).Select(o => o.Key).ToList()) outOfReach.Remove(old); outOfReach[(player.Index, node)] = Clock + 45; }
        /// <summary>False for a while after somebody of this side has found no way there.</summary>
        public bool CanReach(Player player, ResourceNode node) => outOfReach.Count == 0 || !outOfReach.TryGetValue((player.Index, node), out float until) || Clock >= until;
        public ResourceNode FindNode(Player player, ResourceKind kind, Vector3 near, float range, ResourceNode except = null, bool meatOnly = false)
        {
            ResourceNode best = null; float bd = range;
            foreach (var n in Nodes)
            {
                if (n.Kind != kind || n == except || (meatOnly && !n.IsCarcass)) continue; float d = Flat(n.Position, near); if (d >= bd || !n.HasRoom || (n.Owner && n.Owner.Owner != player)) continue; if (!CanReach(player, n)) continue;
                if (!SameShore(n.Owner ? n.Owner.transform.position : n.Position, near) || !Knows(player, n.Position)) continue;
                bd = d; best = n;
            }
            return best;
        }

        /// <summary>The next animal worth hunting. Villagers without a bow leave wolves and boars alone.</summary>
        public Animal FindPrey(Player player, Vector3 near, float range, bool hunter)
        {
            Animal best = null; float bd = range;
            foreach (var e in Wild.Entities) { if (e is not Animal { Alive: true } a || (!hunter && a.Animal_ != AnimalKind.Deer)) continue; float d = Flat(a.transform.position, near) + (a.Animal_ == AnimalKind.Wolf ? 25 : 0) + (a.Herd.Members.Count < 3 ? 20 : 0); if (d < bd && SameShore(a.transform.position, near) && Knows(player, a.transform.position)) { bd = d; best = a; } }
            return best;
        }

        public Building NearestDropOff(Player player, Vector3 near, ResourceKind kind)
        {
            Building best = null; float bd = float.MaxValue; bool ice = Map.Nav.Frozen && Year.Thin <= 0; // across the ice only when there is nothing on the same island, and never when it is about to break
            foreach (var b in player.Buildings) { if (!b.Accepts(kind)) continue; float d = b.Foot.Distance(near); if (d < bd && SameShore(b.transform.position, near)) { bd = d; best = b; } }
            if (!best && ice) foreach (var b in player.Buildings) { if (!b.Accepts(kind)) continue; float d = b.Foot.Distance(near); if (d < bd && SameLand(b.transform.position, near)) { bd = d; best = b; } }
            return best;
        }
        public Building NearestTemple(Player player, Vector3 near) { Building best = null; float bd = float.MaxValue; foreach (var b in player.Buildings) { float d = b.Foot.Distance(near); if (b.Complete && b.Info.Prayers && d < bd && SameShore(b.transform.position, near)) { bd = d; best = b; } } return best; }
    }
}

namespace HearthAndDominion
{
    /// <summary>A pier people can walk on.</summary>
    public readonly struct Deck
    {
        readonly Vector3 origin, forward; readonly float half, length; public readonly float Height;
        public Vector3 LandEnd => origin;
        public readonly Building Owner;
        public Deck(Building owner, Vector3 origin, Vector3 forward, float width, float length, float height) { Owner = owner; this.origin = origin; this.forward = forward; half = width / 2; this.length = length; Height = height; }
        public bool Contains(Vector3 p) { p -= origin; p.y = 0; float along = Vector3.Dot(p, forward); return along > -.5f && along < length && (p - forward * along).magnitude < half; }
    }
}
