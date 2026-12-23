using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearthAndDominion
{
    /// <summary>Crows: a few circle over old ruins and graves. Where many have died they gather, land, and rise again when someone comes close. Only to look at, every computer has its own.</summary>
    public sealed class Crows : MonoBehaviour
    {
        sealed class Flock { public Vector3 At; public bool Home; public float Until, Next; public int Dead; public readonly List<Bird> Birds = new(); }
        sealed class Bird { public float Turn, Around, High, Speed, Phase, Here, Low, Wait, Effort; public bool Down; public Vector3 Spot, From, Place; public Quaternion Facing = Quaternion.identity; }
        const float Stay = 70, Reach = 330; readonly List<Flock> flocks = new(); readonly List<Matrix4x4> bodies = new(), left = new(), right = new(); Game game; Mesh body, wing; Matrix4x4 bodyAt, wingAt; Material paint;

        public void Setup(Game g)
        {
            game = g; paint = g.Assets.Paint; (body, bodyAt) = Shape("Crow"); (wing, wingAt) = Shape("CrowWing");
        }
        /// <summary>Some live at every ruin. Not before the first picture, because by then a loaded game knows which ruins are gone.</summary>
        void Start()
        {
            foreach (var d in game.Scenery) if (d.Model is "OldWall" or "OldTemple" or "OldGraves" or "OldBattle") { var f = new Flock { At = d.Position, Home = true, Until = float.MaxValue }; for (int i = 1 + (int)d.Turn % 3; i > 0; i--) f.Birds.Add(Hatch(1)); flocks.Add(f); }
        }
        (Mesh, Matrix4x4) Shape(string model) { var f = game.Assets.Prefab(model).GetComponentInChildren<MeshFilter>(); return (f.sharedMesh, f.transform.localToWorldMatrix); }
        /// <summary>here: 1 already circles, 0 still has to come from far away.</summary>
        static Bird Hatch(float here) => new() { Here = here, Turn = Random.value * 6.28f, Around = Random.Range(6f, 15f), High = Random.Range(8f, 16f), Speed = Random.Range(6.5f, 9f) * (Random.value < .5f ? -1 : 1), Phase = Random.value * 50, Wait = Random.Range(4f, 15f), From = Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * 130 + Vector3.up * 26 };

        /// <summary>How many crows are at a place, for sounds and tests. sitting: only those on the ground.</summary>
        public int Around(Vector3 p, float far, out Vector3 where, bool sitting = false) { int n = 0; where = p; foreach (var f in flocks) foreach (var b in f.Birds) if (Game.Flat(b.Place, p) < far && (!sitting || b.Low >= 1)) { n++; where = b.Place; } return n; }
        /// <summary>Is this the ruin some of them live at?</summary>
        public bool LiveAt(Vector3 p) => flocks.Exists(f => f.Home && f.Until > Time.time && Game.Flat(f.At, p) < 1);
        /// <summary>Their ruin is gone, so they look for another one.</summary>
        public void Leave(Vector3 at) { foreach (var f in flocks) if (f.Home && Game.Flat(f.At, at) < 1) f.Until = Time.time; }
        /// <summary>Someone has fallen here.</summary>
        public void Died(Vector3 at)
        {
            foreach (var f in flocks) if (!f.Home && f.Until > Time.time && Game.Flat(f.At, at) < 26) { f.Dead++; f.At = Vector3.Lerp(f.At, at, 1f / f.Dead); f.Until = Time.time + Stay; return; }
            flocks.Add(new Flock { At = at, Dead = 1, Until = Time.time + Stay, Next = Time.time + 5 });
        }

        void Update()
        {
            var cam = Camera.main; if (!cam || !body) return; float dt = Time.deltaTime, now = Time.time; var eye = cam.transform.position; bodies.Clear(); left.Clear(); right.Clear();
            for (int i = flocks.Count - 1; i >= 0; i--)
            {
                var f = flocks[i]; bool over = f.Until < now, seen = (f.At - eye).sqrMagnitude < Reach * Reach && (f.Home ? game.Fog.IsExplored(f.At) : game.Fog.IsVisible(f.At)); if (over && (!seen || f.Birds.Count == 0)) { flocks.RemoveAt(i); continue; } if (!seen) continue;
                if (!f.Home && !over && f.Dead > 2 && now > f.Next && f.Birds.Count < Mathf.Min(1 + f.Dead, 11)) { f.Next = now + Random.Range(.4f, 1.5f); f.Birds.Add(Hatch(0)); }
                for (int k = f.Birds.Count - 1; k >= 0; k--) if (!Fly(f, f.Birds[k], over, dt, now)) f.Birds.RemoveAt(k);
            }
            if (bodies.Count == 0) return; var look = new RenderParams(paint) { worldBounds = new Bounds(eye, Vector3.one * Reach * 2.4f), shadowCastingMode = ShadowCastingMode.On, receiveShadows = true };
            Graphics.RenderMeshInstanced(look, body, 0, bodies); Graphics.RenderMeshInstanced(look, wing, 0, left); Graphics.RenderMeshInstanced(look, wing, 0, right);
        }

        /// <summary>One bird moves on. False when it is gone.</summary>
        bool Fly(Flock f, Bird b, bool leaves, float dt, float now)
        {
            b.Here = Mathf.MoveTowards(b.Here, leaves ? 0 : 1, dt / 9); if (leaves && b.Here <= 0) return false; b.Turn += b.Speed * dt / b.Around;
            if ((b.Wait -= dt) < 0) { b.Down = !b.Down && b.Here >= 1 && Spot(f, b); b.Wait = Random.Range(8f, 22f); } if (b.Down && (leaves || (Time.frameCount + (int)b.Phase) % 9 == 0 && Disturbed(b.Spot))) { b.Down = false; b.Wait = Random.Range(8f, 22f); }
            b.Low = Mathf.MoveTowards(b.Low, b.Down ? 1 : 0, dt / 2.6f); bool sits = b.Low >= 1; var sky = f.At + new Vector3(Mathf.Cos(b.Turn) * b.Around, b.High + Mathf.Sin(now * .6f + b.Phase) * 1.3f, Mathf.Sin(b.Turn) * b.Around);
            var p = Vector3.Lerp(sky, b.Spot, Mathf.SmoothStep(0, 1, b.Low)) + b.From * (1 - Mathf.SmoothStep(0, 1, b.Here)); var step = p - b.Place; bool fresh = b.Place == default; b.Place = p; if (fresh) return true;
            if (sits) { float yaw = b.Facing.eulerAngles.y + Mathf.Sin(now * .5f + b.Phase) * 20 * dt; b.Facing = Quaternion.Slerp(b.Facing, Quaternion.Euler(Mathf.Max(0, Mathf.Sin(now * 2.3f + b.Phase)) * 38 - 12, yaw, 0), Mathf.Min(1, dt * 7)); }
            else if (step.sqrMagnitude > 1e-7f) { step.y *= .6f; b.Facing = Quaternion.Slerp(b.Facing, Quaternion.LookRotation(step) * Quaternion.Euler(0, 0, Mathf.Sign(b.Speed) * 24 * (1 - b.Low) * b.Here), Mathf.Min(1, dt * 7)); }
            bool glides = b.Low <= 0 && b.Here >= 1 && Mathf.PerlinNoise(now * .27f, b.Phase) > .46f; b.Effort = Mathf.MoveTowards(b.Effort, glides ? .06f : .72f, dt * 1.6f); float flap = sits ? -58 : (.16f + Mathf.Sin(now * 10.5f + b.Phase * 7) * b.Effort) * Mathf.Rad2Deg, back = sits ? 66 : 8;
            var m = Matrix4x4.TRS(p, b.Facing, Vector3.one * 1.1f); float w = sits ? .5f : 1; bodies.Add(m * bodyAt); left.Add(m * Matrix4x4.TRS(new Vector3(-.07f, .05f, .05f), Quaternion.Euler(0, -back, -flap), Vector3.one * w) * wingAt); right.Add(m * Matrix4x4.TRS(new Vector3(.07f, .05f, .05f), Quaternion.Euler(0, back, flap), new Vector3(-w, w, w)) * wingAt); return true;
        }
        bool Spot(Flock f, Bird b) { var d = Random.insideUnitCircle * (f.Home ? 7 : 9); var p = game.Map.OnGround(f.At + new Vector3(d.x, 0, d.y)); if (p.y < .5f || Disturbed(p)) return false; b.Spot = p + Vector3.up * .2f; return true; }
        /// <summary>Someone alive is too close.</summary>
        bool Disturbed(Vector3 p) { foreach (var q in game.Players) if (Close(q, p)) return true; return Close(game.Wild, p); }
        static bool Close(Player q, Vector3 p) { foreach (var e in q.Entities) if (e is Unit { Present: true, Alive: true } u && Game.Flat(u.transform.position, p) < 9) return true; return false; }
    }
}
