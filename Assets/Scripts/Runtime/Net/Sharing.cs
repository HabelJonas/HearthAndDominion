using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Places, people and things in a message. Reading checks everything, so a broken message can do no harm.</summary>
    static class Shared
    {
        static float Fine => 65535 / IslandMap.Size;
        public static int Grid(float v) => Mathf.Clamp(Mathf.RoundToInt((v + IslandMap.Half) * Fine), 0, 65535);
        public static float Place(int v) => v / Fine - IslandMap.Half;
        /// <summary>A place on the map, about two centimetres exact. The height is not part of it.</summary>
        public static void Spot(this Wire w, Vector3 p) { w.Short(Grid(p.x)); w.Short(Grid(p.z)); }
        public static Vector3 Spot(this Wire r) { float x = Place(r.Short()); return new Vector3(x, 0, Place(r.Short())); }
        public static void Vector(this Wire w, Vector3 p) { w.Float(p.x); w.Float(p.y); w.Float(p.z); }
        public static float Real(this Wire r) { float v = r.Float(); return float.IsNaN(v) || float.IsInfinity(v) || Mathf.Abs(v) > 1e7f ? throw new InvalidDataException("bad number") : v; }
        public static Vector3 Vector(this Wire r) { float x = r.Real(), y = r.Real(); return new Vector3(x, y, r.Real()); }
        public static void Who(this Wire w, Entity e) => w.Number(e ? e.Id : 0);
        public static T Who<T>(this Wire r, Game g) where T : Entity { int id = r.Number(int.MaxValue, "id"); return id == 0 ? null : g.Find(id) as T; }
        /// <summary>One that was used up a moment ago is not there any more, even though the engine only clears it away after the picture.</summary>
        public static void Source(this Wire w, ResourceNode n) => w.Number(!n || !n.Owner && n.Amount <= 0 ? 0 : n.Owner ? n.Owner.Id << 1 | 1 : n.Id << 1);
        public static ResourceNode Source(this Wire r, Game g) { int n = r.Number(int.MaxValue, "source"); return n == 0 ? null : (n & 1) == 0 ? g.FindSource(n >> 1) : g.Find(n >> 1) is Building b && b.Source ? b.Source : null; }
        public static T Pick<T>(this Wire r) where T : struct, Enum { int v = r.Byte(); return Count<T>.Most > v ? (T)Enum.ToObject(typeof(T), v) : throw new InvalidDataException(typeof(T).Name); }
        static class Count<T> { public static readonly int Most = Enum.GetValues(typeof(T)).Length; }
        /// <summary>Words that somebody else has written: no commands for the text display, and not too long.</summary>
        public static string Plain(string text, int most) { var s = new System.Text.StringBuilder(); foreach (char c in text ?? "") if (c >= ' ' && c < 0x100 && c is not ('<' or '>' or '\\' or '\x7f')) s.Append(c); return s.Length > most ? s.ToString(0, most).Trim() : s.ToString().Trim(); }
    }

    // What a friend's computer needs to know about everything in the world. Write runs on the host, Read on the other side, and both must keep the same order.

    public abstract partial class Entity
    {
        internal MatchEcho Told => Game.Echo;
        internal virtual void Write(Wire w, Player viewer) { w.Short(Alive ? Mathf.Clamp(Mathf.CeilToInt(Life * 65000 - .02f), 1, 65000) : 0); w.Float(HurtAt); }
        internal virtual void Read(Wire r) { Life = Mathf.Min(1, r.Short() / 65000f); HurtAt = r.Float(); }
    }

    public abstract partial class Unit
    {
        const int MostErrands = 30;
        internal override void Write(Wire w, Player viewer)
        {
            base.Write(w, viewer); w.Float(this is Monk ? 0 : struckAt); w.Number(blows); w.Who(Aboard); w.Who(boarding); w.Bool(IsMoving); if (IsMoving) w.Spot(Destination); w.Byte((int)rung | (bound ? 8 : 0) | (Dousing ? 16 : 0)); if (rung != Rung.Ground || bound) { w.Who(Wall); w.Who(bound); w.Byte(place); w.Who(bridge); } if (Dousing) { w.Who(fire); w.Who(spring); w.Byte((int)relay | (full ? 4 : 0) | (stored ? 8 : 0) | (summoned ? 16 : 0)); }
            int n = Owner == viewer ? Mathf.Min(Errands.Count, MostErrands) : 0; w.Number(n); for (int i = 0; i < n; i++) Errands[i].Write(w);
        }
        internal override void Read(Wire r)
        {
            base.Read(r); struckAt = r.Float(); blows = r.Number(int.MaxValue, "blows"); var ship = r.Who<Ship>(Game); var ahead = r.Who<Ship>(Game); path.Clear(); next = 0; if (r.Bool()) path.Add(r.Spot()); int f = r.Byte(); var was = rung; rung = (Rung)Mathf.Min(f & 7, (int)Rung.Over); Building on = null, to = null; if (rung != Rung.Ground || (f & 8) != 0) { on = r.Who<Building>(Game); to = r.Who<Building>(Game); place = r.Byte(); bridge = r.Who<Soldier>(Game); } else bridge = null; Building burns = null; if ((f & 16) != 0) { burns = r.Who<Building>(Game); spring = r.Who<Building>(Game); int b = r.Byte(); relay = (Relay)(b & 3); full = (b & 4) != 0; stored = (b & 8) != 0; summoned = (b & 16) != 0; } if (burns != fire) { if (fire) fire.Helpers.Remove(this); fire = burns; if (burns) burns.Helpers.Add(this); } if (!burns) fire = null; Wall = on; if (bound != to) { if (bound) bound.Release(this); bound = to; } if (bound) bound.Expect(this); if (rung == Rung.Top && was != Rung.Top && Wall) { var p = transform.position; p.y = Wall.Top; transform.position = p; }
            if (ship != Aboard) { if (Aboard) { Aboard.Passengers.Remove(this); Aboard = null; transform.SetParent(Game.transform, true); transform.localScale = Vector3.one; } if (ship) ship.TakeAboard(this); }
            boarding = ahead; Errands.Clear(); for (int n = r.Number(MostErrands, "orders"); n > 0; n--) Errands.Add(Errand.Read(r, Game));
        }
        /// <summary>Puts this unit where the host says it is.</summary>
        internal void Stand(Vector3 at, float turn) { if (Aboard) return; transform.SetPositionAndRotation(Place(at), Quaternion.Euler(0, turn, 0)); }
        internal virtual void Follow(float dt) { }
    }

    public sealed partial class Errand
    {
        internal void Write(Wire w) { w.Byte((int)Deed); w.Spot(At); w.Text(Text); w.Who(Who); w.Source(Node); w.Byte((int)Kind); w.Number(Relic ? Game.Current.Relics.IndexOf(Relic) + 1 : 0); w.Bool(Fight); w.Byte(Pace is { } p ? Mathf.Clamp(Mathf.RoundToInt(p * 10), 1, 255) : 0); }
        internal static Errand Read(Wire r, Game g)
        {
            var e = new Errand { Deed = r.Pick<Deed>(), At = r.Spot(), Text = Shared.Plain(r.Text(80), 60), Who = r.Who<Entity>(g), Node = r.Source(g), Kind = r.Pick<ResourceKind>() }; e.At = g.Map.OnGround(e.At); if (e.At.y < 0) e.At.y = 0;
            int relic = r.Number(g.Relics.Count, "relic"); if (relic > 0) e.Relic = g.Relics[relic - 1]; e.Fight = r.Bool(); int pace = r.Byte(); if (pace > 0) e.Pace = pace / 10f; return e;
        }
    }

    public sealed partial class Villager
    {
        internal override void Write(Wire w, Player viewer)
        {
            base.Write(w, viewer); w.Byte((int)Task); w.Byte((int)step | (swinging ? 8 : 0) | (mows ? 16 : 0) | (guards ? 32 : 0) | (pit != null ? 64 : 0)); w.Who(grove); w.Byte((int)kind); w.Source(node); w.Who(site); w.Number(Mathf.CeilToInt(Carrying)); w.Byte((int)CarryKind); w.Who(prey); w.Who(foe); w.Spot(WorkPoint); if (Task == VillagerTask.Praying) w.Who(church);
        }
        internal override void Read(Wire r)
        {
            base.Read(r); Task = r.Pick<VillagerTask>(); int f = r.Byte(); step = (Step)(f & 3); swinging = (f & 8) != 0; mows = (f & 16) != 0; guards = (f & 32) != 0; bool digs = (f & 64) != 0; grove = r.Who<Building>(Game); kind = r.Pick<ResourceKind>();
            var n = r.Source(Game); if (n != node) { if (node) node.Leave(this); node = n; if (n && !n.Seat(this)) Game.Replica?.Standing.Add(this); } var b = r.Who<Building>(Game); if (b != site) { if (site) site.LeaveSite(this); site = b; if (b) b.Expect(this); }
            Carrying = r.Number(1000, "load"); CarryKind = r.Pick<ResourceKind>(); prey = r.Who<Animal>(Game); foe = r.Who<Entity>(Game); WorkPoint = r.Spot(); pit = digs ? WorkPoint : null; var t = Task == VillagerTask.Praying ? r.Who<Building>(Game) : null; if (church && church != t) church.StopPraying(this); church = t; if (t) t.Kneel(this);
        }
        internal void Sit() { if (node) node.Seat(this); }
        internal override void Follow(float dt) { if (IsMoving && Task != VillagerTask.Idle && !Aboard) Game.World.Paths.Tread(transform.position, dt * .13f); }
    }

    public abstract partial class Fighter
    {
        internal override void Write(Wire w, Player viewer) { base.Write(w, viewer); w.Byte((int)order | (Holds ? 8 : 0)); w.Who(foe); w.Who(breach); }
        internal override void Read(Wire r) { base.Read(r); int f = r.Byte(); order = (Order)Mathf.Min(f & 7, (int)Order.Douse); Holds = (f & 8) != 0; foe = r.Who<Entity>(Game); breach = r.Who<Building>(Game); }
    }
    public sealed partial class Soldier
    {
        internal override void Write(Wire w, Player viewer) { base.Write(w, viewer); w.Byte(neighbours); if (Info.Docks) { w.Who(Docked); w.Who(berth); w.Bool(Lowers); } }
        internal override void Read(Wire r) { base.Read(r); neighbours = r.Byte(); if (Info.Docks) { Docked = r.Who<Building>(Game); berth = r.Who<Building>(Game); lowered = r.Bool() ? 1 : 0; } }
    }

    public sealed partial class Monk
    {
        [Unsaved] bool acts;
        internal override void Write(Wire w, Player viewer) { base.Write(w, viewer); w.Byte((int)task | (Game.Clock - struckAt < .25f ? 16 : 0)); w.Who(sinner); w.Who(temple); w.Who(patient); w.Byte(Mathf.CeilToInt(rest)); w.Byte(Mathf.RoundToInt(Conversion * 200)); }
        internal override void Read(Wire r)
        {
            base.Read(r); int f = r.Byte(); task = (Task)Mathf.Min(f & 15, (int)Task.Carry); acts = (f & 16) != 0; sinner = r.Who<Unit>(Game); var t = r.Who<Building>(Game); if (temple && temple != t) temple.StopPraying(this); temple = t; if (t) if (task == Task.Pray) t.Kneel(this); else t.StopPraying(this);
            patient = r.Who<Unit>(Game); rest = r.Byte(); Conversion = r.Byte() / 200f;
        }
        internal void Bear(Relic r) => Carrying = r;
        internal override void Follow(float dt)
        {
            effect -= dt; if (acts) struckAt = Game.Clock; if (IsPraying) Glow(transform.position, .9f, new Color(1, .9f, .5f)); else if (acts && task == Task.Convert && sinner.Here()) Glow(sinner.transform.position, .3f, new Color(1, .85f, .3f)); else if (acts && patient.Here()) Glow(patient.transform.position, .5f, new Color(.6f, 1, .6f));
        }
    }

    public sealed partial class Relic
    {
        internal void Write(Wire w) { w.Who(Carrier); w.Who(Home); w.Spot(Carrier ? default : transform.position); }
        internal void Read(Wire r, Game g)
        {
            var m = r.Who<Monk>(g); var b = r.Who<Building>(g); var at = r.Spot(); if (Carrier && Carrier != m) Carrier.Bear(null); if (Home && Home != b) Home.Relics.Remove(this); Carrier = m; if (m) m.Bear(this);
            if (b && b != Home) { b.Relics.Add(this); Rest(b); } Home = b; if (!m && !b) transform.position = g.OnFloor(at);
        }
    }

    public sealed partial class Animal
    {
        internal override void Write(Wire w, Player viewer) { base.Write(w, viewer); w.Bool(fear > 0); w.Who(foe); }
        internal override void Read(Wire r) { base.Read(r); fear = r.Bool() ? 1 : 0; foe = r.Who<Unit>(Game); }
    }

    public sealed partial class Ship
    {
        internal override void Write(Wire w, Player viewer)
        {
            bool shares = ReferenceEquals(Hold, Owner.Stock); base.Write(w, viewer); w.Byte((IsFounding ? 1 : 0) | (IsLanding ? 2 : 0) | (bringing ? 4 : 0) | (unloading ? 8 : 0) | (shares ? 16 : 0)); w.Who(harbour); if (!shares) foreach (var k in Balance.Gathered) w.Number(Mathf.CeilToInt(Hold[k] * 4));
        }
        internal override void Read(Wire r)
        {
            base.Read(r); int f = r.Byte(); pending = (f & 1) != 0 ? new HearthSite() : null; landing = (f & 2) != 0 ? Vector3.zero : null; bringing = (f & 4) != 0; unloading = (f & 8) != 0; harbour = r.Who<Building>(Game); if ((f & 16) != 0) { Hold = Owner.Stock; ShowCargo(); return; }
            if (ReferenceEquals(Hold, Owner.Stock)) Hold = new Stockpile(default); bool changed = false; foreach (var k in Balance.Gathered) { float much = r.Number(1 << 24, "goods") / 4f; changed |= much != Hold[k]; Hold.Set(k, much); } if (changed) ShowCargo();
        }
        [Unsaved] internal float Pull, Swing;
        /// <summary>Bow wave, oars and leaning follow from how the ship moves on the screen.</summary>
        internal override void Follow(float dt) { knots = Mathf.MoveTowards(knots, Pull, 14 * dt); helm = Mathf.MoveTowards(helm, Swing, 90 * dt); }
    }

    public sealed partial class Building
    {
        internal override void Write(Wire w, Player viewer)
        {
            base.Write(w, viewer); w.Bool(Complete); w.Short(Mathf.RoundToInt(Progress * 1000)); if (!Complete) return; w.Byte(Fire); w.Float(BuiltAt); w.Byte(Making is { } u ? (int)u + 1 : 0); w.Byte(Mathf.RoundToInt(MakeProgress * 200)); w.Byte(Mathf.RoundToInt(TrainProgress * 200)); w.Number(Queue.Count); foreach (var k in Queue) w.Byte((int)k);
            bool own = Owner == viewer; w.Source(own ? RallyNode : null); w.Who(own ? RallyTo : null); w.Bool(own && RallyPoint != null); if (own && RallyPoint is { } p) w.Spot(p);
        }
        internal override void Read(Wire r)
        {
            float before = Life; base.Read(r); bool done = r.Bool(); float part = Mathf.Min(1, r.Short() / 1000f); if (part != Progress) { Progress = part; ShowProgress(); }
            int now = done ? r.Byte() : 0; if (done) { BuiltAt = r.Float(); int make = r.Byte(); if (make > Balance.Upgrades.Count) throw new InvalidDataException("improvement"); Making = make == 0 ? null : (Upgrade)(make - 1); MakeProgress = r.Byte() / 200f; TrainProgress = r.Byte() / 200f; Queue.Clear(); for (int n = r.Number(Balance.MaxQueue, "queue"); n > 0; n--) Queue.Add(r.Pick<UnitKind>()); RallyNode = r.Source(Game); RallyTo = r.Who<Building>(Game); RallyPoint = r.Bool() ? Game.Map.OnGround(r.Spot()) : null; }
            if (done && !Complete) { Complete = true; if (Shown) Game.Effects.Dust(transform.position, Foot.X, IsWall ? 7 : 14, 1.8f); Furnish(); Smoke(); ShowBanner(); Owner.Recount(); } if (Fire > 0 || now > 0) charred += Mathf.Max(0, before - Life); if (now != Fire) { Fire = now; ShowFire(); }
        }
        internal void Expect(Villager v) => builders[v] = -1;
    }

    public sealed partial class Field
    {
        internal void Told(int i, bool cut, bool sheaf) { if (i < 0 || i >= plants.Length) return; ref var p = ref plants[i]; p.Cut = cut; p.Sheaf = sheaf; p.Grown = cut ? 0 : .04f; redraw = 0; }
    }

    public sealed partial class ResourceNode
    {
        /// <summary>What the friend's computer knows of this source.</summary>
        [Unsaved] internal int Sent;
        internal int Rounded => Mathf.CeilToInt(Amount * 2);
        internal bool Seat(Villager v) { if (Array.IndexOf(workers, v) >= 0) return true; int i = Array.FindIndex(workers, w => !w); if (i >= 0) workers[i] = v; return i >= 0; }
        internal void Told(float amount)
        {
            if (Endless) return; Amount = amount; if (IsTree && !felled && shown && Amount < full * FallsAt) { Vector3 at = default; int n = 0; foreach (var w in workers) if (w) { at += w.transform.position; n++; } Topple(n > 0 ? at / n : transform.position + Vector3.back); } Resize();
        }
    }

    public sealed partial class Flotsam { internal void Told(int amount) { Amount = amount; if (amount <= 0) Vanish(); } }

    public sealed partial class Player
    {
        internal void Write(Wire w)
        {
            foreach (var k in Balance.Resources) w.Number(Mathf.RoundToInt(Stock[k] * 10)); w.Byte((int)Age); w.Byte((Hungry ? 1 : 0) | (Thirsty ? 2 : 0) | (Founded ? 4 : 0) | (Defeated ? 8 : 0) | (Cold ? 16 : 0)); w.Number(Defeats); w.Number(Losses); w.Number(Blessings); w.Number(Pleas); foreach (float p in prices) w.Short(Mathf.RoundToInt(p * 1000)); w.Byte(Mathf.CeilToInt(NextMeal)); w.Byte(Mathf.RoundToInt(Grace * 80)); w.Byte(Patrons); w.Who(Hearth); w.Who(Ship); w.Number(Upgrades.Count); foreach (var u in Upgrades) w.Byte((int)u); if (!Cares) return; foreach (var k in Balance.Goods) { w.Number(Mathf.RoundToInt(Stock[k] * 10)); w.Byte(Mathf.RoundToInt(Served(k) * 200)); } w.Byte(Mathf.RoundToInt(Spirits * 2.5f)); w.Byte(Mathf.RoundToInt(Grief * 20));
        }
        internal void Read(Wire r)
        {
            foreach (var k in Balance.Resources) Stock.Set(k, r.Number(int.MaxValue, "stock") / 10f); var age = r.Pick<Age>(); int f = r.Byte(); Hungry = (f & 1) != 0; Thirsty = (f & 2) != 0; Founded = (f & 4) != 0; Defeated = (f & 8) != 0; Cold = (f & 16) != 0; Defeats = r.Number(int.MaxValue, "defeats"); Losses = r.Number(int.MaxValue, "losses"); Blessings = r.Number(int.MaxValue, "blessings"); Pleas = r.Number(int.MaxValue, "pleas");
            for (int i = 0; i < prices.Length; i++) prices[i] = r.Short() / 1000f; float meal = r.Byte(); if (Mathf.Abs(NextMeal - meal) > 1.3f) NextMeal = meal; Told(Mathf.Min(Balance.Patrons, r.Byte() / 80f), Mathf.Min(Balance.Patrons, r.Byte())); Hearth = r.Who<Building>(game); Ship = r.Who<Ship>(game); for (int n = r.Number(Balance.Upgrades.Count, "improvements"); n > 0; n--) { var u = r.Pick<Upgrade>(); if (!Upgrades.Contains(u)) Learn(u); }
            if (age != Age) { Age = age; Recount(); foreach (var b in Buildings) b.ShowAge(); game.Risen(this); }
            if (!Cares) return; float Part() => Mathf.Min(1, r.Byte() / 200f); var got = new float[3]; foreach (var k in Balance.Goods) { Stock.Set(k, r.Number(int.MaxValue, "goods") / 10f); got[k - ResourceKind.Bread] = Part(); } float mood = Mathf.Min(100, r.Byte() / 2.5f), grief = Mathf.Min(Balance.MostGrief, r.Byte() / 20f); Told(mood, grief, got[0], got[1], got[2]);
        }
        internal void Follow(float dt) { if (People > 0) NextMeal = Mathf.Max(0, NextMeal - dt); if (blessings.RemoveAll(b => b.until < game.Clock) > 0) Recount(); }
    }
}
