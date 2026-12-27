using System;
using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Who fights whom, blows and arrows, blessings, and what happens to the fallen.</summary>
    public sealed partial class Game
    {
        IEnumerable<Player> Sides { get { foreach (var p in Players) yield return p; yield return Wild; } }

        // ---------- targets ----------
        public bool CanFight(Unit me, Entity t)
        {
            if (!t.Here() || t.Owner.Allied(me.Owner) || me.Info.Breaks && t is not Building || me.Reach <= 6 && t is Unit { OutOfHand: true }) return false; if (me.Info.Near > 0 && t.Distance(me.transform.position) < me.Info.Near) return false; if (t.Distance(me.transform.position) <= me.Reach) return true; if (me is Ship) return t is Ship || me.Reach > 20; if (t is Ship { Stuck: false }) return me.Reach > 6 && Map.Nav.Nearest(t.transform.position, false, me.Reach, out var beach) && SameLand(beach, me.transform.position);
            return SameLand(t.transform.position, me.transform.position);
        }

        /// <summary>The best target around: fighters before workers, workers before buildings. Archers with burning arrows leave a building that burns already for the next one, and like wood better than stone.</summary>
        public Entity NearestFoe(Unit me, float range, bool buildings)
        {
            Entity best = null; float bd = float.MaxValue; var at = me.transform.position; bool lights = me.LightsFires;
            foreach (var side in Players)
            {
                if (side.Allied(me.Owner)) continue;
                foreach (var e in side.Entities)
                {
                    if (!e.Present || e is Building stands && (!buildings || stands.Info.Closes)) continue; float d = e.Distance(at); if (d > range) continue;
                    d += e switch { Building b => 14 + (b.Arrows > 0 || b.Info.Arm != null ? -4 : 0) + (!lights ? 0 : b.Burning ? 16 : b.OfStone ? 5 : 0), Villager or Monk => 5, Ship when me is not Ship => 6, _ => 0 } - (e.Class == me.Info.BonusAgainst ? 5 : 0); if (d < bd && CanFight(me, e)) { bd = d; best = e; }
                }
            }
            if (me is Ship) return best; foreach (var e in Wild.Entities) if (e is Animal { Dangerous: true } a) { float d = a.Distance(at); if (d < range * .7f && d < bd && CanFight(me, a)) { bd = d; best = a; } }
            return best;
        }
        /// <summary>People close to a hungry wolf.</summary>
        public Unit NearestPrey(Vector3 at, float range) { Unit best = null; float bd = range; foreach (var p in Players) foreach (var e in p.Entities) if (e is Unit { Present: true } u && u is not Ship) { float d = Flat(u.transform.position, at); if (d < bd) { bd = d; best = u; } } return best; }

        static readonly List<(float d, Unit u)> near = new();
        public void FoesNear(Player me, Building from, float range, int count, List<Unit> result)
        {
            near.Clear(); result.Clear(); foreach (var side in Sides) if (!side.Allied(me)) foreach (var e in side.Entities) if (e is Unit { Present: true } u && (u is not Animal a || a.Dangerous)) { float d = from.Foot.Distance(u.transform.position); if (d < range) near.Add((d + (u.IsSoldier || u is Ship ? 0 : 12), u)); }
            near.Sort((a, b) => a.d.CompareTo(b.d)); for (int i = 0; i < near.Count && i < count; i++) result.Add(near[i].u);
        }
        public Unit Wounded(Unit me, Vector3 at, float range) { Unit best = null; float bd = range; foreach (var side in Players) if (side.Allied(me.Owner)) foreach (var e in side.Entities) if (e != me && e is Unit { Present: true, Life: < .98f } u && u is not Ship) { float d = Flat(u.transform.position, at) + u.Life * 12; if (d < bd && SameLand(u.transform.position, me.transform.position)) { bd = d; best = u; } } return best; }

        // ---------- blows ----------
        /// <summary>What gets through the armor. Buildings are hard to hurt for everyone but siege weapons.</summary>
        static float Reduced(Entity t, float power, bool arrow, Entity by) => Mathf.Max(1, power - t.Armor(arrow)) * (t is Building ? by is Unit { Class: UnitClass.Siege } ? .8f : Balance.SiegeFactor : 1);
        public void Blow(Unit from, Entity t, float power, float splash, bool charge = false)
        {
            Echo?.Blow(from, t, splash > 0, charge); ShowBlow(from, t, splash > 0, charge); var center = Center(from, t); t.Hurt(Reduced(t, power, false, from), from); if (splash <= 0) return;
            foreach (var side in Sides) { if (side.Allied(from.Owner)) continue; for (int i = 0; i < side.Entities.Count; i++) if (side.Entities[i] is Unit { Present: true } u && u != t && u is not Ship && Flat(u.transform.position, center) < splash) u.Hurt(Reduced(u, power * .6f, false, from), from); }
        }
        static Vector3 Center(Unit from, Entity t) => t is Building ? from.transform.position + from.transform.forward * 2 : t.transform.position;
        void ShowBlow(Unit from, Entity t, bool wide, bool charge)
        {
            Sounds.Blow(from, t, charge); if (charge) Effects.Burst(t.transform.position + Vector3.up * 1.5f, new Color(1, .9f, .6f), 8, 6); if (t is Building b) { var at = b.Foot.Edge(from.transform.position, 0) + Vector3.up * 1.8f; Effects.Burst(at, new Color(.8f, .72f, .6f), 3, 3.5f); Effects.Dust(at, .3f, 1, .5f); } else if (t.Shown) { var at = Vector3.Lerp(t.transform.position, from.transform.position, .3f) + Vector3.up * 1.7f; Effects.Sparks(at, 3); Effects.Dust(t.transform.position, .5f, 1, .4f); } if (!wide) return;
            if (from.Class == UnitClass.Myth && from.Info.Legs == 0) for (int i = 0; i < 4; i++) Effects.Burst(from.transform.position + from.transform.forward * (3 + i * 1.4f) + Vector3.up * 2, i % 2 == 0 ? new Color(1, .6f, .15f) : new Color(1, .85f, .3f), 6, 5);
        }

        sealed class Shot { public Transform Body; public string Model; public Vector3 From; public Entity Target, By; public Player Owner; public float Time, Length, Power, Wait, Splash, Area; public Vector3 Aim; }
        readonly List<Shot> shots = new(); [Unsaved] readonly Dictionary<string, Stack<Transform>> quiver = new();
        public int ShotsInAir => shots.Count; public bool InAir(string model) => shots.Exists(s => s.Model == model);
        /// <param name="splash">How far around the place where it lands it hurts, and area how much.</param>
        public void Shoot(Entity by, Vector3 from, Entity t, float power, string model, float wait = 0, float splash = 0, float area = 0)
        {
            Echo?.Shoot(by, from, t, model, wait); if (by is Building { Info: { Arm: not null } } tower) tower.Fired(t.transform.position); shots.Add(new Shot { Body = Missile(model, by.Owner), Model = model, From = from, Target = t, By = by, Owner = by.Owner, Power = power, Wait = wait, Splash = splash, Area = area, Length = Mathf.Max(.15f, Flat(from, t.transform.position) / Flight(model).speed), Aim = Middle(t, from) });
        }
        /// <summary>How fast it flies, in metres per second, and how high it goes.</summary>
        static (float speed, float arc) Flight(string model) => model switch { "Boulder" => (25, 7.5f), "FirePot" => (26, 5), "BallistaBolt" => (62, 2.5f), _ => (42, 5) };
        static bool Lands(string model) => model is "Boulder" or "FirePot";
        Transform Missile(string model, Player owner)
        {
            if (!quiver.TryGetValue(model, out var pool)) quiver[model] = pool = new(); var body = pool.Count > 0 ? pool.Pop() : Assets.Spawn(model, transform, owner.IsWild ? null : owner).transform; body.gameObject.SetActive(false); body.localScale = Vector3.one * (model == "Flame" ? .9f : Lands(model) ? 1 : model == "BallistaBolt" ? 1.25f : 1.5f); return body;
        }
        static Vector3 Middle(Entity t, Vector3 from) => (t is Building b ? b.Foot.Edge(from, -.5f) + Vector3.up * t.transform.position.y : t.transform.position) + Vector3.up * Mathf.Min(t.Height * .5f, 4);
        void TickShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i]; bool lands = Lands(s.Model); if ((s.Wait -= dt) > 0) continue; if (s.Time <= 0) Sounds.Shot(s.Model, s.By ? s.By : null, s.From); if (s.Target.Here() && (!lands || s.Time <= 0)) s.Aim = Middle(s.Target, s.From); s.Time += dt; float k = Mathf.Clamp01(s.Time / s.Length), arc = s.Length * Flight(s.Model).arc; Vector3 p = Vector3.Lerp(s.From, s.Aim, k) + Vector3.up * (arc * 4 * k * (1 - k)), v = s.Aim - s.From + Vector3.up * (arc * 4 * (1 - 2 * k));
                s.Body.SetPositionAndRotation(p, v.sqrMagnitude > .01f ? lands ? Quaternion.Euler(s.Time * 260, s.From.x * 40, 0) : Quaternion.LookRotation(v) : Quaternion.identity); bool seen = Fog.IsVisible(p); if (s.Body.gameObject.activeSelf != seen) s.Body.gameObject.SetActive(seen);
                if (k < 1) continue; if (lands || s.Target.Here()) Sounds.Landed(s.Model, s.Aim); if (lands) { Impact(s, seen); } else if (s.Target.Here()) { if (!IsReplica) s.Target.Hurt(Reduced(s.Target, s.Power, true, s.By), s.By ? s.By : null); if (!IsReplica && s.Model == "FireArrow" && s.Target is Building house) house.Singe(s.By ? s.By.Id : 0, s.Owner); if (seen) Effects.Burst(s.Aim, s.Model is "Flame" or "FireArrow" ? new Color(1, .6f, .2f) : new Color(1, .95f, .85f), 2, 2.5f); }
                s.Body.gameObject.SetActive(false); quiver[s.Model].Push(s.Body); shots.RemoveAt(i);
            }
        }

        /// <summary>A stone or a pot of fire hits the ground and everyone around.</summary>
        void Impact(Shot s, bool seen)
        {
            if (seen) if (s.Model == "Boulder") { Effects.Burst(s.Aim, new Color(.72f, .66f, .58f), 14, 8); Effects.Dust(s.Aim, 1.4f, 7, 1.6f); } else Effects.Blaze(s.Aim, 2.6f); if (IsReplica) return; var by = s.By ? s.By : null; bool hit = s.Target.Here() && (s.Target is Building || Flat(s.Target.transform.position, s.Aim) < s.Splash * .5f); if (hit) s.Target.Hurt(Reduced(s.Target, s.Power, true, s.By), by); if (s.Splash <= 0) return;
            foreach (var side in Sides) if (!side.Allied(s.Owner)) for (int i = 0; i < side.Entities.Count; i++) if (side.Entities[i] is Unit { Present: true } u && !(hit && u == s.Target) && Flat(u.transform.position, s.Aim) is var d && d < s.Splash + u.Size * .4f) u.Hurt(Reduced(u, s.Area * Mathf.Lerp(1, .5f, d / s.Splash), true, by), by);
        }

        // ---------- the fallen ----------
        readonly List<(Entity who, Entity by)> fallen = new(); readonly List<(Unit who, Player to)> won = new(); readonly List<Unit> lost = new();
        public void Died(Entity e, Entity by) => fallen.Add((e, by));
        public void Convert(Unit u, Player to) => won.Add((u, to));
        /// <summary>Gone with the ship that carried them.</summary>
        public void Lost(Unit u) { if (!IsReplica) lost.Add(u); }
        void Bury()
        {
            for (int i = 0; i < fallen.Count; i++)
            {
                var (e, by) = fallen[i]; var owner = e.Owner; if (!everyone.ContainsKey(e.Id)) continue; Lay(e); if (by && by.Owner != owner) { if (!owner.IsWild) by.Owner.Defeats++; owner.Losses++; } owner.Mourn(e);
                if (e is Building b) { if (!owner.Defeated) Notify(owner, b.Burning ? $"{b.Title} has burned to the ground." : $"{b.Title} lies in ruins."); foreach (var p in Players) if (!owner.Defeated && p != owner && (p == Human ? b.Shown : b.Seen)) Notify(p, $"{owner.Called}'s {b.Title} has fallen."); owner.Recount(); }
            }
            fallen.Clear(); for (int i = 0; i < lost.Count; i++) Vanish(lost[i]); lost.Clear(); // a ship that goes takes the people on board along
            for (int i = 0; i < won.Count; i++) { var (u, to) = won[i]; if (!u.Here()) continue; var before = u.Owner; Echo?.Won(u, to); Join(u, to); Notify(to, $"A {u.Title.ToLowerInvariant()} has left the enemy and serves you now."); Notify(before, $"One of your people has been won over: {u.Title}."); } won.Clear();
        }
        /// <summary>Somebody has died or something has been destroyed: it falls down where everybody can see it.</summary>
        void Lay(Entity e)
        {
            Sounds.Fallen(e); e.Owner.Entities.Remove(e); everyone.Remove(e.Id); e.Fall(); Echo?.Dead(e); if (e is Building b) { var rubble = b.Shown ? Assets.Spawn("Rubble", transform) : null; if (rubble) { World.Forest.Paint(rubble, "Rubble"); rubble.transform.SetPositionAndRotation(b.transform.position, b.transform.rotation); rubble.transform.localScale = new Vector3(b.Foot.X / 3.8f, Mathf.Clamp(b.Foot.X / 5, .8f, 2), b.Foot.Z / 3.4f); Effects.Collapse(b.Visual, b.Model, rubble, b.Foot.X); } }
            else if (e is Ship && e.Shown) Effects.Sink(e.Visual); else if (e is Unit && e.Shown && Swims(e.transform.position)) Effects.Drown(e.Visual); else if (e is Unit dead and not Animal && e.Shown) { Effects.Fell(dead); Crows.Died(dead.transform.position); }
            Destroy(e.gameObject);
        }
        void Vanish(Unit u) { if (!u || !everyone.ContainsKey(u.Id)) return; u.Owner.Entities.Remove(u); everyone.Remove(u.Id); if (u is not Villager { IsLeaving: true }) { u.Owner.Losses++; u.Owner.Mourn(u); } u.Fall(); Echo?.Gone(u); Destroy(u.gameObject); }
        void Join(Unit u, Player to) { Sounds.At("convert", u.transform.position); u.Owner.Entities.Remove(u); u.Forget(); u.ChangeOwner(to); to.Entities.Add(u); if (u is Fighter f) f.Stop(); else if (u is Villager v) v.Stop(); Effects.Rise(u.transform.position + Vector3.up, new Color(1, .85f, .3f), 14); }

        readonly float[] alarmAt = { -99, -99, -99, -99 }; readonly Vector3[] alarmed = new Vector3[MatchSetup.Most];
        public Vector3? LastAlarm => Clock - alarmAt[Seat] < 60 ? alarmed[Seat] : null;
        public void Alarm(Entity e, Entity by)
        {
            foreach (var c in Computers) if (c.Me == e.Owner) c.Alarm(e, by); else if (c.Me.Allied(e.Owner)) c.Help(e, by); int i = e.Owner.Index; var at = e.transform.position; if (!e.Owner.IsHuman || IsReplica || Clock - alarmAt[i] < 18 && Flat(alarmed[i], at) < 120) return; string text = by is Animal ? "Wild animals attack your people!" : e is Building ? "Your settlement is under attack!" : e is Ship ? "Your ships are under attack!" : "Your people are under attack!"; var peril = by is Animal ? Peril.Beasts : Peril.Enemies; ShowAlarm(e.Owner, at, text, peril); Echo?.Alarm(e.Owner, at, text, peril);
        }
        void ShowAlarm(Player whose, Vector3 at, string text, Peril peril) { alarmAt[whose.Index] = Clock; alarmed[whose.Index] = at; if (whose == Human) Alarmed?.Invoke(at, text, peril); }

        // ---------- keeping apart ----------
        const float PushCell = 4; static int PushN => (int)(IslandMap.Size / PushCell) + 2; [Unsaved] int[] head = Array.Empty<int>(); [Unsaved] int[] after = new int[256]; [Unsaved] readonly List<Unit> crowd = new(); [Unsaved] readonly List<int> used = new(); float pushTimer;
        /// <summary>All ships at sea.</summary>
        [Unsaved] public readonly List<Ship> Fleet = new();
        void KeepApart(float dt)
        {
            if ((pushTimer += dt) < .05f) return; int wide = PushN; if (head.Length != wide * wide) { head = new int[wide * wide]; used.Clear(); } float t = Mathf.Min(1, pushTimer * 7), slip = pushTimer; pushTimer = 0; foreach (int c in used) head[c] = 0; used.Clear(); crowd.Clear(); Fleet.Clear();
            foreach (var p in Players) foreach (var e in p.Entities) if (e is Ship { Present: true } s) Fleet.Add(s); else if (e is Unit { Present: true } u) crowd.Add(u);
            if (after.Length < crowd.Count) Array.Resize(ref after, crowd.Count * 2);
            for (int i = 0; i < crowd.Count; i++) { int c = CellOf(crowd[i].transform.position); after[i] = head[c]; if (head[c] == 0) used.Add(c); head[c] = i + 1; }
            for (int i = 0; i < crowd.Count; i++)
            {
                var a = crowd[i]; bool pushes = a.Crowds, walks = a.IsMoving; if (!pushes && !walks) continue; var p = a.transform.position; Vector3 push = default, aside = default, ahead = a.transform.forward; int c = CellOf(p);
                for (int z = -1; z <= 1; z++) for (int x = -1; x <= 1; x++)
                {
                    int k = c + z * wide + x; if (k < 0 || k >= head.Length) continue; for (int j = head[k]; j != 0; j = after[j - 1])
                    {
                        if (j - 1 == i) continue; var b = crowd[j - 1]; var q = b.transform.position; float want = (a.Size + b.Size) * .72f; if (pushes && b.Crowds) push += Away(p, q, want, i); if (!walks) continue;
                        float dx = q.x - p.x, dz = q.z - p.z, front = dx * ahead.x + dz * ahead.z, l = Mathf.Sqrt(dx * dx + dz * dz), reach = want * 1.9f; if (front <= 0 || l > reach || l < .01f || b.IsMoving && Vector3.Dot(b.transform.forward, ahead) > .4f) continue; // step aside for those who come towards us or stand there
                        float side = dx * ahead.z - dz * ahead.x; aside += new Vector3(ahead.z, 0, -ahead.x) * ((side > .25f || side >= -.25f && !b.IsMoving && (i & 1) == 0 ? -1 : 1) * (1 - l / reach));
                    }
                }
                if (aside.sqrMagnitude > 1e-4f) push += Vector3.ClampMagnitude(aside, 1) * (3.4f * slip / t); if (push.sqrMagnitude > 1e-4f) a.Shove(Vector3.ClampMagnitude(push * t, 1.2f));
            }
            for (int i = 0; i < Fleet.Count; i++) { Vector3 push = default; for (int j = 0; j < Fleet.Count; j++) if (i != j) push += Away(Fleet[i].transform.position, Fleet[j].transform.position, (Fleet[i].Size + Fleet[j].Size) * .6f, i); if (push.sqrMagnitude > .001f) Fleet[i].Shove(Vector3.ClampMagnitude(push * t * .3f, .5f)); }
        }
        static int CellOf(Vector3 p) => Mathf.Clamp((int)((p.z + IslandMap.Half) / PushCell), 1, PushN - 2) * PushN + Mathf.Clamp((int)((p.x + IslandMap.Half) / PushCell), 1, PushN - 2);
        static Vector3 Away(Vector3 a, Vector3 b, float want, int seed) { var d = a - b; d.y = 0; float l = d.magnitude; if (l >= want) return default; if (l < .02f) { float w = seed * 2.4f; return new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * want * .5f; } return d / l * ((want - l) * .5f); }

        // ---------- blessings ----------
        public string WhyNot(Player p, Blessing b) { if (Array.IndexOf(p.Civ.Blessings, b) < 0) return "Belongs to other gods"; if (Balance.Blessings[b].Winter) if (!Year.IsWinter) return Setup.Winters ? "Only in winter" : "There are no winters in this match"; else if (!WinterFor(p)) return "Your land is mild already"; bool temple = false; foreach (var x in p.Buildings) temple |= x.Complete && x.Info.Prayers; return !temple ? "Needs a temple" : p.Stock[ResourceKind.Faith] < FaithFor(p, b) ? $"Needs {FaithFor(p, b):0} faith" : null; }
        public bool Cast(Player p, Blessing kind, Vector3? at = null)
        {
            var b = Balance.Blessings[kind]; if (WhyNot(p, kind) != null || (b.Aimed && at == null)) return false; if (at is { } a && kind == Blessing.Storm && Map.HeightAt(a) > 0) { Notify(p, "Choose a place at sea."); return false; } p.Stock.Consume(ResourceKind.Faith, FaithFor(p, kind)); p.Blessings++; if (b.Winter) p.Pleas++; if (b.Perks.Length > 0) p.Bless(b.Perks, b.Seconds); Echo?.Blessing(p, kind, at ?? default); ShowBlessing(p, kind, at ?? default);
            switch (kind)
            {
                case Blessing.Healing: foreach (var e in p.Entities) if (e is Unit) { e.Heal(e.MaxHealth * .6f); } break;
                case Blessing.Gift: p.Stock.Add(ResourceKind.Food, 250); p.Stock.Add(ResourceKind.Water, 250); if (p.Home) { Popup(p, p.Home.transform.position + Vector3.up * 12, "+250", ResourceKind.Food, true); Popup(p, p.Home.transform.position + Vector3.up * 9, "+250 L", ResourceKind.Water, true); } break;
                case Blessing.Thunder or Blessing.Storm:
                    foreach (var side in Sides) if (!side.Allied(p)) for (int i = 0; i < side.Entities.Count; i++) { var e = side.Entities[i]; if (!e.Present || (kind == Blessing.Storm && e is not Ship) || e.Distance(at.Value) > b.Radius) continue; e.Hurt(kind == Blessing.Storm ? Balance.StormDamage : Balance.ThunderDamage * (e is Building ? 2 : 1), p.Home); } break;
            }
            Notify(p, $"{b.Name}: your prayers are heard."); Spread(p, $" calls upon the heavens: {b.Name}."); return true;
        }
        void ShowBlessing(Player p, Blessing kind, Vector3 at)
        {
            Sounds.Bless(p, kind, at);
            if (kind is Blessing.Thunder or Blessing.Storm) Effects.Lightning(at, kind == Blessing.Thunder ? 5 : 9, Balance.Blessings[kind].Radius, Fog.IsVisible(at));
            if (kind is Blessing.Healing or Blessing.Wrath) foreach (var e in p.Entities) if (e.Shown && (kind == Blessing.Healing ? e is Unit : e is Soldier)) Effects.Rise(e.transform.position + Vector3.up * 1.5f, kind == Blessing.Healing ? new Color(.6f, 1, .6f) : new Color(1, .5f, .2f), 3);
        }
    }
}
