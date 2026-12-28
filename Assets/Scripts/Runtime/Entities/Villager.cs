using UnityEngine;

namespace HearthAndDominion
{
    public enum VillagerTask { Idle, Moving, Gathering, Building, Hunting, Fighting, Fleeing, Dousing, Praying, Leaving, Planting }

    /// <summary>Gathers, builds and repairs. A hunter is a villager with a bow who only goes after game.</summary>
    public sealed partial class Villager : Unit
    {
        enum Step { ToNode, ToSpot, Working, ToStore }
        public bool IsHunter => Kind == UnitKind.Hunter;
        protected override float Speed => base.Speed * Owner.Of(Stat.Walk) * (Carrying > 0 ? .92f : 1) * (Game.World.Paths.IsPath(transform.position) ? Balance.PathSpeed : 1);
        float Capacity(ResourceKind k) => Owner.Capacity(k);
        public override bool Crowds => Task is VillagerTask.Idle or VillagerTask.Fighting && !swinging;

        public VillagerTask Task { get; private set; }
        public bool IsIdle => Task == VillagerTask.Idle && !IsBoarding && !Bound && Present && Errands.Count == 0;
        public float Carrying { get; private set; }
        public ResourceKind CarryKind { get; private set; }
        public bool IsWorkingAt(ResourceNode n) => node == n && step == Step.Working && Task == VillagerTask.Gathering;
        /// <summary>Those who leave their well for a moment to fight a fire still belong to it.</summary>
        public ResourceKind? GatheringKind => Task == VillagerTask.Gathering || Task == VillagerTask.Dousing && node ? kind : Task == VillagerTask.Hunting ? ResourceKind.Food : Task == VillagerTask.Planting ? ResourceKind.Wood : null;
        public Building Site => Task == VillagerTask.Building ? site : null;
        public Vector3 WorkPoint { get; private set; }
        /// <summary>The field this villager belongs to. In winter they may work elsewhere, and in spring they return.</summary>
        public Building Plot { get; private set; }
        /// <summary>What a farmer does while the field rests: the same as last winter, and the first time they go for firewood.</summary>
        ResourceNode chore; ResourceKind chores; Vector3? choreAt;
        Step step; ResourceNode node, resume; Building site, store; ResourceKind kind; ResourceKind? resumeKind; Vector3 lastSpot; int retries, slot, vain; float lean, seek; int rounds; bool homeward; Building unfinished; bool swinging, guards, mows; Animal prey; Entity foe;

        protected override void Prepare() { lean = Noise.Hash(Id, 4, 2); lastSpot = transform.position; }

        // ---------- orders ----------
        void Drop() { if (node) node.Leave(this); node = null; if (site) site.LeaveSite(this); site = store = null; if (church) church.StopPraying(this); church = null; prey = null; foe = null; retries = 0; swinging = false; pit = null; dig = 0; StopBoarding(); ForgetWall(); DropBucket(); Pace = null; }
        /// <summary>The place at work is free again.</summary>
        public override void Fall() { base.Fall(); Drop(); }
        protected override void DropOrders() { Drop(); resume = null; resumeKind = null; unfinished = null; grove = null; Task = VillagerTask.Idle; }
        public void Stop() { if (IsLeaving) return; DropOrders(); Halt(); guards = true; }
        public void MoveTo(Vector3 goal) { DropOrders(); guards = true; Task = Route(goal) ? VillagerTask.Moving : VillagerTask.Idle; }
        protected override void Ashore(Vector3 goal) { Task = VillagerTask.Moving; lastSpot = goal; guards = false; }

        public bool Gather(ResourceNode target)
        {
            if (target && IsHunter && !target.IsCarcass) return false; Drop(); grove = null; resume = null; guards = homeward = false; rounds = 0; if (!target) { Task = VillagerTask.Idle; return false; }
            if (target.Rests) { Plot = target.Owner; lastSpot = target.transform.position; Task = VillagerTask.Idle; return WinterWork(); }
            if (!target.Join(this)) { target = Game.FindNode(Owner, target.Kind, target.transform.position, 60, target, IsHunter); if (!target || !target.Join(this)) { Task = VillagerTask.Idle; return false; } }
            if (!Game.Year.IsWinter) Plot = null; Task = VillagerTask.Gathering; Take(target); kind = target.Kind;
            if (Carrying > 0 && (CarryKind != kind || Carrying >= Capacity(kind))) Deliver(); else WalkToNode(); return true;
        }

