using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Sails that fill and are furled, flags in the wind, oars that row together, and the foam a ship draws through the sea.</summary>
    public sealed class Rigging : MonoBehaviour
    {
        struct Oar { public int Bone; public float Side, Late; }
        Figure figure; int hull; readonly List<int> sails = new(); readonly List<int[]> flags = new(); readonly List<Oar> oars = new(); float set = 1, row, own, clock, oarsOut; Ship ship; Foam foam; float spray, beam;

        public static Rigging Make(Ship ship, Transform visual, float scale, float beam, float bow)
        {
            var game = Game.Current; var f = Figure.Make(game.Assets, ship.Info.Model, visual, ship.Owner); f.CarriesSnow(); var r = f.gameObject.AddComponent<Rigging>(); r.figure = f; r.ship = ship; r.beam = beam; r.own = Noise.Hash(ship.Id, 5, 2); r.clock = r.own * 20; r.hull = f.Find("Hull"); r.enabled = false;
            for (int i = 0; f.Find("Sail" + i) is >= 0 and var s; i++) r.sails.Add(s); for (int i = 0; f.Find("Flag" + i + "a") is >= 0 and var a; i++) r.flags.Add(new[] { a, f.Find("Flag" + i + "b"), f.Find("Flag" + i + "c") });
            for (int i = 0; i < 20; i++) foreach (string s in new[] { "L", "R" }) if (f.Find("Oar" + i + s) is >= 0 and var o) r.oars.Add(new Oar { Bone = o, Side = s == "R" ? 1 : -1, Late = i * .035f }); r.foam = Foam.Make(game, beam, bow); return r;
        }
        void OnDestroy() { if (foam) foam.Leave(); }

        public void Step(float dt, float speed, float way, float turn, bool shown)
        {
            clock += dt; if (foam) foam.Trail(ship.transform, speed, shown); set = Mathf.MoveTowards(set, speed > .6f || ship.IsMoving ? 1 : 0, dt * .45f); if (!shown || !figure.Skin.isVisible) return; float s = Mathf.SmoothStep(0, 1, set), gust = Mathf.PerlinNoise(clock * .35f, own * 50);
            for (int i = 0; i < sails.Count; i++) { float flap = Mathf.Sin(clock * 2.1f + i) * .035f + Mathf.Sin(clock * 5.3f + i * 2) * .02f; figure.Size(sails[i], new Vector3(Mathf.Lerp(.96f, 1, s), Mathf.Lerp(.16f, 1, s), Mathf.Lerp(.4f, .72f + .42f * Mathf.Max(way, .25f) + gust * .16f + flap, s))); figure.Set(sails[i], figure.Rest(sails[i]), Quaternion.Euler(0, Mathf.Clamp(turn * .35f, -10, 10) + Mathf.Sin(clock * .7f + i) * 1.2f, 0)); }
            foreach (var f in flags) { float w = clock * 5.2f + f[0]; figure.Set(f[0], figure.Rest(f[0]), Quaternion.Euler(Mathf.Sin(w * .6f) * 5, Mathf.Sin(w) * 16 + Mathf.Sin(clock * .6f) * 10, 0)); figure.Hang(f[1], f[0], Quaternion.Euler(0, Mathf.Sin(w - 1.1f) * 24, 0)); figure.Hang(f[2], f[1], Quaternion.Euler(0, Mathf.Sin(w - 2.2f) * 30, 0)); }
            if (oars.Count > 0)
            {
                oarsOut = Mathf.MoveTowards(oarsOut, speed > 1 || ship.IsMoving ? 1 : 0, dt); row += dt * (.42f + .045f * speed); foreach (var o in oars)
                {
                    float t = (row - o.Late) % 1, yaw, lift; if (t < .52f) { float k = t / .52f; yaw = Mathf.Lerp(-27, 27, Mathf.SmoothStep(0, 1, k)); lift = -5 * Mathf.Sin(k * Mathf.PI); } else { float k = (t - .52f) / .48f; yaw = Mathf.Lerp(27, -27, Mathf.SmoothStep(0, 1, k)); lift = 15 * Mathf.Sin(k * Mathf.PI); }
                    yaw = Mathf.Lerp(30, yaw, oarsOut); lift = Mathf.Lerp(13 + Mathf.Sin(clock + o.Late * 9) * 1.5f, lift, oarsOut); figure.Set(o.Bone, figure.Rest(o.Bone), Quaternion.Euler(0, yaw * o.Side, lift * o.Side));
                }
            }
            if (speed > 5 && (spray -= dt) < 0) { spray = .16f; var p = ship.transform.TransformPoint(new Vector3(Random.Range(-1f, 1f), .5f, foam.Bow - 1)); float way1 = Random.value < .5f ? -1 : 1; Game.Current.Effects.Spray(p, ship.transform.right * (way1 * Random.Range(1.4f, 2.8f)) + ship.transform.forward * speed * .4f + Vector3.up * Random.Range(1.2f, 2.4f), beam * .28f); }
            figure.Commit();
        }
    }

    /// <summary>The wake: a ribbon of foam that starts at the bow, spreads and fades on the open sea.</summary>
    public sealed class Foam : MonoBehaviour
    {
        const int Most = 64; const float Life = 10, Every = 1.7f; struct Mark { public Vector3 At, Side; public float Age, Strong, Sailed; }
        readonly List<Mark> marks = new(); Mesh mesh; MeshRenderer body; float beam, sailed; bool left; Vector3 last; Vector3[] v; Vector4[] uv; public float Bow { get; private set; }
        public static Foam Make(Game game, float beam, float bow)
        {
            var g = new GameObject("Wake"); g.transform.SetParent(game.transform, false); var f = g.AddComponent<Foam>(); f.beam = beam; f.Bow = bow; f.mesh = new Mesh { name = "Wake", hideFlags = HideFlags.DontSave }; f.mesh.MarkDynamic(); g.AddComponent<MeshFilter>().sharedMesh = f.mesh; f.body = g.AddComponent<MeshRenderer>(); f.body.sharedMaterial = game.Assets.Wake; f.body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.v = new Vector3[(Most + 1) * 5]; f.uv = new Vector4[f.v.Length]; var t = new int[Most * 24]; int n = 0; for (int i = 0; i < Most; i++) for (int k = 0; k < 4; k++) { int a = i * 5 + k; t[n++] = a; t[n++] = a + 5; t[n++] = a + 1; t[n++] = a + 1; t[n++] = a + 5; t[n++] = a + 6; } f.mesh.vertices = f.v; f.mesh.triangles = t; return f;
        }
        /// <summary>The ship is gone, the foam fades by itself.</summary>
        public void Leave() => left = true;
        void OnDestroy() { if (mesh) Destroy(mesh); }

        public void Trail(Transform ship, float speed, bool shown)
        {
            var p = ship.position + ship.forward * Bow; p.y = 0; float moved = Vector3.Distance(p, last); if (moved > 12) { marks.Clear(); last = p; return; } if (!shown) { last = p; return; } if (moved < Every || speed < .7f) return;
            sailed += moved; last = p; marks.Insert(0, new Mark { At = p, Side = ship.right, Strong = Mathf.Clamp01((speed - .5f) / 6), Sailed = sailed }); if (marks.Count > Most) marks.RemoveAt(marks.Count - 1);
        }
        void LateUpdate()
        {
            float dt = Time.deltaTime; for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.Age += dt; marks[i] = m; if (m.Age > Life) marks.RemoveAt(i); } body.enabled = marks.Count > 1; if (marks.Count < 2) { if (left) Destroy(gameObject); return; }
            // the arms open like a V, and the oldest end runs out softly
            var b = new Bounds(marks[0].At, Vector3.one); for (int i = 0; i <= Most; i++) { var m = marks[Mathf.Min(i, marks.Count - 1)]; float w = beam * Mathf.Lerp(.35f, 1.15f, Mathf.Clamp01(m.Age * 1.2f)) + Mathf.Pow(m.Age, .85f) * 2.1f, end = Mathf.Clamp01((marks.Count - 1 - i) / 9f); b.Encapsulate(m.At); for (int k = 0; k < 5; k++) { float x = k * .5f - 1; v[i * 5 + k] = m.At + m.Side * (x * w); uv[i * 5 + k] = new Vector4(x, m.Age / Life, m.Strong * Mathf.Clamp01(m.Age * 4) * end, m.Sailed); } }
            b.Expand(20); mesh.vertices = v; mesh.SetUVs(0, uv); mesh.bounds = b;
        }
    }
}
