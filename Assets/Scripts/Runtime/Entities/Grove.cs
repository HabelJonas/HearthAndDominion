using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The land of a forester: every tree that is felled there is planted again at the same place, and gaps are filled until it is a wood.</summary>
    public sealed partial class Building
    {
        /// <summary>So many trees make a full wood. Where more of them grow already, only felled ones are planted again.</summary>
        public const int FullGrove = 60;
        static readonly List<Vector3> trees = new(); static readonly List<Building> houses = new();
        /// <summary>How many trees can be felled in the area, and how many are still growing.</summary>
        public (int grown, int young) Grove() { int grown = 0, young = 0; var at = transform.position; foreach (var n in Game.Nodes) if (n.Kind == ResourceKind.Wood && Game.Flat(n.Position, at) < TreeRange && !n.Owner) if (n.Growth < 1) young++; else grown++; return (grown, young); }
        public int TreesAround { get { var (grown, young) = Grove(); return grown + young; } }
        /// <summary>The villagers who look after this wood.</summary>
        public int Tenders { get { int n = 0; foreach (var v in Owner.Villagers) if (v.Grove == this) n++; return n; } }

        /// <summary>Plants on its own as well, also when nobody works here.</summary>
        void TickForester(float dt) { if ((plantTimer += dt * Owner.Of(Stat.Planting)) < 9) return; plantTimer = 0; if (FindPit(transform.position, float.MaxValue, true, true, out var p)) Plant(p); }

        /// <summary>A place for a new tree: where one was felled, and otherwise in a gap.</summary>
        /// <param name="far">How far from there it may be.</param>
        /// <param name="stumps">False when nobody could get to the closest one.</param>
        internal bool FindPit(Vector3 near, float far, bool gaps, bool stumps, out Vector3 pit)
        {
            Survey(); pit = default; if (stumps) { float bd = far; var at = transform.position; foreach (var d in Game.Scenery) if (d.Model == "Stump" && Game.Flat(d.Position, at) < TreeRange && Game.Flat(d.Position, near) is var w && w < bd && Fits(d.Position, true)) { bd = w; pit = Game.Map.OnGround(d.Position); } if (bd < far) return true; }
            if (!gaps || trees.Count >= FullGrove) return false;
            for (int i = 0; i < 24; i++) { float a = (float)random.NextDouble() * Mathf.PI * 2, d = Mathf.Sqrt(Mathf.Lerp(64, 650, (float)random.NextDouble())); var p = Game.Map.OnGround(transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * d); if (Fits(p, false)) { pit = p; return true; } }
            return false;
        }
        /// <summary>Everything that stands around here, so that not every try looks through the whole world.</summary>
        void Survey(Villager digger = null)
        {
            var at = transform.position; trees.Clear(); houses.Clear(); foreach (var n in Game.Nodes) if (Game.Flat(n.Position, at) < TreeRange && !n.IsCarcass && !n.Owner) trees.Add(n.Position); foreach (var p in Game.Players) foreach (var b in p.Buildings) if (b.Foot.Distance(at) < TreeRange + 5) houses.Add(b);
            foreach (var v in Owner.Villagers) if (v != digger && v.Pit is { } dug) trees.Add(dug); // somebody digs there already
        }
        bool Fits(Vector3 p, bool stump)
        {
            var nav = Game.Map.Nav; if (p.y < 1.4f || !nav.IsWalkable(p) || nav.IsIce(p) || !Game.SameShore(transform.position, p) || !stump && (p.y < 1.9f || Game.Map.SlopeAt(p.x, p.z) > .6f || Game.World.Paths.IsPath(p))) return false; float apart = stump ? 1.6f : 3.4f; foreach (var t in trees) if (Game.Flat(t, p) < apart) return false; foreach (var b in houses) if (b.Foot.Distance(p) < (stump ? 2 : 4)) return false; return true;
        }
        /// <summary>Is there still room, now that the hole is dug?</summary>
        internal bool Takes(Villager digger, Vector3 p) { Survey(digger); return Fits(p, true); }
        internal void Plant(Vector3 p) => Game.AddNode(new NodeSpawn(IslandMap.TreeFor(Game.Map.IslandAt(p)?.Biome ?? Biome.Temperate, p.y, (float)random.NextDouble() * .6f - .3f, (float)random.NextDouble()), ResourceKind.Wood, p, 50), .05f);
        /// <summary>The closest tree in the area that is ready to be felled.</summary>
        internal ResourceNode RipeTree(Vector3 near, ResourceNode except) { ResourceNode best = null; float bd = float.MaxValue; var at = transform.position; foreach (var n in Game.Nodes) if (n.Kind == ResourceKind.Wood && Game.Flat(n.Position, at) < TreeRange && Game.Flat(n.Position, near) is var d && d < bd && n != except && !n.Owner && n.HasRoom && Game.CanReach(Owner, n) && Game.SameShore(n.Position, transform.position)) { bd = d; best = n; } return best; }
    }

    /// <summary>Villagers who belong to a forester: they fell only the grown trees around it, plant a new one wherever one is used up, and wait until it has grown.</summary>
    public sealed partial class Villager
    {
        const float DigTime = 4, Patience = 75; Building grove; Vector3? pit; float dig, waited;
        /// <summary>The forester this villager belongs to.</summary>
        public Building Grove => grove.Here() && grove.Owner == Owner ? grove : null;
        /// <summary>Where they plant right now, or are on the way to.</summary>
        internal Vector3? Pit => Task == VillagerTask.Planting ? pit : null;

        /// <summary>Works in the wood of this forester from now on, until there is another order.</summary>
        public bool Tend(Building b)
        {
            if (IsHunter || !b.Here() || !b.Complete || b.Kind != BuildingKind.ForesterLodge || b.Owner != Owner || !Game.SameShore(transform.position, b.transform.position)) return false; DropOrders(); if (!Game.Year.IsWinter) Plot = null; grove = b; guards = homeward = false; rounds = vain = 0; waited = 0; lastSpot = b.transform.position; TendOn(null); return true;
        }

        /// <summary>What comes next in the wood: a new tree where the last one stood, the next grown one, a gap, or a rest.</summary>
        void TendOn(ResourceNode old)
        {
            if (node) node.Leave(this); node = null; pit = null; dig = 0; swinging = false; kind = ResourceKind.Wood; Task = VillagerTask.Gathering; if (Carrying > 0 && CarryKind != kind) { Deliver(); return; }
            if (vain == 0 && grove.FindPit(transform.position, 6, false, true, out var here)) { Dig(here); return; } if (Carrying >= Capacity(kind) - .001f) { Deliver(); return; }
            var tree = grove.RipeTree(transform.position, old); if (tree && tree.Join(this)) { waited = 0; node = tree; lastSpot = tree.transform.position; WalkToNode(); return; }
            if (vain < 4 && grove.FindPit(transform.position, float.MaxValue, true, vain == 0, out var gap)) { Dig(gap); return; } if (Carrying > .5f) { Deliver(); return; }
            Task = VillagerTask.Planting; seek = 3; vain = 0; if (Game.Flat(transform.position, grove.transform.position) > Building.TreeRange * .7f) RouteTo(grove); else Halt();
        }
        void Dig(Vector3 at)
        {
            Task = VillagerTask.Planting; pit = at; WorkPoint = at; if (Game.Flat(transform.position, at) is > 1 and < 2.4f) { Halt(); return; } var from = transform.position - at; from.y = 0; if (from.sqrMagnitude < .01f) from = transform.forward; Route(at + from.normalized * 1.6f);
        }
        void TickPlanting(float dt)
        {
            if (!Grove) { LeaveGrove(); return; }
            if (Errands.Count > 0 && !swinging) { Drop(); Halt(); Task = VillagerTask.Idle; return; } // the queue goes on elsewhere
            if (pit is not { } p) { Advance(dt); if ((seek -= dt) >= 0) return; if ((waited += 3) > Patience) { Game.Notify(Owner, "A villager finds nothing to do at the Forester and looks for other trees."); LeaveGrove(); } else TendOn(null); return; }
            if (!swinging) { if (!Advance(dt)) return; if (Game.Flat(transform.position, p) > 3) { vain++; TendOn(null); return; } }
            Halt(); Face(p); swinging = true; if ((dig += dt * Owner.WorkRate * Owner.Of(Stat.Planting)) < DigTime) return; if (grove.Takes(this, p)) { vain = 0; waited = 0; grove.Plant(p); } else vain++; TendOn(null);
        }
        /// <summary>The forester is gone, or nothing grows there. There is wood elsewhere.</summary>
        void LeaveGrove() { grove = null; pit = null; swinging = false; kind = ResourceKind.Wood; Task = VillagerTask.Gathering; NextNode(); }
    }
}