        // ---------- good bye ----------
        /// <summary>Has had enough of this people, and is on the way to the beach.</summary>
        public override bool IsLeaving => Task == VillagerTask.Leaving;
        public bool Depart(Vector3 beach) { if (Aboard || Bound || IsLeaving) return false; Forget(); DropOrders(); Carrying = 0; if (!Route(beach)) return false; Task = VillagerTask.Leaving; return true; }
        /// <summary>Turns around when things have got better in the meantime.</summary>
        void TickLeaving(float dt) { if (Owner.Spirits > Balance.Anger + 12) { MoveTo(Owner.Home ? Owner.Home.Doorstep : transform.position); Game.Notify(Owner, "A villager has turned back and stays with you."); return; } if (Advance(dt)) Game.Lost(this); }

        void Take(ResourceNode n) { node = n; lastSpot = n.transform.position; if (n.Owner && n.Owner.Field) Plot = n.Owner; }
        /// <summary>The field can be worked again: back to it, as soon as everything else is done.</summary>
        internal void Return()
        {
            if (!Present || IsBoarding || !Plot.Here() || !Game.SameShore(transform.position, Plot.transform.position)) { Plot = null; return; } if (Task == VillagerTask.Gathering && node && !(node.Owner && node.Owner.Field)) { chore = node; chores = kind; choreAt = lastSpot; }
            if (Errands.Count > 0) Give(new Errand { Deed = Deed.Gather, Node = Plot.Source, Kind = ResourceKind.Food, At = Plot.transform.position, Text = "back to the field" }, true); else if (Task is VillagerTask.Idle or VillagerTask.Gathering) Gather(Plot.Source); else if (Task != VillagerTask.Moving) { resume = Plot.Source; resumeKind = ResourceKind.Food; }
        }
        /// <summary>The field rests from now on. Whoever was sent elsewhere before does not belong to it any more.</summary>
        internal void Leaves() { if (node != Plot.Source && resume != Plot.Source) Plot = null; }
        bool WinterWork()
        {
            var next = chore && chore.HasRoom && Game.SameShore(chore.transform.position, transform.position) ? chore : choreAt is { } at ? Game.FindNode(Owner, chores, at, 75) : null; if (!next && Plot) next = Game.FindNode(Owner, ResourceKind.Wood, Plot.transform.position, 130); return next && Gather(next);
        }

        public void Hunt(Animal target)
        {
            if (!target) return; if (!target.Alive) { if (target.Carcass) Gather(target.Carcass); return; }
            DropOrders(); guards = false; prey = target; kind = ResourceKind.Food; lastSpot = target.Herd.Home; Task = VillagerTask.Hunting; if (Carrying > 0 && (CarryKind != kind || Carrying >= Capacity(kind))) { Task = VillagerTask.Gathering; Deliver(); }
        }

        /// <summary>A hunter on a wall stays there and does not run after game.</summary>
        public bool Guard(Building wall) { if (!Man(wall)) return false; guards = true; return true; }
        public void Fight(Entity e) { if (!e.Here() || e.Owner.Allied(Owner)) return; Keep(); foe = e; Task = VillagerTask.Fighting; }

