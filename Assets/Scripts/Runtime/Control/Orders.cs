using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// Everything a person can tell their people. Alone, or as the host of a shared match, it happens at once. The computer of a friend sends the order to the host,
    /// who checks it and carries it out; a moment later the friend sees what came of it. The answers here are then what will most likely happen.
    /// </summary>
    public sealed class Orders
    {
        enum Order : byte { Give, Stop, Hold, Approach, Unload, Found, Place, Train, Make, Cancel, Trade, Cast, Rally, Wall, Raze, Gift }
        const int Most = 200; readonly Game game; public Orders(Game game) => this.game = game;
        bool Far => game.IsReplica; Player Me => game.Human;
        Wire Start(Order what) { var w = new Wire(64); w.Byte('O'); w.Byte(game.Replica.Number & 255); w.Byte((int)what); return w; }
        void Send(Wire w) => game.Replica.Send(w);
        void Send(Order what, IEnumerable<Unit> who, System.Action<Wire> more = null) { var w = Start(what); var list = who.Take(Most).ToList(); w.Number(list.Count); foreach (var u in list) w.Who(u); more?.Invoke(w); Send(w); }

        // ---------- what the person at this screen wants ----------
        public bool Give(Unit u, Errand e, bool later) { bool obeys; if (!Far) obeys = u.Give(e, later); else { var w = Start(Order.Give); w.Who(u); e.Write(w); w.Bool(later); Send(w); obeys = Likely(u, e); } if (obeys) Sounds.Told(u, e); return obeys; }
        public void Stop(List<Unit> who) { if (Far) Send(Order.Stop, who); else Halt(who); }
        public void Hold(List<Soldier> who) { if (Far) Send(Order.Hold, who); else foreach (var f in who) { f.Forget(); f.Hold(); } }
        /// <summary>The ship comes to the shore where people want to go on board.</summary>
        public void Approach(Ship ship, Vector3 at) { if (Far) Send(Order.Approach, new[] { ship }, w => w.Spot(at)); else { ship.Forget(); ship.Approach(at); } }
        public bool Unload(Ship ship) { if (Far) { Send(Order.Unload, new[] { ship }); return ship.CanUnload(null); } ship.Forget(); return ship.Unload(); }
        public bool Found(Ship ship, HearthSite site)
        {
            if (!Far) return ship.Found(site); if (Me.Hearth || game.IsHearthNear(site.Position) || !game.Map.Nav.SameRegion(ship.transform.position, site.Anchorage)) return false; Send(Order.Found, new[] { ship }, w => w.Vector(site.Position)); return true;
        }
        /// <summary>Marks out a building and sends the builders there.</summary>
        public bool Place(BuildingKind kind, Vector3 at, Quaternion turn, bool clear, List<Villager> builders, bool later)
        {
            if (!Far) return Place(Me, kind, at, turn, clear, builders, later); Send(Order.Place, builders, w => { w.Byte((int)kind); w.Vector(at); w.Float(turn.eulerAngles.y); w.Bool(clear); w.Bool(later); }); return true;
        }
        /// <summary>Marks out a line of walls. The builders begin at different places.</summary>
        /// <param name="late">Where the line has a bend: first at 45 degrees and then straight.</param>
        public bool Wall(BuildingKind kind, Vector3 from, Vector3 to, bool late, List<Villager> builders, bool later) { if (!Far) return Wall(Me, kind, from, to, late, builders, later); Send(Order.Wall, builders, w => { w.Byte((int)kind); w.Vector(from); w.Vector(to); w.Bool(late); w.Bool(later); }); return true; }
        /// <summary>Tears down something of your own.</summary>
        public void Raze(Building b) { if (!Far) game.Demolish(b); else At(Order.Raze, b); }
        public void Train(Building b, UnitKind k) { if (!Far) b.Train(k); else At(Order.Train, b, w => w.Byte((int)k)); }
        public void Make(Building b, Upgrade u) { if (!Far) b.Make(u); else At(Order.Make, b, w => w.Byte((int)u)); }
        public void Cancel(Building b) { if (!Far) b.Cancel(); else At(Order.Cancel, b); }
        public void Rally(Building b, ResourceNode node, Vector3? at, Building to = null) { if (!Far) b.PlantFlag(node, at, to); else At(Order.Rally, b, w => { w.Source(node); w.Who(to); w.Bool(at != null); if (at is { } p) w.Spot(p); }); }
        public void Gift(Player to, ResourceKind kind) { if (!Far) { game.Gift(Me, to, kind); return; } var w = Start(Order.Gift); w.Byte(to.Index); w.Byte((int)kind); Send(w); }
        public void Trade(int deal) { if (!Far) { Me.Trade(deal); return; } var w = Start(Order.Trade); w.Byte(deal); Send(w); }
        public bool Cast(Blessing kind, Vector3? at = null)
        {
            if (!Far) return game.Cast(Me, kind, at); if (game.WhyNot(Me, kind) != null) return false; if (at is { } p && kind == Blessing.Storm && game.Map.HeightAt(p) > 0) { game.Heard("Choose a place at sea."); return false; } var w = Start(Order.Cast); w.Byte((int)kind); w.Bool(at != null); if (at is { } q) w.Spot(q); Send(w); return true;
        }
        void At(Order what, Building b, System.Action<Wire> more = null) { var w = Start(what); w.Who(b); more?.Invoke(w); Send(w); }

        static bool Likely(Unit u, Errand e) => e.Deed switch
        {
            Deed.Land => u is Ship { Passengers: { Count: > 0 } } s && s.CanLand(e.At), Deed.Unload => u is Ship c && c.CanUnload(e.Who as Building), Deed.Attack => u is not Monk || Monk.CanConvert(e.Who), Deed.Pray => e.Who is Building b && b.OpensForPrayer && (b.Praying < Balance.PrayerPlaces || b.Congregation.Contains(u) || u is Monk { Carrying: not null }), _ => true
        };

        // ---------- carrying it out ----------
        static void Halt(List<Unit> who) { foreach (var u in who) u.Forget(); foreach (var u in who) if (u is Fighter f) f.Stop(); else if (u is Villager v) v.Stop(); else if (u is Monk m) m.Stop(); }
        bool Place(Player p, BuildingKind kind, Vector3 at, Quaternion turn, bool clear, List<Villager> builders, bool later)
        {
            var b = Balance.Buildings[kind].Part is WallPart.Gate or WallPart.Tower ? game.PutGate(p, kind, at, turn, clear) : game.PlaceBuilding(p, kind, at, turn, clear); if (!b) return false; foreach (var v in builders) v.Give(new Errand { Deed = Deed.Work, Who = b, At = b.transform.position, Text = $"build {b.Title}" }, later); return true;
        }

        bool Wall(Player p, BuildingKind kind, Vector3 from, Vector3 to, bool late, List<Villager> builders, bool later)
        {
            var made = game.PlaceWall(p, kind, from, to, late); if (made.Count == 0) return false; for (int i = 0; i < builders.Count; i++) for (int k = 0, start = i * made.Count / builders.Count; k < made.Count; k++) { var b = made[(start + k) % made.Count]; builders[i].Give(new Errand { Deed = Deed.Work, Who = b, At = b.transform.position, Text = $"build {b.Title}" }, later || k > 0); } return true;
        }

        /// <summary>An order that has come from a friend's computer. Only their own people obey, and only orders that this person could have given here as well.</summary>
        public void Obey(Player p, Wire r)
        {
            var what = r.Pick<Order>(); switch (what)
            {
                case Order.Give: { var u = r.Who<Unit>(game); var e = Errand.Read(r, game); bool later = r.Bool(); if (!Mine(u) || !Fair(p, u, e) || later && u.Errands.Count >= 60) return; u.Give(e, later); break; }
                case Order.Stop: Halt(Many<Unit>()); break;
                case Order.Hold: foreach (var s in Many<Soldier>()) { s.Forget(); s.Hold(); } break;
                case Order.Approach: { var ships = Many<Ship>(); var at = r.Spot(); foreach (var s in ships) { s.Forget(); s.Approach(at); } break; }
                case Order.Unload: foreach (var s in Many<Ship>()) { s.Forget(); s.Unload(); } break;
                case Order.Found: { var ship = Many<Ship>().FirstOrDefault(); var at = r.Vector(); if (ship && (!Inside(at) || !game.Map.TryHearthSite(at, out var site) || !ship.Found(site))) game.Notify(p, "Your ship cannot reach that shore."); break; }
                case Order.Place: { var men = Many<Villager>().Where(v => !v.IsHunter).ToList(); var kind = r.Pick<BuildingKind>(); var at = r.Vector(); float turn = r.Real(); bool clear = r.Bool(), later = r.Bool(); if (!Inside(at)) return; string why = null; if (!Place(p, kind, at, Quaternion.Euler(0, turn, 0), clear && Balance.Buildings[kind].Landmark, men, later)) { game.CanPlace(p, kind, at, Quaternion.Euler(0, turn, 0), out why); game.Notify(p, (why ?? "This cannot be built there") + "."); } break; }
                case Order.Wall: { var men = Many<Villager>().Where(v => !v.IsHunter).ToList(); var kind = r.Pick<BuildingKind>(); Vector3 from = r.Vector(), to = r.Vector(); bool late = r.Bool(), later = r.Bool(); if (Inside(from) && Inside(to) && !Wall(p, kind, from, to, late, men, later)) game.Notify(p, "No wall can stand there."); break; }
                case Order.Raze: { var b = r.Who<Building>(game); if (Mine(b)) game.Demolish(b); break; }
                case Order.Train: { var b = r.Who<Building>(game); var k = r.Pick<UnitKind>(); if (Mine(b)) b.Train(k); break; }
                case Order.Make: { var b = r.Who<Building>(game); var u = r.Pick<Upgrade>(); if (Mine(b)) b.Make(u); break; }
                case Order.Cancel: { var b = r.Who<Building>(game); if (Mine(b)) b.Cancel(); break; }
                case Order.Trade: { int deal = r.Byte(); if (deal < Balance.Trades.Length) p.Trade(deal); break; }
                case Order.Gift: { int to = r.Byte(); var kind = r.Pick<ResourceKind>(); if (to < game.Players.Count) game.Gift(p, game.Players[to], kind); break; }
                case Order.Cast: { var kind = r.Pick<Blessing>(); Vector3? at = r.Bool() ? game.Map.OnGround(r.Spot()) : null; if (at is not { } q || game.Knows(p, q)) game.Cast(p, kind, at is { } o ? new Vector3(o.x, 0, o.z) : null); break; }
                case Order.Rally: { var b = r.Who<Building>(game); var n = r.Source(game); var to = r.Who<Building>(game); Vector3? at = r.Bool() ? game.Map.OnGround(r.Spot()) : null; if (Mine(b) && !(n && n.Owner && n.Owner.Owner != p) && !(to && to.Owner != p)) b.PlantFlag(n, at, to); break; }
            }
            bool Mine(Entity e) => e && e.Alive && e.Owner == p; bool Inside(Vector3 v) => Mathf.Abs(v.x) < IslandMap.Half && Mathf.Abs(v.z) < IslandMap.Half;
            List<T> Many<T>() where T : Unit { var list = new List<T>(); for (int n = r.Number(Most, "units"); n > 0; n--) if (r.Who<T>(game) is { } u && Mine(u)) list.Add(u); return list; }
        }
        static bool Fair(Player p, Unit u, Errand e) => e.Deed switch
        {
            Deed.Attack => e.Who && !e.Who.Owner.Allied(p), Deed.Heal => e.Who && e.Who.Owner.Allied(p), Deed.Work or Deed.Board or Deed.Pray or Deed.Man or Deed.Douse => e.Who && e.Who.Owner == p, Deed.Gather => !(e.Node && e.Node.Owner && e.Node.Owner.Owner != p), _ => true
        };
    }

    public sealed partial class Game
    {
        [Unsaved] Orders orders;
        /// <summary>The way from mouse and keyboard to the people.</summary>
        public Orders Orders => orders ??= new Orders(this);
    }
}
