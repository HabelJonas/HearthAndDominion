using System;
using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What can happen in a match, as a friend's computer hears about it. Zero ends the list.</summary>
    enum Told : byte { Nothing, Unit, Beast, House, Source, Decor, Crate, CrateLeft, Used, Dead, Gone, Won, Blow, Shot, Toss, Blessing, Till, Say, Popup, Alarm, Ended, Razed }

    /// <summary>
    /// Runs beside the match of the host and tells a friend's computer about it, about 14 times a second: everything that happened since the last time, who moved where, and whatever has changed.
    /// The host alone works out the rules. The other side only shows what it hears here, so both can never drift apart.
    /// </summary>
    public sealed class MatchEcho
    {
        public const float Beat = 1 / 14f; const int Slices = 4, SumEvery = 70;
        sealed class Track { public byte[] Last = Array.Empty<byte>(); public int Length = -1, X = -1, Z, Turn, Seen; public bool Done; }
        readonly Game game; readonly Player viewer; readonly Action<Wire> send; readonly Wire events = new(4096), frame = new(16384), draft = new(1024), list = new(8192); readonly Dictionary<int, Track> tracks = new(); readonly List<int> old = new();
        readonly Track[] sides, relics; float wait; int number; bool still;
        /// <summary>Messages and bytes sent so far.</summary>
        public int Frames { get; private set; } public long Sent { get; private set; }

        /// <summary>Starts right after the match was saved for the friend: from here on only changes are told.</summary>
        public MatchEcho(Game game, int seat, Action<Wire> send) { this.game = game; this.send = send; viewer = game.Players[seat]; sides = new Track[game.Players.Count]; for (int i = 0; i < sides.Length; i++) sides[i] = new Track(); relics = new Track[game.Relics.Count]; for (int i = 0; i < relics.Length; i++) relics[i] = new Track(); foreach (var n in game.Nodes) n.Sent = n.Rounded; foreach (var p in game.Players) foreach (var b in p.Buildings) Of(b).Done = b.Complete; }

        // ---------- what happens ----------
        Wire On(Told what) { events.Byte((int)what); return events; }
        public void Born(Unit u)
        {
            int look = 0; if (u is Animal a) { int herd = game.Herds.IndexOf(a.Herd); if (herd < 0) return; var b = On(Told.Beast); b.Number(u.Id); b.Number(herd); b.Spot(u.transform.position); return; }
            for (int i = 0; i < Civilization.All.Length; i++) if (ReferenceEquals(Civilization.All[i][u.Kind], u.Info)) look = i; var w = On(Told.Unit); w.Number(u.Id); w.Byte(u.Owner.Index); w.Byte((int)u.Kind); w.Byte(look); w.Spot(u.transform.position);
        }
        public void Born(Building b, float level) { var w = On(Told.House); w.Number(b.Id); w.Byte(b.Owner.Index); w.Byte((int)b.Kind); w.Vector(b.transform.position); w.Float(b.transform.eulerAngles.y); w.Float(level); }
        public void Born(ResourceNode n) { Know(n); var w = On(Told.Source); w.Number(n.Id); w.Text(n.Spawn.Model); w.Byte((int)n.Kind); w.Vector(n.Spawn.Position); w.Float(n.Spawn.Amount); w.Float(n.Growth); }
        public void Know(ResourceNode n) => n.Sent = n.Rounded;
        public void Born(DecorSpawn d) { var w = On(Told.Decor); w.Text(d.Model); w.Vector(d.Position); w.Float(d.Size); w.Float(d.Turn); }
        public void Born(Flotsam f) { var w = On(Told.Crate); w.Number(f.Id); w.Byte((int)f.Kind); w.Number(f.Amount); w.Spot(f.transform.position); }
        public void Left(Flotsam f) { var w = On(Told.CrateLeft); w.Number(f.Id); w.Number(Mathf.Max(0, f.Amount)); }
        public void Used(ResourceNode n) => On(Told.Used).Number(n.Id);
        public void Dead(Entity e) { var w = On(Told.Dead); w.Number(e.Id); w.Number(e is Animal { Carcass: { } meat } && meat ? meat.Id : 0); tracks.Remove(e.Id); }
        public void Razed(Building b) { On(Told.Razed).Who(b); tracks.Remove(b.Id); }
        public void Gone(Unit u) { On(Told.Gone).Number(u.Id); tracks.Remove(u.Id); }
        public void Won(Unit u, Player to) { var w = On(Told.Won); w.Number(u.Id); w.Byte(to.Index); }
        public void Blow(Unit from, Entity t, bool wide, bool charge) { var w = On(Told.Blow); w.Who(from); w.Who(t); w.Byte((wide ? 1 : 0) | (charge ? 2 : 0)); }
        public void Shoot(Entity by, Vector3 from, Entity t, string model, float wait) { var w = On(Told.Shot); w.Who(by); w.Who(t); w.Vector(from); w.Text(model); w.Byte(Mathf.Clamp(Mathf.RoundToInt(wait * 100), 0, 255)); }
        public void Toss(Ship ship, Vector3 to, ResourceKind kind) { var w = On(Told.Toss); w.Who(ship); w.Vector(to); w.Byte((int)kind); }
        public void Blessing(Player p, Blessing kind, Vector3 at) { var w = On(Told.Blessing); w.Byte(p.Index); w.Byte((int)kind); w.Spot(at); }
        public void Till(Building farm, int plant, bool cut, bool sheaf) { var w = On(Told.Till); w.Who(farm); w.Number(plant); w.Byte((cut ? 1 : 0) | (sheaf ? 2 : 0)); }
        public void Say(Player p, string text) { if (p == viewer) On(Told.Say).Text(text); }
        public void Popup(Player p, Vector3 at, string text, ResourceKind kind, bool gain) { if (p != viewer) return; var w = On(Told.Popup); w.Vector(at); w.Text(text); w.Byte((int)kind); w.Bool(gain); }
        public void Alarm(Player p, Vector3 at, string text, Peril peril) { if (p != viewer) return; var w = On(Told.Alarm); w.Spot(at); w.Text(text); w.Byte((int)peril); }
        public void End(Player winner) => On(Told.Ended).Byte(winner.Index);

        // ---------- one message ----------
        /// <summary>Call this once in every picture, after the rules.</summary>
        public void Step(float dt, bool paused)
        {
            if ((wait += dt) < Beat) return; wait = Mathf.Min(wait - Beat, Beat); bool news = Write(paused); if (paused && still && !news) return; still = paused; Frames++; Sent += frame.At; send(frame);
        }
        /// <summary>Everything at once, for tests and before the host leaves.</summary>
        public void Flush(bool paused = false) { Write(paused); Frames++; Sent += frame.At; send(frame); }

        bool Write(bool paused)
        {
            number++; bool news = events.At > 0; frame.Clear(); frame.Byte('F'); frame.Float(game.Clock); frame.Bool(paused); frame.Raw(events.Data, 0, events.At); frame.Byte(0); events.Clear();
            list.Clear(); int moves = 0; for (int s = 0; s <= sides.Length; s++) foreach (var e in Side(s).Entities) if (e is Unit { Present: true } u)
            {
                var t = Of(u); var p = u.transform.position; int x = Shared.Grid(p.x), z = Shared.Grid(p.z), turn = Mathf.RoundToInt(u.transform.eulerAngles.y * (65536 / 360f)) & 65535; if (x == t.X && z == t.Z && Mathf.Abs(turn - t.Turn) < 40) continue; t.X = x; t.Z = z; t.Turn = turn; moves++; list.Number(u.Id); list.Short(x); list.Short(z); list.Short(turn);
            }
            Put(moves); list.Clear(); int states = 0; for (int pass = 0; pass < 2; pass++) for (int s = 0; s <= sides.Length; s++) foreach (var e in Side(s).Entities)
            {
                if (!e) continue; var b = e as Building; bool ready = pass == 0 && b && b.Complete && !Of(b).Done; if (pass == 0 ? !ready : b && (e.Id + number) % Slices != 0) continue; // whatever was just finished comes first: people may work there already
                var t = Of(e); if (ready) t.Done = true; bool again = (e.Id + number) % 200 == 0; draft.Clear(); e.Write(draft, viewer); if (!Changed(t, again)) continue; states++; list.Number(e.Id); list.Number(draft.At); list.Raw(draft.Data, 0, draft.At);
            }
            Put(states); list.Clear(); int changed = 0; for (int i = number % Slices; i < game.Nodes.Count; i += Slices) { var n = game.Nodes[i]; if (n.Owner || n.Rounded == n.Sent) continue; n.Sent = n.Rounded; changed++; list.Number(n.Id); list.Number(n.Sent); } Put(changed);
            for (int s = 0; s < sides.Length; s++) { draft.Clear(); game.Players[s].Write(draft); bool say = Changed(sides[s], number % 200 == s); frame.Bool(say); if (say) frame.Raw(draft.Data, 0, draft.At); states += say ? 1 : 0; }
            list.Clear(); int holy = 0; for (int i = 0; i < relics.Length; i++) { draft.Clear(); game.Relics[i].Write(draft); if (!Changed(relics[i], false)) continue; holy++; list.Number(i); list.Raw(draft.Data, 0, draft.At); } Put(holy);
            bool sum = number % SumEvery == 0; frame.Bool(sum); if (sum) { frame.Int(game.Sum()); old.Clear(); foreach (var (id, t) in tracks) if (t.Seen < number - 400) old.Add(id); foreach (int id in old) tracks.Remove(id); } return news || moves + states + changed + holy > 0;
            Player Side(int s) => s < sides.Length ? game.Players[s] : game.Wild;
            void Put(int n) { frame.Number(n); frame.Raw(list.Data, 0, list.At); }
        }
        Track Of(Entity e) { if (!tracks.TryGetValue(e.Id, out var t)) tracks[e.Id] = t = new Track(); t.Seen = number; return t; }
        bool Changed(Track t, bool always)
        {
            bool same = t.Length == draft.At && new ReadOnlySpan<byte>(t.Last, 0, t.Length).SequenceEqual(new ReadOnlySpan<byte>(draft.Data, 0, draft.At)); if (same && !always) return false;
            if (t.Last.Length < draft.At) t.Last = new byte[draft.At + 16]; Buffer.BlockCopy(draft.Data, 0, t.Last, 0, draft.At); t.Length = draft.At; return true;
        }
    }
}