        /// <summary>Builds or repairs. The way leads to the closest side, and several builders spread out along the walls.</summary>
        public void Build(Building target)
        {
            if (IsHunter || !target.Here() || target.Complete && (target.Life >= 1 || target.Burning)) return;
            Keep(); site = target; Task = VillagerTask.Building; slot = -1; RouteTo(target); slot = target.JoinSite(this, Destination); if (slot >= 0) WalkToSlot();
        }
        /// <summary>Somebody new comes to help at a building: builds or repairs it. If it stands already, there is the next site close by, the work in it, or a prayer.</summary>
        public bool Help(Building b)
        {
            if (IsHunter || !b.Here()) return false; if (b.Burning) return Douse(b, true); if (!b.Complete || b.Life < .995f) { Build(b); return Task == VillagerTask.Building; }
            Building next = null; float bd = 60; foreach (var o in Owner.Buildings) { float d = o.Foot.Distance(b.transform.position); if (!o.Complete && !o.CutOff && o.Kind != BuildingKind.Hearth && d < bd) { bd = d; next = o; } } if (next) { Build(next); return Task == VillagerTask.Building; }
            return b.Source && (b.Source.HasRoom || b.Source.Rests) ? Gather(b.Source) : b.OpensForPrayer ? Pray(b) : Tend(b);
        }
        /// <summary>Remembers the work at hand to return to it later.</summary>
        void Keep() { var before = Task == VillagerTask.Gathering || Task == VillagerTask.Dousing && node ? node : resume; var k = GatheringKind ?? resumeKind; Drop(); resume = before; resumeKind = k; }
        /// <summary>Drawing water, or on the way with it: may leave for a fire close by.</summary>
        public bool FreeForFire => Task == VillagerTask.Gathering && node && !IsBoarding && Rested;
        /// <summary>Whoever leaves the well without an order keeps the place there.</summary>
        public override bool Douse(Building b, bool order)
        {
            if (!b.Here() || !b.Burning || b.Owner != Owner || Aboard) return false; if (Task != VillagerTask.Dousing) if (order) { Keep(); guards = false; } else { store = null; swinging = false; retries = 0; }
            if (TakeBucket(b, order)) { Task = VillagerTask.Dousing; return true; } AfterFire(); return false;
        }
        void AfterFire()
        {
            if (node) { Task = VillagerTask.Gathering; if (Carrying >= Capacity(kind) - .001f) Deliver(); else WalkToNode(); return; } if (Errands.Count > 0 && !unfinished) { Drop(); Halt(); Task = VillagerTask.Idle; } else Resume();
        }
        void WalkToSlot()
        {
            var side = site.Foot.Slot(slot, .7f); if (Game.Flat(side, Destination) > .8f) Route(side);
        }

        public void ReturnLoad() { if (Carrying <= 0) return; if (Task != VillagerTask.Gathering) { DropOrders(); Task = VillagerTask.Gathering; kind = CarryKind; lastSpot = transform.position; } homeward = true; Deliver(); }

        // ---------- prayer ----------
        Building church; Vector3 pew; [Unsaved] float spark;
        public override bool IsPraying => Task == VillagerTask.Praying && church.Here() && !IsMoving && church.Foot.Distance(transform.position) < Balance.PrayerReach;
        public override Vector3 Prayer => pew;
        /// <summary>Where this villager prays, or is on the way to pray.</summary>
        public Building Church => Task == VillagerTask.Praying ? church : null;
        /// <summary>Goes to kneel before a temple, and remembers the work at hand.</summary>
        public bool Pray(Building b)
        {
            if (IsHunter || !b.Here() || !b.OpensForPrayer || b.Owner != Owner) return false; if (Church == b) return true; if (b.Praying >= Balance.PrayerPlaces) return false; var work = Site ? Site : unfinished; Keep(); unfinished = work;
            b.StartPraying(this, out pew); church = b; guards = false; Task = VillagerTask.Praying; Route(pew); return true;
        }
        /// <summary>Stands up and goes back to the work from before.</summary>
        public bool Rise() { if (Task != VillagerTask.Praying) return false; Resume(); return true; }
        void TickPrayer(float dt)
        {
            if (!church.Here() || church.Burning) { Resume(); return; } if (!Advance(dt)) return; if (!IsPraying) { Game.Notify(Owner, $"Nobody can get to the {church.Title}."); Resume(); return; } church.Kneel(this); Face(church.transform.position);
        }

        // ---------- danger ----------
        protected override void OnHurt(Entity by)
        {
            if (!by.Here() || IsLeaving || Task is VillagerTask.Fighting or VillagerTask.Fleeing or VillagerTask.Moving || IsBoarding || Summoned) return;
            if (by is Animal || (IsHunter && by is Unit)) { if (Task != VillagerTask.Hunting || by is Animal { Dangerous: true }) Fight(by); return; }
            if (Bound) return; var home = Owner.Home; if (!home || home.Foot.Distance(transform.position) < 14) return; var work = Site; Keep(); unfinished = work; Task = VillagerTask.Fleeing; seek = 9; RouteTo(home);
        }
        void Resume()
        {
            Halt(); var work = unfinished; unfinished = null; if (work.Here() && (!work.Complete || work.Life < 1)) { Task = VillagerTask.Idle; Build(work); if (Task == VillagerTask.Building) return; }
            if (Grove is { } wood && Tend(wood)) return; var n = resume; var k = resumeKind; Drop(); resume = null; resumeKind = null; Task = VillagerTask.Idle;
            if (n && n.Amount > 0 && Gather(n)) return; if (IsHunter && k != null) { NextPrey(); return; } if (k is { } r) { Task = VillagerTask.Gathering; kind = r; NextNode(); }
        }

