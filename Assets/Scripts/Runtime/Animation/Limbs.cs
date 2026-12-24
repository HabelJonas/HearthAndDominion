using System;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What someone is busy with, as far as others can see it.</summary>
    public enum Act { None, Chop, Split, Mine, Berries, Hoe, Scythe, Haul, Fish, Hammer, Butcher, Pray, Bless, Preach, Fight, Shoot, Throw, Dip, Douse, Bake, Knead, Stir, Tread, Weave, Shear }

    /// <summary>Everything the body has to know in one frame.</summary>
    public struct Mood
    {
        public float Dt, Speed, Moved, Rate; public Act Act; public string Weapon, Tool, Load;
        /// <summary>Seconds since the last blow began, seconds between two blows, and which blow it was.</summary>
        public float Blow, Interval; public int Blows;
        public float Hurt; public bool Angry, Shown, Calm, /* the bridge of a siege tower is down */ Docked; public Vector3 Focus;
    }

    /// <summary>Moves a figure. Visual only: the game itself never looks at it.</summary>
    public abstract class Limbs : MonoBehaviour
    {
        public Figure Figure { get; private set; }
        /// <summary>A tool struck something.</summary>
        public Action Struck; protected float size = 1, own, clock, dying = -1; protected GameAssets assets; bool stays; protected Player side; public Player Side { set => side = value; }

        public static Limbs For(GameAssets assets, string model, Transform visual, Player owner, int id, float scale)
        {
            var f = Figure.Make(assets, model, visual, owner); var go = f.gameObject; Limbs b = f.Find("S0") >= 0 ? go.AddComponent<Serpent>() : f.Find("Hips") >= 0 ? go.AddComponent<Person>() : f.Find("Hull") >= 0 || f.Find("Turn") >= 0 ? go.AddComponent<Engine>() : go.AddComponent<FourLegs>();
            b.Figure = f; b.assets = assets; b.size = scale; b.side = owner; b.own = Noise.Hash(id, 7, 1); b.clock = b.own * 20; b.enabled = false; b.Prepare(); return b;
        }
        protected abstract void Prepare();
        public abstract void Step(in Mood m);
        /// <summary>One moment of falling down, t in seconds.</summary>
        protected abstract void Fall(float t);

        /// <summary>From here on the body moves by itself: it falls, lies there, and sinks into the ground unless it is needed.</summary>
        public void Die(bool stay = false, bool atOnce = false) { dying = atOnce ? 9 : 0; stays = stay; enabled = !atOnce; if (atOnce) Lie(); }
        /// <summary>So many seconds the fallen lie on the field.</summary>
        public const float Lies = 26;
        /// <summary>There are too many, so this one goes now.</summary>
        public void GoUnder() { if (dying >= 0) dying = Mathf.Max(dying, Lies); }
        void Lie() { Fall(9); Figure.Commit(); }
        void Update()
        {
            if (dying < 0) { enabled = false; return; } dying += Time.deltaTime; if (dying < 2) { Fall(dying); Figure.Commit(); return; } if (stays) { Lie(); enabled = false; return; }
            if (dying > Lies) transform.parent.position += Vector3.down * (Time.deltaTime * .45f); if (dying > Lies + 3) Destroy(transform.parent.gameObject);
        }

        /// <summary>For pictures and tests: poses even when no camera looks, stops in one moment of falling, or jumps to one moment of a movement.</summary>
        public bool Always; public void Freeze() { enabled = false; Fall(dying); Figure.Commit(); } public virtual void SetRound(float t) { }

        protected static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// <summary>A thin line between two points of the world.</summary>
        protected static void Thread(Transform t, Vector3 a, Vector3 b, float thick) { var d = b - a; float l = d.magnitude; if (l < .001f) l = .001f; t.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.up, d)); var s = t.parent.lossyScale.x; t.localScale = new Vector3(thick, l, thick) / s; }
    }

    /// <summary>Deer, boars, wolves, and the horses under riders.</summary>
    public sealed class Quad
    {
        readonly Figure f; readonly int body, neck, muzzle, tail; readonly int[] up = new int[4], low = new int[4], foot = new int[4], cloth = new int[4]; readonly float leg; float phase, go, run, clock, graze, bow; readonly float own, bend; public Vector3 At { get; private set; } public Quaternion Turn { get; private set; } = Quaternion.identity;
        static readonly float[] walk = { .25f, .75f, 0, .5f }, gallop = { .48f, .62f, 0, .13f };
        public Quad(Figure figure, float own)
        {
            f = figure; this.own = own; clock = own * 30; body = f.Find("Body"); neck = f.Find("Neck"); muzzle = f.Find("Muzzle"); tail = f.Find("Tail"); string[] n = { "FL", "FR", "BL", "BR" }; for (int i = 0; i < 4; i++) { up[i] = f.Find(n[i]); low[i] = f.Find(n[i] + "2"); foot[i] = f.Find(n[i] + "3"); cloth[i] = f.Find("Cloth" + n[i]); }
            leg = f.Rest(up[0]).y - f.Rest(foot[0]).y; At = f.Rest(body); bend = f.name switch { "Boar" => 24, "Wolf" => 62, "Deer" => 98, _ => 92 };
        }
        /// <param name="calm">Nothing to fear: the head goes down to the grass now and then.</param>
        /// <param name="lunge">-1 drawn back, 1 thrown forward.</param>
        public void Step(float dt, float moved, float speed, bool calm, float lunge, float rear)
        {
            clock += dt; float pace = speed / leg; go = Mathf.MoveTowards(go, pace > .3f ? 1 : 0, dt * 6); run = Mathf.MoveTowards(run, Mathf.InverseLerp(2.4f, 5.5f, pace), dt * 3); float stride = leg * Mathf.Lerp(1.8f, 4.4f, run), on = Mathf.Lerp(.64f, .24f, run), half = stride * on * .5f; phase = (phase + moved / stride) % 1;
            float tau = Mathf.PI * 2, still = 1 - go, breath = Mathf.Sin(clock * 1.4f) * still; bool feeds = calm && go < .1f && Mathf.PerlinNoise(own * 77, clock * .12f) > .42f; graze = Mathf.MoveTowards(graze, feeds ? 1 : 0, dt * 1.1f); float g = Mathf.SmoothStep(0, 1, graze);
            float pitch = Mathf.Cos((phase - .7f) * tau) * 6.5f * run * go + Mathf.Sin(phase * tau * 2) * 1 * (1 - run) * go - rear * 34 - lunge * 4, bob = (Mathf.Cos((phase - .95f) * tau) * .055f * run - Mathf.Cos(phase * tau * 2) * .015f * (1 - run)) * leg * go; var rest = f.Rest(body);
            At = rest + new Vector3(0, (bob - .02f + breath * .003f + rear * .3f - .05f * run * go) * leg / 1.1f, lunge * .3f * leg - rear * .2f); Turn = Quaternion.Euler(pitch, 0, Mathf.Sin(phase * tau) * 1.6f * go); f.Set(body, At, Turn);
            float nod = Mathf.Sin(phase * tau * 2 + 1) * 4 * (1 - run) * go - pitch * .9f + run * go * 16 + breath * 1.5f, look = Mathf.Clamp((Mathf.PerlinNoise(own * 31 + 5, clock * .21f) - .5f) * 90, -30, 30) * still * (1 - g); bow = Mathf.Lerp(bow, g * bend, 1 - Mathf.Exp(-6 * dt)); float dip = nod + bow - lunge * (f.name == "Boar" ? 26 : -14);
            f.Hang(neck, body, Quaternion.Euler(dip, look * .6f, 0)); f.Set(muzzle, f.On(neck, f.Rest(muzzle)), Turn * Quaternion.Euler(dip * .55f + Mathf.Sin(clock * 5) * 3 * g - run * go * 8, look, 0)); f.Hang(tail, body, Quaternion.Euler(-38 * run * go - 6 * go + Mathf.Sin(clock * 2.3f) * 4, Mathf.Sin(clock * 3.1f + own * 9) * (Mathf.PerlinNoise(clock * .4f, own) > .5f ? 26 : 5) + Mathf.Sin(phase * tau) * 8 * go, 0));
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; float t = phase - Mathf.Lerp(walk[i], gallop[i], run); t -= Mathf.Floor(t); var home = f.Rest(foot[i]); float z, y; if (t < on) { z = Mathf.Lerp(half, -half, t / on); y = Mathf.Max(0, t / on - .75f) * .2f * leg; } else { float w = (t - on) / (1 - on); z = Mathf.Lerp(-half, half, w * w * (3 - 2 * w)); y = Mathf.Sin(Mathf.Pow(w, .8f) * Mathf.PI) * leg * Mathf.Lerp(.13f, .36f, run); }
                var goal = home + new Vector3(0, y * go, z * go + (front ? lunge * .25f * leg : 0)); if (front && rear > 0) goal += new Vector3(0, leg * (.75f + .12f * Mathf.Sin(clock * 9 + i * 2)) * rear, .25f * rear); var root = f.On(body, f.Rest(up[i])); f.Reach(up[i], low[i], foot[i], root, goal, front ? new Vector3(0, .2f, 1) : new Vector3(0, .2f, -1), true);
            }
            if (cloth[0] >= 0) for (int i = 0; i < 4; i++) { float way = i < 2 ? 1 : -1, flap = Mathf.Sin(clock * (3 + run * 7) + i * 1.9f) * (1 + 3 * run * go), out_ = Mathf.Max(0, Ahead(i) * way * .85f, Ahead(i ^ 1) * way * .4f); if (way < 0) out_ = Mathf.Max(out_, 16 * run * go); f.Hang(cloth[i], body, Quaternion.Euler(-way * (out_ + flap), 0, 0)); }
        }
        /// <summary>How far a leg is ahead of the body, in degrees. The great cloth of a knight's horse is pushed by it.</summary>
        float Ahead(int i) { var d = Quaternion.Inverse(Turn) * (f.At[low[i]] - f.At[up[i]]); return Mathf.Atan2(d.z, -d.y) * Mathf.Rad2Deg; }
        /// <summary>Knees give way, then it rolls onto its side.</summary>
        public void Fall(float t, float way)
        {
            float k = Mathf.Clamp01(t / .75f), roll = k * k * 86 + (t > .75f && t < 1.05f ? -5 * Mathf.Sin((t - .75f) / .3f * Mathf.PI) : 0), wide = f.name switch { "Deer" => .27f, "Wolf" => .24f, "Boar" => .38f, _ => .4f }; var rest = f.Rest(body); At = new Vector3(rest.x + way * k * .4f, Mathf.Lerp(rest.y, wide, k * k), rest.z); Turn = Quaternion.Euler(-8 * Mathf.Sin(k * Mathf.PI), 0, -way * roll); f.Set(body, At, Turn);
            f.Hang(neck, body, Quaternion.Euler(16 * k, 0, way * 14 * k)); f.Hang(muzzle, neck, Quaternion.Euler(8 * k, 0, way * 10 * k)); f.Hang(tail, body, Quaternion.Euler(-20 * k, 0, 0));
            for (int i = 0; i < 4; i++) { bool front = i < 2; float curl = .82f + .14f * Mathf.Sin(i * 2.1f + 1); var root = f.On(body, f.Rest(up[i])); var goal = root + Turn * new Vector3(0, -leg * Mathf.Lerp(1, curl, k), (front ? .28f : -.22f) * k * leg); goal.y = Mathf.Max(goal.y, .06f); f.Reach(up[i], low[i], foot[i], root, goal, Turn * new Vector3(0, .2f, front ? 1 : -1), true); if (cloth[i] >= 0) { float side = i % 2 == 0 ? 1 : -1; f.Hang(cloth[i], body, Quaternion.Euler((front ? -12 : 10) * k, 0, side == way ? way * 20 * k : 0)); } }
        }
    }

    public sealed class FourLegs : Limbs
    {
        Quad quad;
        protected override void Prepare() => quad = new Quad(Figure, own);
        public override void Step(in Mood m)
        {
            float t = m.Blow, lunge = t < .12f ? -Smooth(0, .12f, t) : t < .25f ? Mathf.Lerp(-1, 1.5f, Smooth(.12f, .25f, t)) : t < .8f ? 1.5f * (1 - Smooth(.25f, .8f, t)) : 0; if (m.Hurt < .3f) lunge -= Mathf.Sin(m.Hurt / .3f * Mathf.PI) * .5f; quad.Step(m.Dt, m.Moved / size, m.Speed / size, m.Calm, lunge, 0); if (m.Shown) Figure.Commit();
        }
        protected override void Fall(float t) => quad.Fall(t, own > .5f ? 1 : -1);
    }

    /// <summary>The lindworm: a long body that winds forward on two legs and strikes like a snake.</summary>
    public sealed class Serpent : Limbs
    {
        readonly int[] spine = new int[10]; readonly Vector3[] at = new Vector3[10]; int head, jaw; readonly int[] up = new int[2], low = new int[2], foot = new int[2]; float phase, go;
        static readonly float[] reach = { 0, 0, 0, 0, .02f, .08f, .22f, .5f, .8f, 1 };
        protected override void Prepare() { for (int i = 0; i < 10; i++) spine[i] = Figure.Find("S" + i); head = Figure.Find("Head"); jaw = Figure.Find("Jaw"); string[] n = { "FL", "FR" }; for (int i = 0; i < 2; i++) { up[i] = Figure.Find(n[i]); low[i] = Figure.Find(n[i] + "2"); foot[i] = Figure.Find(n[i] + "3"); } }
        public override void Step(in Mood m)
        {
            clock += m.Dt; float v = m.Speed / size; go = Mathf.MoveTowards(go, v > .4f ? 1 : 0, m.Dt * 4); phase += m.Moved / size / 2.6f; float t = m.Blow, tau = Mathf.PI * 2; bool fights = m.Act == Act.Fight;
            float back = t < .14f ? Smooth(0, .14f, t) : 1 - Smooth(.14f, .22f, t), hit = t < .14f ? 0 : t < .25f ? Smooth(.14f, .25f, t) : 1 - Smooth(.34f, 1, t); if (t > 1.1f && fights) back = Smooth(1.1f, 1.6f, t) * .8f; float open = Mathf.Max(back * 22, hit * 40, 5 + 4 * Mathf.Sin(clock * 1.3f)); float shudder = m.Hurt < .35f ? Mathf.Sin(m.Hurt / .35f * Mathf.PI) : 0;
            for (int i = 0; i < 10; i++)
            {
                float tailness = 1 - Mathf.Min(1, i / 6f), high = Mathf.Max(0, i - 5) / 4f; var p = Figure.Rest(spine[i]); p.x += Mathf.Sin(phase * tau - i * .85f) * go * (.1f + .5f * tailness) + Mathf.Sin(clock * 1.1f - i * .6f) * (1 - go) * (.05f + .22f * tailness) + Mathf.Sin(clock * .9f) * .16f * high * (1 - hit) + shudder * .2f * high;
                p.y += Mathf.Sin(phase * tau * 2 - i * .5f) * .03f * go + Mathf.Sin(clock * 1.7f + i * .4f) * .035f * high; p += new Vector3(0, .24f * back - .95f * hit, -.55f * back + 1.35f * hit - shudder * .25f) * reach[i]; at[i] = p;
            }
            Pose(open, Mathf.Lerp(0, 16, hit) - back * 16 - shudder * 14);
            for (int i = 0; i < 2; i++) { float w = phase + i * .5f; w -= Mathf.Floor(w); var home = Figure.Rest(foot[i]); float z = w < .6f ? Mathf.Lerp(.7f, -.7f, w / .6f) : Mathf.Lerp(-.7f, .7f, Mathf.SmoothStep(0, 1, (w - .6f) / .4f)), y = w < .6f ? 0 : Mathf.Sin((w - .6f) / .4f * Mathf.PI) * .35f; Figure.Reach(up[i], low[i], foot[i], Figure.On(spine[6], Figure.Rest(up[i])), home + new Vector3(0, y * go, z * go), new Vector3(0, .3f, -1), true); }
            if (m.Shown) Figure.Commit();
        }
        void Pose(float open, float tilt)
        {
            for (int i = 0; i < 10; i++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(9, i + 1); Figure.Set(spine[i], at[i], Quaternion.FromToRotation(Figure.Rest(spine[b]) - Figure.Rest(spine[a]), at[b] - at[a])); }
            Figure.Set(head, Figure.On(spine[9], Figure.Rest(head)), Quaternion.Slerp(Quaternion.identity, Figure.Turn[spine[9]], .45f) * Quaternion.Euler(tilt - open * .25f, 0, 0)); Figure.Hang(jaw, head, Quaternion.Euler(open, 0, 0));
        }
        protected override void Fall(float t)
        {
            float up_ = Mathf.Sin(Mathf.Clamp01(t / .5f) * Mathf.PI) * .5f, k = Mathf.Clamp01((t - .35f) / .75f); k *= k; for (int i = 0; i < 10; i++) { var p = Figure.Rest(spine[i]); float high = Mathf.Max(0, i - 5) / 4f, lie = Mathf.Min(p.y, .45f - .1f * high); p.y = Mathf.Lerp(p.y + up_ * high, lie, k); p.x += (Mathf.Sin(i * 1.1f) * .35f + high * 1.1f) * k; p.z += high * .5f * k - up_ * .5f * high; at[i] = p; }
            Pose(8 + 26 * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) + 8 * k, -20 * up_ + 6 * k); for (int i = 0; i < 2; i++) Figure.Reach(up[i], low[i], foot[i], Figure.On(spine[6], Figure.Rest(up[i])), Figure.Rest(foot[i]) + new Vector3((i == 0 ? -.45f : .45f) * k, .04f, -.3f * k), new Vector3(0, .3f, -1), true);
        }
    }
}
