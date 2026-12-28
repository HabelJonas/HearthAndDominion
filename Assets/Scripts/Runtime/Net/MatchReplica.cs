using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// The match of a host as a friend sees it. It never works out any rules itself. It plays what the host tells about a tenth of a second late,
    /// so that everybody walks smoothly from one report to the next although the network is never perfectly even.
    /// </summary>
    public sealed class MatchReplica
    {
        sealed class Frame { public float Clock; public bool Paused; public Wire Data; public int Moves; }
        struct Leg { public Unit Who; public Vector3 From, To; public float Turn, Swing; }
        const float Least = .11f, MostLate = .7f; readonly Queue<Frame> frames = new(); readonly List<Leg> legs = new(); readonly Action<Wire> send; Game game; float time, shown, target = Least, calm, newest; bool waiting, halted; Frame next;
        /// <summary>Something did not fit together. The host is asked for the whole match again.</summary>
        public string Trouble { get; private set; }
        /// <summary>How far behind the host this picture is, in seconds, and how often the reports ran out.</summary>
        public float Late => newest - time; public int Gaps { get; private set; } public int Played { get; private set; }
        /// <summary>Where this person was looking before the match was sent again.</summary>
        public Func<Game, Outlook> Memory;

        /// <summary>Which match of the host this is. Orders for an older one do not count.</summary>
        public readonly int Number;
        public MatchReplica(Action<Wire> send, int number = 0) { this.send = send; Number = number; }
        /// <summary>Called when the match of the host stands here as well.</summary>
        internal Outlook Begin(Game g) { game = g; time = shown = g.Clock; newest = Mathf.Max(newest, time); waiting = true; return Memory?.Invoke(g); }
        internal void Send(Wire order) => send(order);

        /// <summary>A report of the host, without its first letter. May come while the match is still being built.</summary>
        public void Receive(Wire r) { var f = new Frame { Clock = r.Real(), Paused = r.Bool(), Data = r }; newest = f.Clock; halted = f.Paused; frames.Enqueue(f); }

        /// <summary>Goes on by this much real time.</summary>
        internal void Step(float dt)
        {
            if (Trouble != null) return; dt = Mathf.Min(dt, .25f); float late = newest - time; if (waiting && (late >= target || halted)) waiting = false;
            if (late > 1.5f) time = newest - target; else if (!waiting) { time += dt * (halted ? 1 : 1 + Mathf.Clamp((late - target) * .8f, -.12f, .3f)); if (time >= newest) { time = newest; if (!halted) { waiting = true; Gaps++; target = Mathf.Min(MostLate, target + .035f); calm = 0; } } else if ((calm += dt) > 12 && target > Least) { target = Mathf.Max(Least, target - .01f); calm = 11; } }
            try { while (Next() && next.Clock <= time) { Apply(next); next = null; } Glide(); } catch (Exception e) when (e is not OutOfMemoryException) { Trouble = e.Message; Debug.LogWarning("The shared match does not fit: " + e); return; }
            game.Follow(time, ships);
        }
        /// <summary>Plays everything there is right now, for tests.</summary>
        internal void PlayAll() { while (Next()) { time = Mathf.Max(time, next.Clock); Apply(next); next = null; game.Follow(time, ships); } }
        bool Next() { if (next != null) return true; if (frames.Count == 0) return false; next = frames.Dequeue(); Look(); return true; }

        // ---------- moving ----------
        readonly Dictionary<Ship, (float pull, float swing)> ships = new();
        /// <summary>Finds the list of moves in the next report, behind the events, so that everybody can set out already.</summary>
        void Look()
        {
            legs.Clear(); ships.Clear(); var r = next.Data; int start = r.At; SkipEvents(r); next.Moves = r.At; float span = Mathf.Max(.02f, next.Clock - shown); for (int n = r.Number(100000, "moves"); n > 0; n--)
            {
                var (u, to, turn) = Move(r); if (!u || u.Aboard) continue; var from = u.transform.position; float now = u.transform.eulerAngles.y, swing = Mathf.DeltaAngle(now, turn); if (Game.Flat(from, to) > 12) continue; legs.Add(new Leg { Who = u, From = from, To = to, Turn = now, Swing = swing }); if (u is Ship s) ships[s] = (Game.Flat(from, to) / span, Mathf.Clamp(swing / span, -90, 90));
            }
            r.At = start;
        }
        (Unit, Vector3, float) Move(Wire r) { var u = r.Who<Unit>(game); var at = r.Spot(); return (u, at, r.Short() * (360 / 65536f)); }
        void Glide()
        {
            if (next == null || legs.Count == 0) return; float k = Mathf.InverseLerp(shown, next.Clock, time); foreach (var l in legs) if (l.Who.Here()) l.Who.Stand(Vector3.Lerp(l.From, l.To, k), l.Turn + l.Swing * k);
        }

        // ---------- one report ----------
        /// <summary>Whoever came to a place that was still taken, because the one who leaves it is only told later in the same report.</summary>
        internal readonly List<Villager> Standing = new();
        void Apply(Frame f)
        {
            var r = f.Data; shown = f.Clock; Played++; game.At(f.Clock); while (Event(r, true)) { } int moves = r.At; for (int n = r.Number(100000, "moves"); n > 0; n--) Move(r);
            for (int n = r.Number(100000, "states"); n > 0; n--) { var e = r.Who<Entity>(game); int size = r.Number(4096, "state"), end = r.At + size; if (size > r.Left) throw new InvalidDataException("state too short"); if (e) { e.Read(r); if (r.At != end) throw new InvalidDataException($"{e.GetType().Name} has the wrong length"); } r.At = end; } foreach (var v in Standing) if (v) v.Sit(); Standing.Clear();
            int rest = r.At; r.At = moves; for (int n = r.Number(100000, "moves"); n > 0; n--) { var (u, at, turn) = Move(r); if (u.Here()) u.Stand(at, turn); } r.At = rest;
            for (int n = r.Number(100000, "sources"); n > 0; n--) { var s = game.FindSource(r.Number(int.MaxValue, "source")); float much = r.Number(int.MaxValue, "amount") / 2f; if (s) s.Told(much); }
            foreach (var p in game.Players) if (r.Bool()) p.Read(r); for (int n = r.Number(game.Relics.Count, "relics"); n > 0; n--) game.Relics[r.Number(game.Relics.Count - 1, "relic")].Read(r, game);
            if (r.Bool() && r.Int() is var sum && sum != game.Sum()) throw new InvalidDataException($"other people or things than at the host: {game.Census()}"); if (r.Left > 0) throw new InvalidDataException("something is left over");
        }
        void SkipEvents(Wire r) { while (Event(r, false)) { } }

        /// <summary>Reads one event, and lets it happen when it is time. False at the end of the list.</summary>
        bool Event(Wire r, bool now)
        {
            var what = r.Pick<Told>(); var g = game; int Id() => r.Number(int.MaxValue, "id"); Player Side() { int i = r.Byte(); return i < g.Players.Count ? g.Players[i] : throw new InvalidDataException("no such people"); } switch (what)
            {
                case Told.Nothing: return false;
                case Told.Unit: { int id = Id(); var side = Side(); var kind = r.Pick<UnitKind>(); int look = r.Byte(); var at = r.Spot(); if (now) g.Enter(id, side, kind, Civilization.All[look % Civilization.All.Length], at); break; }
                case Told.Beast: { int id = Id(), herd = Id(); var at = r.Spot(); if (now) g.Enter(id, g.Herds[herd], at); break; }
                case Told.House: { int id = Id(); var side = Side(); var kind = r.Pick<BuildingKind>(); var at = r.Vector(); float turn = r.Real(), level = r.Real(); if (now) g.Enter(id, side, kind, at, turn, level); break; }
                case Told.Source: { int id = Id(); string model = r.Text(40); var kind = r.Pick<ResourceKind>(); var at = r.Vector(); float much = r.Real(), growth = r.Real(); if (now) g.Enter(id, new NodeSpawn(model, kind, at, much), growth); break; }
                case Told.Decor: { var d = new DecorSpawn(r.Text(40), r.Vector(), r.Real(), r.Real()); if (now) g.AddDecor(d); break; }
                case Told.Crate: { int id = Id(); var kind = r.Pick<ResourceKind>(); int much = Id(); var at = r.Spot(); if (now) g.Enter(id, kind, much, at); break; }
                case Told.CrateLeft: { int id = Id(), much = Id(); if (now) g.Flotsam.Find(f => f.Id == id)?.Told(much); break; }
                case Told.Used: { int id = Id(); if (now && g.FindSource(id) is { } n) n.Remove(); break; }
                case Told.Dead: { var e = r.Who<Entity>(g); int meat = Id(); if (now) g.Leave(e, meat); break; }
                case Told.Gone: { var u = r.Who<Unit>(g); if (now) g.Leave(u); break; }
                case Told.Won: { var u = r.Who<Unit>(g); var side = Side(); if (now) g.Leave(u, side); break; }
                case Told.Blow: { var from = r.Who<Unit>(g); var t = r.Who<Entity>(g); int f = r.Byte(); if (now) g.Seen(from, t, (f & 1) != 0, (f & 2) != 0); break; }
                case Told.Shot: { var by = r.Who<Entity>(g); var t = r.Who<Entity>(g); var from = r.Vector(); string model = r.Text(20); float wait = r.Byte() / 100f; if (now && by && t.Here()) g.Shoot(by, from, t, 0, model, wait); break; }
                case Told.Toss: { var ship = r.Who<Ship>(g); var to = r.Vector(); var kind = r.Pick<ResourceKind>(); if (now && ship && ship.Shown) g.Effects.Toss(ship.transform.position + Vector3.up * 3, to + Vector3.up * .5f, Ship.Crate(kind)); break; }
                case Told.Blessing: { var side = Side(); var kind = r.Pick<Blessing>(); var at = r.Spot(); if (now) g.Seen(side, kind, at); break; }
                case Told.Till: { var farm = r.Who<Building>(g); int plant = Id(), f = r.Byte(); if (now && farm && farm.Field) farm.Field.Told(plant, (f & 1) != 0, (f & 2) != 0); break; }
                case Told.Say: { string text = r.Text(400); if (now) g.Heard(text); break; }
                case Told.Popup: { var at = r.Vector(); string text = r.Text(60); var kind = r.Pick<ResourceKind>(); bool gain = r.Bool(); if (now) g.Heard(at, text, kind, gain); break; }
                case Told.Alarm: { var at = r.Spot(); string text = r.Text(200); var peril = r.Pick<Peril>(); if (now) g.Heard(at, text, peril); break; }
                case Told.Razed: { var b = r.Who<Building>(g); if (now) g.Raze(b); break; }
                case Told.Ended: { var side = Side(); if (now) g.Finish(side); break; }
            }
            return true;
        }
    }

    /// <summary>The doors through which the host and a friend's computer look into the match.</summary>
    public sealed partial class Game
    {
        /// <summary>Set while a friend plays along: tells their computer what happens here.</summary>
        [Unsaved] public MatchEcho Echo;
        /// <summary>Set on the computer of a friend: this match only shows what the host tells.</summary>
        [Unsaved] public MatchReplica Replica; public bool IsReplica => Replica != null;

        internal void At(float clock) => Clock = Mathf.Max(Clock, clock);
        /// <summary>What needs no rules goes on by itself: growing, flying arrows, worn paths and the fog.</summary>
        internal void Follow(float clock, Dictionary<Ship, (float pull, float swing)> ships)
        {
            float dt = Mathf.Max(0, clock - followed); followed = clock; if (dt > 1) dt = 1; Clock = Mathf.Max(Clock, clock); Turn(); Record(); if (dt > 0) { GrowTrees(dt); TickShots(dt); }
            foreach (var p in Players) { p.Follow(dt); foreach (var e in p.Entities) if (e is Ship s) { (s.Pull, s.Swing) = ships.TryGetValue(s, out var way) ? way : default; s.Follow(dt); } else if (e is Unit u) u.Follow(dt); else if (e is Building { Complete: true } b && b.Field) b.TickField(dt); }
            foreach (var r in Relics) if (r.Carrier) r.transform.position = r.Carrier.transform.position; if ((fogTimer += dt) > .2f) { fogTimer = 0; UpdateFog(); }
        }
        [Unsaved] float followed;

        internal void Enter(int id, Player side, UnitKind kind, Civilization look, Vector3 at) { if (Find(id)) return; lastId = id - 1; SpawnUnit(side, kind, kind is UnitKind.Transport or UnitKind.Warship or UnitKind.Hearthbearer ? at : OnFloor(at), look[kind]).UpdateSeen(side == Human || Fog.IsVisible(at)); }
        internal void Enter(int id, Herd herd, Vector3 at) { if (Find(id)) return; lastId = id - 1; var a = Animal.Revive(this, herd.Kind, Map.OnGround(at)); a.Join(herd); herd.Members.Add(a); a.UpdateSeen(Fog.IsVisible(at)); }
        internal void Enter(int id, Player side, BuildingKind kind, Vector3 at, float turn, float level) { if (Find(id)) return; lastId = id - 1; var b = Balance.Buildings[kind].Part != WallPart.None ? RaiseWall(side, kind, at, Quaternion.Euler(0, turn, 0), level) : Construct(side, kind, at, Quaternion.Euler(0, turn, 0), level); if (kind == BuildingKind.Hearth) side.Hearth = b; if (side != Human) b.UpdateSeen(Fog.IsVisible(at)); }
        internal void Enter(int id, NodeSpawn spawn, float growth) { if (FindSource(id)) return; lastThing = id - 1; AddNode(spawn, growth).SetShown(Fog.IsExplored(spawn.Position)); }
        internal void Enter(int id, ResourceKind kind, int amount, Vector3 at) { if (Flotsam.Exists(f => f.Id == id)) return; lastThing = id - 1; AddFlotsam(at, kind, amount); }
        internal void Leave(Entity e, int meat) { if (!e) return; if (meat > 0) lastThing = meat - 1; Lay(e); if (e is Building) e.Owner.Recount(); }
        internal void Leave(Unit u) => Vanish(u);
        internal void Leave(Unit u, Player to) { if (u) Join(u, to); }
        internal void Seen(Unit from, Entity t, bool wide, bool charge) { if (from && t) ShowBlow(from, t, wide, charge); }
        internal void Seen(Player p, Blessing kind, Vector3 at) { var b = Balance.Blessings[kind]; if (b.Perks.Length > 0) p.Bless(b.Perks, b.Seconds); ShowBlessing(p, kind, Map.OnGround(at)); }
        internal void Heard(string text) => Message?.Invoke(text);
        internal void Heard(Vector3 at, string text, ResourceKind kind, bool gain) => PopupShown?.Invoke(at, text, kind, gain);
        internal void Heard(Vector3 at, string text, Peril peril) => ShowAlarm(Human, Map.OnGround(at), text, peril);
        internal void Finish(Player winner) { if (Winner != null) return; Winner = winner; Ended?.Invoke(); }
        internal void Risen(Player p) => AgeUp?.Invoke(p);

        /// <summary>One number for who and what is there. Both sides compare it now and then.</summary>
        internal int Sum() { int n = 17; unchecked { foreach (var p in Sides) foreach (var e in p.Entities) n += (e.Id * 31 + p.Index + 1) * 7919; foreach (var s in Nodes) if (!s.Owner) n += s.Id * 104729; foreach (var f in Flotsam) n += f.Id * 1299709; } return n; }
        internal string Census() => $"{string.Join(", ", Players.ConvertAll(p => p.Entities.Count))} and {Wild.Entities.Count} living, {Nodes.Count} sources, {Flotsam.Count} crates";
    }
}