        // ---------- work ----------
        void WalkToNode()
        {
            step = Step.ToNode; if (!node.Owner) { WorkPoint = node.StandFor(this, transform.position); Route(WorkPoint); return; }
            WorkPoint = node.SpotOf(this) ?? node.transform.position; var hut = node.Owner; if (hut.Hemmed != 0) { Route(WorkPoint); return; } if (hut.Foot.Distance(transform.position) < 8 || !hut.Foot.Solid) { Follow(); hut.WayIn(transform.position, WorkPoint, Waypoint); return; }
            Route(hut.transform.position, hut.Foot); if (Shut) return; var from = Destination; hut.WayIn(from, WorkPoint, Then);
        }
        void Waypoint(Vector3 p) => Then(p);
        protected override void Again() { if (Task == VillagerTask.Gathering && step == Step.ToNode && node && node.Owner) WalkToNode(); else base.Again(); }

        /// <summary>Drops the load at the closest side of the closest building that takes it.</summary>
        void Deliver() { step = Step.ToStore; swinging = false; store = Game.NearestDropOff(Owner, transform.position, CarryKind); if (store) RouteTo(store); else { Drop(); Halt(); Task = VillagerTask.Idle; } }

        /// <summary>The next order starts when the source is used up. Wells, farms and fishing grounds never are: there it takes a few full loads.</summary>
        bool Finished => homeward || !node || node.Amount <= 0 || node.Endless && rounds >= Balance.QueueRounds;

        /// <summary>There is no way to any source around here: bring home what there is, then wait for a new order.</summary>
        void Rest() { vain = 0; grove = null; if (node) node.Leave(this); node = null; if (Carrying > .5f) Deliver(); else { Drop(); Halt(); Task = VillagerTask.Idle; } }

        void NextNode()
        {
            if (node && node.Rests && Errands.Count == 0 && WinterWork()) return; var old = node; if (node) node.Leave(this); node = null; swinging = false; if (IsHunter) { if (Carrying > 2) Deliver(); else NextPrey(); return; }
            if (Errands.Count > 0) { if (Carrying > .5f) Deliver(); else { Drop(); Halt(); Task = VillagerTask.Idle; } return; } // the queue goes on elsewhere
            if (Grove) { TendOn(old); return; } var found = Game.FindNode(Owner, kind, lastSpot, 75, old);
            if (found && found.Join(this)) { Take(found); if (Carrying >= Capacity(kind)) Deliver(); else WalkToNode(); }
            else if (Carrying > 0) Deliver(); else { Task = VillagerTask.Idle; Halt(); }
        }

        void NextPrey()
        {
            if (Errands.Count > 0) { Drop(); Halt(); Task = VillagerTask.Idle; return; }
            var meat = Game.FindNode(Owner, ResourceKind.Food, lastSpot, 60, null, true); if (meat && Gather(meat)) return;
            var a = Game.FindPrey(Owner, transform.position, Balance.PreyRange, IsHunter); if (a) Hunt(a); else { Drop(); Halt(); Task = VillagerTask.Idle; seek = 5; }
        }

