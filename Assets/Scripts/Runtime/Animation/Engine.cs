using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Siege weapons and the weapons on towers: wheels that roll, beams that swing, bows that are drawn, a counterweight that falls, and the crew that does the work.</summary>
    public sealed class Engine : Limbs
    {
        int root, beam, arm, weight, load, stone, bridge; readonly int[] bow = new int[2]; readonly List<int> wheels = new(); readonly List<int[]> flags = new(); readonly List<(Limbs who, Vector3 at, float turn)> crew = new(); Transform[] strings; Transform sling; float roll, down, creak, rock; Vector3 tip, slide; string kind; bool german, tower;
        /// <summary>Where the weapon of a tower points, in degrees.</summary>
        public float Bearing;

        protected override void Prepare()
        {
            var f = Figure; string n = f.name; german = n.StartsWith("German"); kind = n.Substring(german ? 6 : 5); tower = f.Find("Turn") >= 0; root = tower ? f.Find("Turn") : f.Find("Hull"); beam = f.Find("Beam"); arm = f.Find("Arm"); weight = f.Find("Weight"); load = f.Find("Load"); stone = f.Find("Stone"); bridge = f.Find("Bridge"); bow[0] = f.Find("BowL"); bow[1] = f.Find("BowR");
            for (int i = 0; f.Find("Wheel" + i) is >= 0 and var w; i++) wheels.Add(w); for (int i = 0; f.Find("Flag" + i + "a") is >= 0 and var a; i++) flags.Add(new[] { a, f.Find("Flag" + i + "b"), f.Find("Flag" + i + "c") });
            bool thrower = kind == "Catapult"; tip = thrower ? new Vector3(1.92f, -.1f, -.49f) : new Vector3(german || tower ? 1.35f : 1.4f, 0, -.3f); slide = thrower ? new Vector3(0, -.2f, -.98f) * 2.1f : new Vector3(0, 0, -1.35f);
            if (side == null || side.IsWild) return; string man = side.Civ.Prefix + "Villager"; foreach (var (x, z, turn) in Places()) { var place = new GameObject("Crew").transform; place.SetParent(transform, false); place.localScale = Vector3.one * 1.5f; int who = Mathf.RoundToInt(own * 9000) + crew.Count * 37; crew.Add((For(assets, man + (who % 3) switch { 0 => "", 1 => "3", _ => "5" }, place, side, who, 1.5f), new Vector3(x, 0, z), turn)); } // three of the men who also work in the town
        }
        (float x, float z, float turn)[] Places() => kind switch
        {
            "Ram" => new[] { (.7f, german ? -4.85f : -4.7f, 0f), (-.7f, german ? -4.85f : -4.7f, 0f) }, "Ballista" => new[] { (.75f, -2.9f, 0f), (-.75f, -2.9f, 0f) }, "Catapult" => german ? new[] { (1.1f, -4.1f, 0f), (-1.1f, -4.1f, 0f) } : new[] { (1.15f, -3.9f, 0f), (-1.15f, -3.9f, 0f) }, "SiegeTower" => new[] { (1.5f, -3.7f, 0f), (-1.5f, -3.7f, 0f), (0f, -3.9f, 0f) },
            "TowerBallista" => new[] { (.1f, -2.35f, 0f) }, "TowerCatapult" => new[] { (1.75f, -1.1f, -70f) }, "TowerFire" => german ? new[] { (0f, -1.55f, 0f) } : new[] { (.55f, -2.5f, -12f) }, _ => System.Array.Empty<(float, float, float)>()
        };

        public override void Step(in Mood m)
        {
            var f = Figure; clock += m.Dt; roll += m.Moved / .8f * Mathf.Rad2Deg; float v = m.Speed; creak = Mathf.MoveTowards(creak, v > .3f ? 1 : 0, m.Dt * 3); bool fires = m.Act is Act.Shoot or Act.Fight; float t = fires ? m.Blow : 99; rock = 0; if (m.Hurt < .3f) rock = Mathf.Sin(m.Hurt / .3f * Mathf.PI) * 1.2f;
            if (kind.EndsWith("Ballista") && t is > .2f and < .7f) rock -= Mathf.Sin((t - .2f) / .5f * Mathf.PI) * 2.5f; if (kind == "Catapult" && t is > .3f and < 1.5f) rock += Mathf.Sin((t - .3f) / .6f * Mathf.PI) * (german ? 1.6f : -2.4f) * (1.5f - t); if (kind == "Ram" && t is > .5f and < .9f) rock += Mathf.Sin((t - .5f) / .4f * Mathf.PI) * 1.3f;
            f.Set(root, f.Rest(root) + Vector3.up * (creak * Mathf.Abs(Mathf.Sin(clock * 7)) * .04f), Quaternion.Euler(rock + creak * Mathf.Sin(clock * 5.3f) * .5f, Bearing, creak * Mathf.Sin(clock * 6.1f) * .7f)); foreach (int w in wheels) f.Hang(w, root, Quaternion.Euler(roll, 0, 0));
            foreach (var g in flags) { float w = clock * 4.6f + g[0]; f.Hang(g[0], root, Quaternion.Euler(Mathf.Sin(w * .6f) * 5, Mathf.Sin(w) * 15, 0)); f.Hang(g[1], g[0], Quaternion.Euler(0, Mathf.Sin(w - 1.1f) * 22, 0)); f.Hang(g[2], g[1], Quaternion.Euler(0, Mathf.Sin(w - 2.2f) * 28, 0)); }
            if (beam >= 0) Swing(t, m.Interval); else if (bow[0] >= 0) Draw(t, m.Interval); else if (weight >= 0) Hurl(t, m.Interval); else if (arm >= 0) if (kind == "TowerFire") Pour(t, m.Interval); else Flip(t, m.Interval);
            if (bridge >= 0) { down = Mathf.MoveTowards(down, m.Docked ? 1 : 0, m.Dt / 1.3f); float k = down * down * (3 - 2 * down); f.Hang(bridge, root, Quaternion.Euler(100 * k + (down > .85f && down < 1 ? Mathf.Sin(down * 60) * 2 : 0), 0, 0)); }
            if (!m.Shown) return; f.Commit(); Work(m, fires && t < m.Interval);
        }
        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        /// <summary>The ram swings back on its ropes and crashes forward.</summary>
        void Swing(float t, float interval)
        {
            float hit = .55f, z = t < hit * .62f ? -1.5f * Ease(0, hit * .62f, t) : t < hit ? Mathf.Lerp(-1.5f, 1.5f, Mathf.Pow(Mathf.InverseLerp(hit * .62f, hit, t), 1.7f)) : t < 9 ? 1.5f * Mathf.Cos((t - hit) * 4.2f) * Mathf.Exp(-(t - hit) * 1.9f) : Mathf.Sin(clock * 1.7f) * .05f + creak * Mathf.Sin(clock * 3.1f) * .18f; var f = Figure; f.Hang(beam, root, Quaternion.Euler(-z * 3, 0, 0)); f.Set(beam, f.On(root, f.Rest(beam) + new Vector3(0, z * z * .07f, z)), f.Turn[beam]);
        }

        /// <summary>1 when the bow is drawn and loaded. After the shot it takes most of the time to draw it again.</summary>
        void Draw(float t, float interval)
        {
            var f = Figure; float shot = kind == "Catapult" ? .3f : tower ? 0 : .2f, ready = Mathf.Max(shot + 1, interval * .82f), k = t < shot ? 1 : t < shot + .07f ? 1 - (t - shot) / .07f : t < shot + .5f ? 0 : t < ready ? Mathf.InverseLerp(shot + .5f, ready, t) : 1; bool loaded = t < shot || t > Mathf.Lerp(shot, ready, .7f); float bend = k * 36 + (t > shot && t < shot + .6f ? Mathf.Sin((t - shot) * 45) * 5 * Mathf.Exp(-(t - shot) * 7) : 0);
            strings ??= new[] { Cord(), Cord() }; int thing = load >= 0 ? load : stone; var middle = f.On(root, f.Rest(thing) + slide * k); f.Set(thing, middle, f.Turn[root]); f.Size(thing, Vector3.one * (loaded ? 1 : .001f));
            for (int i = 0; i < 2; i++) { float s = Mathf.Sign(f.Rest(bow[i]).x); f.Hang(bow[i], root, Quaternion.Euler(0, s * bend, 0)); var end = f.On(bow[i], f.Rest(bow[i]) + new Vector3(tip.x * s, tip.y, tip.z)); var nock = middle + f.Turn[root] * new Vector3(0, 0, load >= 0 ? -.75f : -.35f); if (load >= 0 && k < .05f) nock = f.On(root, new Vector3(0, f.Rest(bow[i]).y, f.Rest(bow[i]).z + tip.z - .1f)); Thread(strings[i], transform.TransformPoint(end), transform.TransformPoint(nock), 2.2f); }
        }
        Transform Cord() => assets.Spawn("BowString", transform).transform;

        /// <summary>The weight falls, the long arm flies up, and the sling whips the stone over the top.</summary>
        void Hurl(float t, float interval)
        {
            var f = Figure; const float shot = .78f; float back = Mathf.Max(shot + 2, interval - .7f), a = t < shot ? 96 * Mathf.Pow(t / shot, 2.1f) : t < shot + 1.6f ? 104 + 26 * Mathf.Sin((t - shot) * 5) * Mathf.Exp(-(t - shot) * 1.7f) - 8 * Mathf.Exp(-(t - shot) * 5) : t < back ? 104 * (1 - Ease(shot + 1.6f, back, t)) : 0, whip = t < shot ? 115 * Mathf.Pow(t / shot, 3) - 60 * Mathf.Sin(t / shot * Mathf.PI) : t < shot + 1.6f ? 115 * Mathf.Cos((t - shot) * 4) * Mathf.Exp(-(t - shot) * 1.5f) : 0;
            f.Hang(arm, root, Quaternion.Euler(a, 0, 0)); f.Hang(weight, arm, Quaternion.identity); f.Turn[weight] = f.Turn[root] * Quaternion.Euler(Mathf.Clamp(t < shot + 1.6f && t < 9 ? Mathf.Sin(t * 5) * 14 * Mathf.Exp(-t * .8f) : 0, -20, 20), 0, 0); f.Hang(load, arm, Quaternion.identity); f.Turn[load] = f.Turn[root] * Quaternion.Euler(t < shot ? a + whip : t < back ? Mathf.Lerp(a, 0, Ease(shot, shot + .9f, t)) + whip * .5f - 90 * Ease(shot, shot + .9f, t) * (1 - Ease(back - .8f, back, t)) : 0, 0, 0);
            f.Hang(stone, load, Quaternion.identity); f.Size(stone, Vector3.one * (t < shot || t > back ? 1 : .001f));
        }

        /// <summary>The short arm of the machine on a tower: it lies back, and beats against the beam.</summary>
        void Flip(float t, float interval)
        {
            var f = Figure; float ready = interval * .8f, a = t < .12f ? 74 * Mathf.Pow(t / .12f, 2) : t < .9f ? 74 - 12 * Mathf.Abs(Mathf.Sin((t - .12f) * 9)) * Mathf.Exp(-(t - .12f) * 5) : t < ready ? 74 * (1 - Ease(.9f, ready, t)) : 0; f.Hang(arm, root, Quaternion.Euler(a, 0, 0)); f.Hang(stone, arm, Quaternion.identity); f.Size(stone, Vector3.one * (t < .1f || t > ready ? 1 : .001f));
        }

        /// <summary>A cauldron that tips over, or a pump that is pressed down.</summary>
        void Pour(float t, float interval) { float k = t < .25f ? Ease(0, .25f, t) : t < 9 ? 1 - Ease(.35f, 1.2f, t) : 0; Figure.Hang(arm, root, Quaternion.Euler(german ? 58 * k : -24 * k + Mathf.Sin(clock * 2) * 2, 0, 0)); }

        /// <summary>The crew pushes while it rolls, and winds the winch between two shots.</summary>
        void Work(in Mood m, bool fires)
        {
            var turn = Figure.Turn[root]; float level = tower ? 0 : transform.position.y; for (int i = 0; i < crew.Count; i++)
            {
                var (who, at, angle) = crew[i]; var place = who.transform.parent; var p = Quaternion.Euler(0, Bearing, 0) * at; if (!tower && Game.Current && Game.Current.Map != null) { var w = transform.TransformPoint(p); p.y = Mathf.Clamp(Game.Current.Map.HeightAt(w) - level, -1.5f, 1.5f); } place.localPosition = p; place.localRotation = Quaternion.Euler(0, Bearing + angle, 0); who.Always = Always;
                who.Step(new Mood { Dt = m.Dt, Speed = m.Speed, Moved = m.Moved, Rate = 1, Blow = 99, Interval = 1, Hurt = m.Hurt + .1f * i, Shown = true, Load = fires || m.Speed > .3f ? "Push" : null, Calm = m.Calm, Focus = m.Focus });
            }
        }

        protected override void Fall(float t)
        {
            var f = Figure; float k = Mathf.Clamp01(t / .9f), lean = own > .5f ? 1 : -1; k *= k; f.Set(root, f.Rest(root) + new Vector3(0, -.75f * k, 0), Quaternion.Euler(7 * k, Bearing, 15 * lean * k)); f.Size(root, new Vector3(1 + .12f * k, 1 - .5f * k, 1 + .08f * k)); for (int i = 0; i < wheels.Count; i++) { float s = Mathf.Sign(f.Rest(wheels[i]).x); var p = f.Rest(wheels[i]); p.x += s * 1.3f * k; p.y = Mathf.Lerp(p.y, .15f, k); f.Set(wheels[i], p, Quaternion.Euler(roll, 0, 0) * Quaternion.Euler(0, 0, -s * 84 * k)); }
            void Down(int b, Quaternion turn, float low) { if (b < 0) return; f.Hang(b, root, turn); var p = f.At[b]; p.y = Mathf.Lerp(f.Rest(b).y, Mathf.Min(low, f.Rest(b).y), k); f.At[b] = p; }
            Down(beam, Quaternion.Euler(9 * k, 0, 0), 2.4f); Down(arm, Quaternion.Euler(-12 * k, 0, 20 * lean * k), 1.2f); Down(weight, Quaternion.Euler(0, 0, 25 * k), 1.4f); Down(bow[0], Quaternion.Euler(0, 0, -40 * k), .8f); Down(bow[1], Quaternion.Euler(0, 0, 40 * k), .8f); Down(load, Quaternion.identity, .6f); Down(stone, Quaternion.identity, .4f); Down(bridge, Quaternion.Euler(60 * k, 0, 0), 3); foreach (var g in flags) { Down(g[0], Quaternion.Euler(0, 0, 50 * k), 3); f.Hang(g[1], g[0], Quaternion.identity); f.Hang(g[2], g[1], Quaternion.identity); } if (strings != null) foreach (var s in strings) if (s) s.gameObject.SetActive(false);
            if (t > 8) return; foreach (var (who, _, _) in crew) if (who && who.transform.parent.parent == transform) { who.transform.parent.SetParent(transform.parent.parent, true); who.Die(); }
        }
    }
}
