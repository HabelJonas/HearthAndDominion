using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    public sealed partial class Building : Entity
    {
        [field: Unsaved] public BuildingKind Kind { get; private set; }
        [field: Unsaved] public BuildingInfo Info { get; private set; }
        public Footprint Foot { get; private set; }
        public bool OfStone => Balance.OfStone(Kind);
        public float Progress { get; private set; }
        public bool Complete { get; private set; }
        public float BuiltAt { get; private set; }
        public ResourceNode Source { get; private set; }
        /// <summary>The rows of a farm.</summary>
        public Field Field { get; private set; }
        /// <summary>Where the ropes of a well run over the beam.</summary>
        public Vector3 Pulley => transform.position + Vector3.up * (Owner.Civ.Kind == CivKind.Germans ? 3.05f : 3.35f);
        public override string Title => Owner.Civ.NameOf(Kind);
        public override float Sight => Complete ? Info.Sight * (Kind == BuildingKind.Lookout ? Owner.Of(Stat.LookoutSight) : 1) : 24;
        public override float Size => Info.Radius;
        public override UnitClass Class => UnitClass.Building;
        public override float MaxHealth => Info.Health * Owner.Of(Stat.BuildingHealth) * (Kind == BuildingKind.Hearth ? 1 + .2f * (int)Owner.Age : 1) * (IsWall ? Owner.Of(Stat.WallHealth) : 1);
        public override float Armor(bool arrow) => arrow ? Info.ArrowArmor : Info.Armor;
        public override float Distance(Vector3 p) => Foot.Distance(p);
        public bool Accepts(ResourceKind k) => Complete && Array.IndexOf(Info.Stores, k) >= 0;
        /// <summary>The front of the building; for the Hearth that is the land side.</summary>
        public Vector3 Doorstep => Kind == BuildingKind.FisherHut ? transform.position + transform.forward * (Info.Foot.y + 1.2f) : Kind == BuildingKind.Dock ? transform.position - transform.forward * (Info.Foot.y + 1.5f) : transform.position + (Kind == BuildingKind.Hearth ? -transform.forward : transform.forward) * (Info.Foot.y + 1.5f);
        protected override Bounds Body => new(new Vector3(0, height / 2, 0), Info.Part == WallPart.Piece ? new Vector3(Raster.Side, height, Raster.Side) : new Vector3(Foot.X * 2, height, Foot.Z * 2));
        [Unsaved] float height = 6; Transform model, scaffold, bucket; bool seen; float plantTimer; [Unsaved] float crank; Dice random; readonly List<GameObject> banners = new(); [Unsaved] string shape; [Unsaved] bool smokes;

        public void Setup(BuildingKind kind)
        {
            Kind = kind; Info = Balance.Buildings[kind]; Foot = Game.FootOf(kind, transform.position, transform.rotation); Foot.Side = Owner.Index; Divide(); random = new Dice(unchecked((int)((uint)((int)(transform.position.x * 31 + transform.position.z)) * 2654435761u >> 1))); if (kind != BuildingKind.Hearth) Life = .1f; if (kind == BuildingKind.Well) Yield = Game.Map.WellAt(transform.position); if (Info.Part != WallPart.Piece) ShowAge();
            scaffold = Game.Assets.Spawn("ConstructionSite", Visual, Owner).transform; Game.World.Forest.Paint(scaffold.gameObject, "ConstructionSite"); ShowScaffold(); ShowProgress();
        }
        void ShowScaffold() { scaffold.localScale = new Vector3(Foot.X / 3.9f, Mathf.Clamp(height / 8, .6f, 2.2f), Foot.Z / 3.9f); scaffold.localRotation = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(Foot.Forward); }

        // ---------- shape ----------
        public static string ModelOf(BuildingKind kind, Civilization civ, Age age) => kind switch { BuildingKind.Hearth => civ.Prefix + "Hearth" + (age == Age.Landfall ? 1 : age < Age.Kingdom ? 2 : 3), BuildingKind.House => civ.Prefix + "House" + (age < Age.Stronghold ? 1 : 2), _ => Balance.Buildings[kind].Landmark ? kind.ToString() : civ.Prefix + kind };
        /// <summary>The Hearth and houses grow with every age.</summary>
        public void ShowAge()
        {
            if (Info.Part == WallPart.Piece && Links < 0) return; string wanted = ModelOf(Kind, Owner.Civ, Owner.Age) + Variant; if (wanted == shape) { if (Info.Part == WallPart.Piece) model.localRotation = Raster.Turn(facing); return; } bool first = shape == null; shape = wanted; if (model) { if (Application.isPlaying) Destroy(model.gameObject); else DestroyImmediate(model.gameObject); }
            model = Game.Assets.Spawn(wanted, Visual, Owner).transform; var points = ModelPoints.All[wanted]; height = Mathf.Min(points.Height * .8f, 24); if (Info.Closes) { height = Mathf.Min(points.Height, Info.Part == WallPart.Gate ? 11 : 8); model.localScale = new Vector3(Stretch, 1, 1); if (Info.Part == WallPart.Piece) model.localRotation = Raster.Turn(facing); } ShowDoors(); ShowProgress(); if (!first && Shown && !IsWall) Game.Effects.Burst(transform.position + Vector3.up * 4, new Color(.95f, .9f, .8f), 26, 9);
            foreach (var p in GetComponentsInChildren<Puffs>(true)) Destroy(p.gameObject); smokes = Kind == BuildingKind.Weaver && smokes; Smoke(); if (!first) DropFlames();
        }
        void Smoke()
        {
            if (!smokes && Complete && Kind == BuildingKind.Weaver && Application.isPlaying) { smokes = true; Flock.Graze(Visual, Game.Assets); } if (smokes || !Complete || Kind is not (BuildingKind.Hearth or BuildingKind.Smithy or BuildingKind.Barracks or BuildingKind.Bakery or BuildingKind.Brewery or BuildingKind.Tavern)) return; smokes = true; foreach (var at in ModelPoints.All[shape].Smoke) Puffs.Smoke(Visual, at, Kind == BuildingKind.Hearth ? .8f : .55f);
        }
        /// <summary>Builders found no way to this place a moment ago.</summary>
        [NonSerialized] public float CutOffUntil; public bool CutOff => Game.Clock < CutOffUntil;
        /// <summary>The name of the model that stands here.</summary>
        public string Shape => shape;
        public Transform Model => model; static MaterialPropertyBlock block; static readonly List<Renderer> parts = new(); static readonly int BuiltId = Shader.PropertyToID("_Built"), BegunId = Shader.PropertyToID("_Begun"); [Unsaved] float dusty; [Unsaved] Vector4 begun = Vector4.one * 1e-4f; // a quarter, half, three quarters of and a whole fall ago
        /// <summary>How much of the building has been started. A little of it is there from the beginning.</summary>
        float Begun => Mathf.Lerp(.03f, 1, Progress);
        /// <summary>Nothing of it is on its way through the air any more.</summary>
        public bool Settled => Complete || begun.w >= Begun;
        /// <summary>The building grows stone by stone and beam by beam, from the ground to the roof.</summary>
        void ShowProgress()
        {
            if (!model) return; Assemble();
            if (Shown && Progress < 1 && Progress > dusty) { dusty = Progress + .035f; Game.Effects.Dust(transform.position + new Vector3(UnityEngine.Random.value - .5f, 0, UnityEngine.Random.value - .5f) * Info.Foot.x * 1.4f + Vector3.up * (height * Progress * .8f), .5f, 2, .9f); }
        }
        void Assemble() { block ??= new MaterialPropertyBlock(); block.Clear(); block.SetFloat(BuiltId, Begun); block.SetVector(BegunId, begun); model.GetComponentsInChildren(parts); foreach (var r in parts) r.SetPropertyBlock(Progress < 1 ? block : null); }
        /// <summary>Every stone and beam takes a second to fall into its place, whether somebody goes on building or not.</summary>
        void Land(float dt)
        {
            if (Settled || !model) return; float now = Begun, k = Mathf.Exp(-dt * 4); if (now - begun.w < .0005f) begun = Vector4.one * now; else for (int i = 0; i < 4; i++) begun[i] = Mathf.Lerp(i == 0 ? now : begun[i - 1], begun[i], k); Assemble();
        }
        /// <summary>One banner for each improvement, so everybody can see what a town has learned.</summary>
        public void ShowBanner()
        {
            if (!Complete) return; int n = Mathf.Min(3, Owner.Upgrades.Count(u => Balance.Upgrades[u].At == Kind));
            while (banners.Count < n) { var b = Game.Assets.Spawn(Owner.Civ.Prefix + "Banner", Visual, Owner); b.transform.localPosition = new Vector3(Info.Foot.x - .5f - banners.Count * 1.7f, -.1f, Info.Foot.y - .4f); b.transform.localScale = Vector3.one * .85f; banners.Add(b); }
        }

        // ---------- building and repairing ----------
        readonly Dictionary<Villager, int> builders = new(); float repairs;
        public int Builders => builders.Count;
        /// <summary>Gives a builder the free place along the walls that is closest to where they arrive.</summary>
        public int JoinSite(Villager v, Vector3 near)
        {
            int best = -1; float bd = float.MaxValue; for (int i = 0; i < Foot.Slots; i++)
            {
                if (builders.ContainsValue(i)) continue; var p = Foot.Slot(i, .7f); float d = Game.Flat(p, near); if (d < bd && Game.Map.HeightAt(p) > .3f && !Game.Map.Nav.InWall(p, .35f, Foot, Owner.Index)) { bd = d; best = i; }
            }
            builders[v] = best; return best;
        }
        public void LeaveSite(Villager v) => builders.Remove(v);

        public void Work(float seconds)
        {
            if (Complete) return;
            float before = Progress; Progress = Mathf.Min(1, Progress + seconds / Info.Seconds); Life = Mathf.Min(1, Life + (Progress - before) * .9f); ShowProgress(); if (Progress >= 1) Finish();
        }

        /// <summary>The fire of a people burns here. It goes out in the great winter when there is no firewood, and until there is some again nobody can do anything about it.</summary>
        public bool Sacred => Kind == BuildingKind.Hearth || Info.Landmark;
        public bool Fades => Sacred && Owner.Cold && Game.Year.Great;
        internal void Fade() { if (!Complete || !Alive || !Sacred) return; Life -= Balance.FireFades; if (Life < .0001f) { Life = 0; Game.Died(this, null); } }
        /// <summary>Repairs cost a little wood. Returns false when there is none. Nothing can be repaired while it burns.</summary>
        public bool Repair(float dt)
        {
            if (Burning) return true; if (Fades) return false;
            float part = Mathf.Min(1 - Life, dt / Balance.RepairSeconds * (600 / Mathf.Max(600, MaxHealth)) * 4); repairs += part * (Info.Cost.Wood + Info.Cost.Stone) * .3f; if (repairs > 1) { if (Owner.Stock[ResourceKind.Wood] < repairs) return false; Owner.Stock.Consume(ResourceKind.Wood, repairs); repairs = 0; } Life = Mathf.Min(1, Life + part); return true;
        }

        void Finish()
        {
            Complete = true; BuiltAt = Game.Clock; if (Shown) Game.Effects.Dust(transform.position, Foot.X, IsWall ? 7 : 14, 1.8f); Furnish(); Smoke(); ShowBanner(); if (Info.Perks.Length > 0 || Info.Landmark) Owner.Recount(); Game.Finished(this);
        }
        /// <summary>The scaffold goes away, and the place gets its well, field or pier.</summary>
        public void Furnish()
        {
            scaffold.gameObject.SetActive(false); ShowArm(); Vector3 At(float x, float z) => new(x, 0, z);
            switch (Kind)
            {
                case BuildingKind.Well: AddSource(ResourceKind.Water, Balance.GatherRate(ResourceKind.Water), 2.6f, "Drawing water", null, null, At(1.75f, 1.75f), At(-1.75f, 1.75f), At(1.75f, -1.75f), At(-1.75f, -1.75f)); if (Hemmed != 0) FindPlaces(); bucket = Game.Assets.Spawn("WellBucket", Visual).transform; bucket.localPosition = new Vector3(0, 2.2f, 0); break;
                case BuildingKind.Farm: AddSource(ResourceKind.Food, Balance.FarmRate, 4.5f, "Farming", null, Stat.Farm, At(3.4f, 4.9f), At(-3.4f, 2.1f), At(3.4f, -.7f), At(3f, -3.5f)); Field = gameObject.AddComponent<Field>(); Field.Setup(this, Game.Assets); break;
                case BuildingKind.FisherHut: Game.AddDeck(new Deck(this, Doorstep, transform.forward, 3.4f, 11, transform.position.y + .3f)); AddSource(ResourceKind.Food, Balance.FishRate, 1, "Fishing", "ToolRod", Stat.Fish, At(-.8f, 9), At(.8f, 10.6f), At(-.6f, 13.2f)); Source.transform.position = Doorstep; break;
                case BuildingKind.Bakery: AddShop("Baking bread", Stat.Baking); break; case BuildingKind.Brewery: AddShop(Owner.Civ.Kind == CivKind.Germans ? "Brewing ale" : "Making wine", Stat.Brewing); break; case BuildingKind.Weaver: AddShop("Making cloth", Stat.Weaving); break;
            }
        }
        public override void Restored() { dusty = Progress; begun = Vector4.one * Begun; ShowAge(); opened = -1; ShowProgress(); Smoke(); ShowBanner(); DropFlames(); }

        void AddSource(ResourceKind kind, float rate, float radius, string verb, string tool, Stat? better, params Vector3[] spots)
        {
            Source = new GameObject("Source").AddComponent<ResourceNode>(); Source.transform.SetParent(transform, false); for (int i = 0; i < spots.Length; i++) spots[i] = transform.TransformPoint(spots[i]); Source.SetupWorkplace(Game, this, kind, rate, radius, verb, tool, better, spots);
        }
        /// <summary>A workshop. Where people stand in its yard, and what they look at there, belongs to the model.</summary>
        void AddShop(string verb, Stat better)
        {
            var kind = Info.Makes.Value; var places = ShopPlaces.All[ModelOf(Kind, Owner.Civ, Owner.Age)]; views = places.Select(p => transform.TransformPoint(p.view)).ToArray(); AddSource(kind, Balance.MakingRate(kind), 4, verb, null, better, places.Select(p => p.stand).ToArray());
        }
        [Unsaved] Vector3[] views;
        /// <summary>The way someone at work in a yard looks: at the oven, the vat or the loom before them.</summary>
        Vector3 ViewFrom(Vector3 at) { int best = 0; float bd = float.MaxValue; for (int i = 0; i < views.Length; i++) { float d = Game.Flat(Source.PlaceAt(i), at); if (d < bd) { bd = d; best = i; } } return views[best]; }
        static readonly List<Vector3> way = new();
        /// <summary>The way from outside to a work spot, around the walls.</summary>
        public void WayIn(Vector3 from, Vector3 spot, Action<Vector3> add) { way.Clear(); if (Kind == BuildingKind.FisherHut) { Foot.Around(from, Doorstep, way); way.Add(spot); } else House.Around(from, spot, way); foreach (var p in way) add(p); }
        public Vector3 WorkView(Vector3 at, float lean) => views != null ? ViewFrom(at) : Kind == BuildingKind.FisherHut ? at + transform.right * (transform.InverseTransformPoint(at).x < 0 ? -1 : 1) + transform.forward * (lean * .5f) : transform.position;

        // ---------- improvements ----------
        public Upgrade? Making { get; private set; }
        public float MakeProgress { get; private set; }
        /// <summary>Null when it can be made now, otherwise the reason why not.</summary>
        public string WhyNot(Upgrade u)
        {
            var i = Balance.Upgrades[u]; if (!Complete || i.At != Kind) return "Not here"; if (!Game.Offers(u)) return "There are no winters in this match"; if (Owner.Upgrades.Contains(u)) return "Already known"; if (i.Age > Owner.Age) return $"Needs the {Balance.AgeName(i.Age)}"; if (i.After is { } b && !Owner.Upgrades.Contains(b)) return $"Needs {Balance.Upgrades[b].Name} first";
            if (Making != null) return "Another improvement is being made here"; foreach (var o in Owner.Buildings) if (o.Making == u) return "Is being made already"; return null;
        }
        public bool CanMake(Upgrade u) => WhyNot(u) == null;
        public bool Make(Upgrade u) { if (!CanMake(u) || !Owner.Stock.Pay(Owner.CostOf(u))) return false; Making = u; MakeProgress = 0; return true; }

        // ---------- training ----------
        public readonly List<UnitKind> Queue = new();
        public int Queued => Queue.Count;
        public float TrainProgress { get; private set; }
        public IEnumerable<UnitKind> Trains => Owner.Civ.TrainsAt(Kind);
        public bool HousingFull => Queue.Count > 0 && Owner.Info(Queue[0]) is { People: > 0 } i && Owner.People + i.People > Owner.Housing;
        public string WhyNot(UnitKind k)
        {
            var i = Owner.Info(k); if (!Complete || !Trains.Contains(k)) return "Not here"; if (i.Age > Owner.Age && !(k == UnitKind.Monk && Info.Landmark)) return $"Needs the {Balance.AgeName(i.Age)}"; if (Queue.Count >= Balance.MaxQueue) return "The queue is full"; if (i.Limit > 0 && Owner.CountOf(k) >= i.Limit) return $"Not more than {i.Limit} at once"; if (i.Class == UnitClass.Ship && Game.IcedIn(this)) return "The harbour is frozen"; if (i.Class == UnitClass.Ship && Owner.Ships.Count() + Owner.Buildings.Sum(b => b.Queue.Count(q => Owner.Info(q).Class == UnitClass.Ship)) >= Balance.MaxShips) return "Your fleet is full"; return null;
        }
        public bool Train(UnitKind k) { if (WhyNot(k) != null || !Owner.Stock.Pay(Owner.CostOf(k))) return false; Queue.Add(k); return true; }
        public bool TrainVillager() => Train(UnitKind.Villager);
        /// <summary>Takes the last one out of the queue and gives everything back.</summary>
        public void Cancel() { if (Queue.Count == 0) return; Owner.Stock.Refund(Owner.CostOf(Queue[^1])); Queue.RemoveAt(Queue.Count - 1); if (Queue.Count == 0) TrainProgress = 0; }
        public float TrainSeconds(UnitKind k) { var i = Owner.Info(k); return i.Seconds / (k == UnitKind.Villager ? Owner.Of(Stat.Training) : Owner.Of(Stat.Recruiting)); }

        /// <summary>Where new people step out: on the side of their goal, but never into a corner that walls have closed off.</summary>
        Vector3 Exit(Vector3 aim)
        {
            var nav = Game.Map.Nav; bool Dry(Vector3 p) => Game.Map.HeightAt(p) >= .5f && nav.IsWalkable(p, Owner.Index); bool Leads(Vector3 p, Vector3 to) => nav.FindPath(p, to, false, trial, null, .8f, Owner.Index) && nav.Arrives; var home = Owner.Home ? Owner.Home.Doorstep : aim; if (!Game.SameLand(transform.position, home)) home = aim;
            var best = Foot.Edge(aim, 1); if (Dry(best) && (Leads(best, aim) || Leads(best, home))) return best; float bd = float.MaxValue; bool found = false; for (int i = 0; i < Foot.Slots; i++) { var p = Foot.Slot(i, 1.1f); float d = Game.Flat(p, aim); if (d >= bd || !Dry(p) || !Leads(p, home)) continue; bd = d; best = p; found = true; }
            if (!found && !Dry(best)) nav.NearestOn(Doorstep, Doorstep, 40, out best); return best;
        }
        static readonly List<Vector3> trial = new();
        void TickTraining(float dt)
        {
            if (Queue.Count == 0 || HousingFull || Game.Map.Nav.Frozen && Owner.Info(Queue[0]).Class == UnitClass.Ship && Game.IcedIn(this) || (TrainProgress += dt / TrainSeconds(Queue[0])) < 1) return;
            var kind = Queue[0]; Queue.RemoveAt(0); TrainProgress = 0; var info = Owner.Info(kind); Vector3 spot;
            if (info.Class == UnitClass.Ship) { if (!Game.Map.Nav.Nearest(transform.position + transform.forward * 30, true, 60, out spot)) return; var ship = (Ship)Game.SpawnUnit(Owner, kind, spot); ship.transform.rotation = transform.rotation; if (RallyPoint is { } sea && Game.Map.Nav.IsSailable(sea)) ship.MoveTo(sea); Game.Trained(this, ship); return; }
            spot = Exit(Flag ?? Doorstep); var unit = Game.SpawnUnit(Owner, kind, Game.Map.OnGround(spot)); SendOff(unit);
            Game.Trained(this, unit);
        }

        // ---------- faith ----------
        readonly List<Unit> praying = new(); public readonly List<Relic> Relics = new();
        /// <summary>Everyone who prays here or is on the way.</summary>
        public IReadOnlyList<Unit> Congregation => praying;
        public int Praying => praying.Count;
        public bool OpensForPrayer => Complete && Alive && Info.Prayers && !Burning;
        public int Prayers(bool coming) { int n = 0; foreach (var u in praying) if (u && (coming || u.IsPraying)) n += u is Monk ? Balance.MonkPrayers : 1; return n; }
        /// <summary>Faith in one second: from those who kneel here, from relics, and from the building itself.</summary>
        public float FaithRate { get { float f = Info.FaithPerSecond + Relics.Count * Balance.RelicFaith; foreach (var u in praying) if (u && u.IsPraying) f += u is Monk ? Balance.PrayerFaith : Balance.LayFaith; return f * Owner.Of(Stat.Faith); } }
        /// <summary>Finds a place to kneel: in rows before the door, with a way between them, or along the walls when there is no room.</summary>
        public bool StartPraying(Unit u, out Vector3 spot)
        {
            praying.RemoveAll(x => !x.Here() || x == u); spot = Doorstep; if (praying.Count >= Balance.PrayerPlaces) return false; var ahead = Doorstep - transform.position; ahead.y = 0; ahead.Normalize(); var side = new Vector3(ahead.z, 0, -ahead.x); bool found = false;
            for (int i = 0; i < 16 && !found; i++) { spot = Doorstep + ahead * (1.6f + i / 4 * 2.1f) + side * ((i % 2 == 0 ? -1 : 1) * (1.5f + i / 2 % 2 * 1.8f)) + new Vector3(Noise.Hash(Id, i, 5) - .5f, 0, Noise.Hash(Id, i, 6) - .5f) * .4f; found = Free(ref spot); }
            if (!found) { spot = Doorstep; float bd = float.MaxValue; for (int i = 0; i < Foot.Slots; i++) { var p = Foot.Slot(i, 1.1f); float d = Game.Flat(p, Doorstep); if (d < bd && Free(ref p)) { bd = d; spot = p; } } } praying.Add(u); return true;
        }
        bool Free(ref Vector3 p) { p = Game.Map.OnGround(p); if (!Game.Map.Nav.IsWalkable(p, Owner.Index) || Mathf.Abs(p.y - Doorstep.y) > 1.6f || p.y < .4f) return false; foreach (var o in praying) if (Game.Flat(o.Prayer, p) < 1.3f) return false; return true; }
        /// <summary>Somebody has arrived. Games that were saved before villagers could pray need this.</summary>
        internal void Kneel(Unit u) { if (!praying.Contains(u)) praying.Add(u); }
        public void StopPraying(Unit u) => praying.Remove(u);
        public void Keep(Relic r) { Relics.Add(r); r.Rest(this); Game.Notify(Owner, "A relic rests in your temple. It brings faith and gold."); }

        // ---------- defence ----------
        public int Arrows => !Complete ? 0 : Kind == BuildingKind.Hearth ? Info.Arrows + (int)Owner.Of(Stat.HearthArrows) : Kind == BuildingKind.Lookout ? (int)Owner.Of(Stat.LookoutArrows) : Info.Arrows;
        float shot, care; readonly List<Unit> targets = new();
        void Defend(float dt)
        {
            if (Info.Arm != null) { Aim(dt); return; } if (Arrows == 0 || (shot -= dt) > 0) return; shot = .4f; Game.FoesNear(Owner, this, ArrowReach(Kind), Arrows, targets); if (targets.Count == 0) return; shot = Balance.ArrowSeconds / (IsWall ? Owner.Of(Stat.TowerSpeed) : 1); bool fire = Kind == BuildingKind.Colossus;
            for (int i = 0; i < Arrows; i++) { var t = targets[i % targets.Count]; var from = transform.position + Vector3.up * Mathf.Min(height * .8f, 16) + Vector3.ClampMagnitude(new Vector3(t.transform.position.x - transform.position.x, 0, t.transform.position.z - transform.position.z), Info.Foot.x * .7f); Game.Shoot(this, from + UnityEngine.Random.insideUnitSphere, t, Balance.ArrowDamage * (1 + .15f * (int)Owner.Age) * (fire ? 1.6f : 1), fire ? "Flame" : "Arrow", i * .06f); }
        }

        public override void Fall()
        {
            if (!Game.IsReplica) foreach (var u in Queue) Owner.Stock.Refund(Owner.CostOf(u)); Queue.Clear(); foreach (var r in Relics) r.Drop(Game.Map.OnGround(Foot.Edge(transform.position + UnityEngine.Random.insideUnitSphere, 2))); Relics.Clear(); if (Source) Source.Remove(); ThrowDown(); Game.RemoveBuilding(this);
        }

        // ---------- forester ----------
        public int TreesAround { get { int n = 0; foreach (var x in Game.Nodes) if (x.Kind == ResourceKind.Wood && Game.Flat(x.transform.position, transform.position) < TreeRange) n++; return n; } }
        void TickForester(float dt)
        {
            if ((plantTimer += dt * Owner.Of(Stat.Planting)) < 9) return; plantTimer = 0; if (TreesAround >= 16) return;
            for (int i = 0; i < 12; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2, d = 10 + (float)random.NextDouble() * 15; var p = Game.Map.OnGround(transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d);
                if (p.y < 1.9f || Game.Map.SlopeAt(p.x, p.z) > .6f || !Game.Map.Nav.IsWalkable(p) || Game.World.Paths.IsPath(p)) continue;
                bool free = true; foreach (var n in Game.Nodes) if (Game.Flat(n.transform.position, p) < 3.4f) { free = false; break; }
                if (free) foreach (var o in Game.Players) foreach (var b in o.Buildings) free &= b.Foot.Distance(p) > 4;
                if (!free) continue;
                Game.AddNode(new NodeSpawn(IslandMap.TreeFor(Game.Map.IslandAt(p)?.Biome ?? Biome.Temperate, p.y, (float)random.NextDouble() * .6f - .3f, (float)random.NextDouble()), ResourceKind.Wood, p, 50), .05f); return;
            }
        }

        /// <summary>Fields rest in winter, and when they can be worked again, their farmers come back by themselves.</summary>
        internal void TickField(float dt)
        {
            float flow = Game.Flow(this); bool rests = flow <= 0; if (rests != Field.Rests) { Field.Rest(rests); if (!Game.IsReplica) foreach (var v in Owner.Villagers) if (v.Plot == this) if (rests) v.Leaves(); else v.Return(); } Field.Grow(dt * flow);
        }

        public override void Tick(float dt)
        {
            if (!Complete) { if (Kind == BuildingKind.Hearth) Work(dt); return; } // the ship's crew builds the Hearth
            if (Kind == BuildingKind.ForesterLodge) TickForester(dt); if (Field) TickField(dt); if (Kind == BuildingKind.Well) Watch(dt); Burn(dt); if (!Alive) return; TickTraining(dt); Defend(dt);
            if (Making is { } u && (MakeProgress += dt / Balance.Upgrades[u].Seconds) >= 1) { Making = null; Owner.Learn(u); Game.Notify(Owner, $"{Balance.Upgrades[u].Name}: {Balance.Upgrades[u].Description}"); }
            if (Info.Prayers || Info.FaithPerSecond > 0) Owner.Stock.Add(ResourceKind.Faith, FaithRate * dt); if (Info.GoldPerSecond > 0) Owner.Stock.Add(ResourceKind.Gold, Info.GoldPerSecond * dt);
            if (Relics.Count > 0) Owner.Stock.Add(ResourceKind.Gold, Relics.Count * Balance.RelicGold * dt);
            if (Info.HealRadius > 0 && (care += dt) > 1) { foreach (var e in Owner.Entities) if (e is Unit { Present: true, Life: < 1 } x && x.Class != UnitClass.Ship && x.Class == UnitClass.Siege == (Kind == BuildingKind.SiegeWorkshop) && Foot.Distance(x.transform.position) < Info.HealRadius) x.Heal(2 * Owner.Of(Stat.Healing) * care); care = 0; }
        }

        void Update()
        {
            Land(Time.deltaTime); if (Shown && IsWall) Move(Time.deltaTime); if (Shown && model) Flicker(Time.deltaTime);
            if (!bucket) return; if (Source.Workers > 0 && AnyAtWork()) crank += Time.deltaTime * .9f * Owner.WorkRate; bucket.localPosition = new Vector3(0, 1.55f + Mathf.Cos(crank * Mathf.PI) * .65f, 0); bucket.localRotation = Quaternion.Euler(0, crank * 40, 0);
        }
        bool AnyAtWork() { foreach (var e in Owner.Entities) if (e is Villager v && v.IsWorkingAt(Source)) return true; return false; }

        public override void UpdateSeen(bool visibleNow) { seen |= visibleNow; SetShown(seen); }
        /// <summary>Has the other side ever seen this building?</summary>
        public bool Seen => seen; public void Noticed(bool visibleNow) => seen |= visibleNow;
    }
}