        public override void Tick(float dt)
        {
            Cool(dt); if (TickBoarding(dt) || TickWall(dt)) return; if (IsMoving && Task != VillagerTask.Idle) Game.World.Paths.Tread(transform.position, dt * .13f);
            if (Errands.Count > 0 && (Task == VillagerTask.Idle || IsPraying) && NextErrand()) return;
            switch (Task)
            {
                case VillagerTask.Idle: if (IsMoving) Advance(dt); if (IsHunter && (seek -= dt) < 0) { seek = 1; var threat = Game.NearestFoe(this, OnTop ? Reach : 24, false); if (threat) Fight(threat); else if (!guards) { seek = 4; NextPrey(); } } break;
                case VillagerTask.Moving: if (Advance(dt)) { Task = VillagerTask.Idle; Pace = null; seek = 1; } break;
                case VillagerTask.Building: TickBuild(dt); break;
                case VillagerTask.Gathering: TickGather(dt); break;
                case VillagerTask.Hunting:
                    if (!prey || (!prey.Alive && !prey.Carcass)) NextPrey(); else if (!prey.Alive) { if (!Gather(prey.Carcass)) NextPrey(); } else if (!Engage(prey, dt)) NextPrey(); break;
                case VillagerTask.Fighting: if (!Engage(foe, dt, !OnTop) || (foe is Animal && Game.Flat(foe.transform.position, transform.position) > 30)) { if (IsHunter && foe is Animal { Carcass: { } meat } && meat && Gather(meat)) break; Resume(); } break;
                case VillagerTask.Dousing: if (!TickBucket(dt)) AfterFire(); break;
                case VillagerTask.Praying: TickPrayer(dt); break;
                case VillagerTask.Leaving: TickLeaving(dt); break;
                case VillagerTask.Planting: TickPlanting(dt); break;
                case VillagerTask.Fleeing: Advance(dt); if ((seek -= dt) < 0) Resume(); break;
            }
        }
        public override float Reach => IsHunter ? Info.Range + Owner.Of(Stat.HuntRange) + HighGround : Task == VillagerTask.Hunting ? 9 : Info.Range;
        public override float Attack => IsHunter ? Info.Attack * Owner.Of(Stat.Hunt) : Task == VillagerTask.Hunting ? 8 : Info.Attack;

        void TickBuild(float dt)
        {
            if (!site.Here() || (site.Complete && site.Life >= 1)) { FinishBuild(); return; } if (site.Complete && site.Burning) { var b = site; if (Douse(b, true)) unfinished = b; else Game.Notify(Owner, "There is no way to a well, so the fire cannot be put out."); return; } // first the fire, then the repairs
            if (!Advance(dt)) return;
            if (site.Foot.Distance(transform.position) > 3.5f) { swinging = false; if (++retries > 3) { site.CutOffUntil = Game.Clock + 25; Game.Notify(Owner, $"Nobody can get to the {site.Info.Name}."); FinishBuild(); } else Route(site.transform.position, site.Foot); return; }
            swinging = true; Face(site.Foot.Edge(transform.position, 0)); if (site.Complete) { if (!site.Repair(dt)) { Game.Notify(Owner, "Not enough wood for repairs."); FinishBuild(); } } else site.Work(dt * Owner.WorkRate * Owner.Of(Stat.Build));
        }

        void FinishBuild()
        {
            var done = site; bool repaired = done && done.Complete && done.BuiltAt < Game.Clock - 1; if (site) site.LeaveSite(this); site = null; swinging = false; if (Errands.Count > 0) { Halt(); Task = VillagerTask.Idle; return; } Building next = null; float bd = 60;
            foreach (var b in Owner.Buildings) { float d = b.Foot.Distance(transform.position); if (!b.Complete && !b.CutOff && b.Kind != BuildingKind.Hearth && d < bd) { bd = d; next = b; } }
            if (next) { Task = VillagerTask.Idle; Build(next); return; }
            if (!repaired && done && done.Source && (done.Source.HasRoom || done.Source.Rests)) Gather(done.Source); else if (!repaired && done && Tend(done)) { } else if (resume || resumeKind != null || grove) Resume(); else { Drop(); Halt(); Task = VillagerTask.Idle; }
        }

        /// <summary>Walks along the rows and works on one plant after the other.</summary>
        void Till(Field field, float dt)
        {
            field.Work(this, Mathf.Clamp(node.PlaceOf(this), 0, 3), dt, out var stand, out var look, out mows); var p = transform.position; if (Game.Flat(p, stand) < .2f) { Face(look); return; } Face(stand); stand.y = p.y; p = Vector3.MoveTowards(p, stand, 2.3f * dt); transform.position = Place(p); swinging = Game.Flat(p, stand) < .2f;
        }

        void TickGather(float dt)
        {
            if (step == Step.ToStore)
            {
                if (!store.Here()) { Deliver(); return; }
                if (store.Foot.Distance(transform.position) > 1.3f) { if (!Advance(dt)) return; if (store.Foot.Distance(transform.position) > 4) { if (++retries > 3) { Drop(); Task = VillagerTask.Idle; } else Deliver(); return; } }
                retries = 0; Halt(); Owner.Stock.Add(CarryKind, Carrying); Game.Popup(Owner, transform.position + Vector3.up * 4.5f, $"+{Mathf.RoundToInt(Carrying)}{Balance.Unit(CarryKind)}", CarryKind, true); Carrying = 0; rounds++;
                if (Errands.Count > 0 && Finished) { var before = node; var sort = kind; Drop(); resume = before; resumeKind = sort; Task = VillagerTask.Idle; return; } // the load is home: on to the next order
                if (Task == VillagerTask.Gathering && prey) { Hunt(prey); return; } if (node && node.Amount > 0 && !node.Rests) WalkToNode(); else NextNode(); return;
            }
            if (!node || node.Amount <= 0 || node.Rests) { NextNode(); return; }
            if (step == Step.ToNode)
            {
                if (!Advance(dt)) return;
                if (Game.Flat(transform.position, WorkPoint) > 3.5f) { if (Shut || ++retries > 1) { retries = 0; Game.NoWayTo(Owner, node); if (++vain > 3) Rest(); else NextNode(); } else WalkToNode(); return; }
                retries = vain = 0; step = Step.ToSpot; if (CarryKind != kind) { Carrying = 0; CarryKind = kind; }
            }
            if (step == Step.ToSpot)
            {
                var p = transform.position; var spot = WorkPoint; p.y = spot.y = 0; if ((spot - p).sqrMagnitude > .01f) { Face(spot); p = Vector3.MoveTowards(p, spot, Speed * dt); p.y = Game.FloorAt(p); transform.position = p; return; }
                step = Step.Working;
            }
            swinging = true; if (node.Owner && node.Owner.Field) Till(node.Owner.Field, dt); else Face(node.Owner ? node.Owner.WorkView(transform.position, lean) : node.transform.position); float made = Mathf.Min(node.Rate * Owner.ToolRate(kind) * node.Bonus(Owner) * dt, Capacity(kind) - Carrying); if (node.Makes) { made = Owner.Supply(kind, made); swinging = made > 0; } Carrying += node.Take(made);
            if (Carrying >= Capacity(kind) - .001f) { swinging = false; Deliver(); } else if (!node || node.Amount <= 0) NextNode();
        }

        // ---------- looks ----------
        static readonly string[] Loads = { "LoadWood", "LoadFood", "LoadWater", "LoadStone", "LoadGold", null, "LoadBread", "LoadAle", "LoadCloth" }; Act doing; [Unsaved] string bag;
        Act Doing => IsPraying ? Act.Pray : !swinging || IsMoving ? Act.None : Task == VillagerTask.Building ? Act.Hammer : Task == VillagerTask.Planting ? Act.Hoe : !node ? Act.None : node.Owner ? node.Owner.Kind switch { BuildingKind.Well => Act.Haul, BuildingKind.Farm => mows ? Act.Scythe : Act.Hoe, BuildingKind.Bakery => node.PlaceOf(this) == 0 ? Act.Bake : Act.Knead, BuildingKind.Brewery => node.PlaceOf(this) == 0 && Owner.Civ.Kind == CivKind.Greeks ? Act.Tread : Act.Stir, BuildingKind.Weaver => node.PlaceOf(this) == 2 ? Act.Shear : Act.Weave, _ => Act.Fish } : node.IsCarcass ? Act.Butcher : node.Kind switch { ResourceKind.Wood => node.Felled ? Act.Split : Act.Chop, ResourceKind.Food => Act.Berries, _ => Act.Mine };
        protected override void Describe(ref Mood m)
        {
            doing = Doing; m.Calm = false; m.Load = Carrying > 2 && !swinging && !(node && node.Makes && step == Step.Working) && Task != VillagerTask.Fighting && doing != Act.Pray ? CarryKind == ResourceKind.Drink && Owner.Civ.Kind == CivKind.Greeks ? "LoadWine" : Loads[(int)CarryKind] : null; if (bag != null && m.Load == null && !swinging) Sounds.Stored(bag, transform.position); bag = m.Load; if (doing == Act.Pray) { m.Act = doing; if ((spark -= m.Dt) < 0) { spark = 2.2f + lean; Game.Effects.Rise(transform.position + Vector3.up * 1.2f, new Color(1, .86f, .5f), 1); } } else if (doing != Act.None) { m.Act = doing; m.Rate = Mathf.Sqrt(Owner.WorkRate); } else if (m.Act != Act.None && !IsHunter) m.Act = Task == VillagerTask.Hunting ? Act.Throw : Act.Fight;
            m.Tool = doing switch { Act.Hammer => "ToolHammer", Act.Chop or Act.Split => "ToolAxe", Act.Mine => "ToolPick", Act.Berries => "ToolBasket", Act.Hoe => "ToolHoe", Act.Scythe => "ToolScythe", Act.Fish => "ToolRod", Act.Butcher => "ToolKnife", Act.Bake => "ToolPeel", Act.Stir => "ToolPaddle", Act.Shear => "ToolShears", _ => null };
            if (!IsHunter && Task is VillagerTask.Fighting or VillagerTask.Hunting) m.Weapon = Task == VillagerTask.Hunting ? "Spear" : "ToolAxe"; m.Angry = Task is VillagerTask.Fighting or VillagerTask.Hunting; if (doing is Act.Haul or Act.Fish) m.Focus = Focus;
        }
        /// <summary>The pulley of the well, or the place in the water where the float lies.</summary>
        Vector3 Focus => doing == Act.Haul ? node.Owner.Pulley + (transform.position - node.Owner.transform.position).normalized * .16f : new Vector3(0, .12f, 0) + Vector3.Scale(transform.position + transform.forward * (6.2f + lean * 1.5f) + transform.right * (lean - .5f) * 2, new Vector3(1, 0, 1));
        /// <summary>The tool strikes: chips, sparks, soil and drops fly.</summary>
        protected override void Struck()
        {
            if (Dousing) { Splash(); return; } if (!Shown) return; Sounds.Work(doing, node, site, transform.position); var fx = Game.Effects; Vector3 At(float ahead, float up) => transform.position + transform.forward * ahead + Vector3.up * up; switch (doing)
            {
                case Act.Hammer: fx.Burst(At(1.1f, 1.7f), new Color(.86f, .7f, .46f), 2, 2.4f); break; case Act.Hoe: fx.Burst(At(1.5f, .4f), new Color(.42f, .28f, .17f), 4, 2.2f); break; case Act.Scythe: fx.Burst(At(1.4f, .7f), new Color(.93f, .77f, .33f), 6, 3); break;
                case Act.Fish: fx.Burst(Focus, new Color(.86f, .95f, 1), 9, 3.4f); break; case Act.Haul: fx.Burst(node.Owner.Pulley + Vector3.down * 1.2f, new Color(.6f, .88f, .98f), 1, 1.2f); break; case Act.Mine: node.Hit(transform.position); fx.Sparks(At(1.45f, 1.25f), 5); break; case Act.Butcher or Act.None: break; case Act.Knead: fx.Burst(At(.8f, 1.5f), new Color(.93f, .89f, .8f), 3, 1.2f); break; case Act.Stir: fx.Burst(At(1.1f, 1.7f), new Color(.88f, .8f, .62f), 2, 1.1f); break; case Act.Tread: fx.Burst(At(.1f, .9f), new Color(.45f, .12f, .24f), 4, 2); break; case Act.Shear: fx.Burst(At(.9f, 1), new Color(.94f, .92f, .86f), 3, 1.2f); break; case Act.Bake or Act.Weave: break; default: if (node) node.Hit(transform.position); break;
            }
        }

        public string Status => IsBoarding ? "Going on board" : Aboard ? "On board" : Task switch
        {
            VillagerTask.Idle => Bound ? OnTop ? "On the wall" : "Climbing the wall" : IsHunter && !guards ? "Looking for game" : "Idle", VillagerTask.Moving => "Walking", VillagerTask.Building => site ? $"{(site.Complete ? "Repairing" : "Building")}: {site.Title}" : "Building", VillagerTask.Hunting => prey ? $"Hunting a {prey.Title.ToLowerInvariant()}" : "Hunting", VillagerTask.Fighting => "Fighting", VillagerTask.Fleeing => "Running for safety", VillagerTask.Dousing => BucketStatus, VillagerTask.Praying => IsPraying ? "Praying" : "On the way to pray", VillagerTask.Leaving => "Has had enough and is leaving", VillagerTask.Planting => pit != null ? "Planting a tree" : "Waiting for the trees to grow",
            _ => step == Step.ToStore ? $"Carrying {Mathf.RoundToInt(Carrying)} {Balance.NameOf(CarryKind, Owner.Civ)}" : step == Step.ToNode ? "Walking to work" : node ? node.Makes && !Owner.Supplies(kind) ? $"Waiting: not enough {(kind == ResourceKind.Bread ? "food" : "water")} in store" : node.Verb : "Working"
        };
    }
}
