using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Chips, splashes and falling trees. Visual only.</summary>
    public sealed class Effects : MonoBehaviour
    {
        struct Bit { public Transform Body; public Vector3 Speed; public float Age, Size; public bool Light; }
        readonly Bit[] bits = new Bit[420]; int next; Material material;

        public void Setup(Material paint, Material cloud) { material = paint; Clouds = gameObject.AddComponent<Clouds>(); Clouds.Setup(cloud); for (int i = 0; i < bits.Length; i++) { bits[i].Body = MeshKit.Object("Bit", transform, MeshKit.BoxMesh(Color.white), Vector3.zero, material).transform; bits[i].Age = 9; } }

        public void Burst(Vector3 at, Color color, int count, float speed)
        {
            var mesh = MeshKit.BoxMesh(color);
            for (int i = 0; i < count; i++)
            {
                ref var b = ref bits[next]; next = (next + 1) % bits.Length; b.Body.GetComponent<MeshFilter>().sharedMesh = mesh; b.Body.SetPositionAndRotation(at, Random.rotation); b.Age = 0; b.Light = false; b.Size = Random.Range(.12f, .3f); var d = Random.insideUnitSphere; d.y = Mathf.Abs(d.y) + .5f; b.Speed = d * speed;
            }
        }

        /// <summary>Small lights that float upwards: prayer, healing and preaching.</summary>
        public void Rise(Vector3 at, Color color, int count)
        {
            var mesh = MeshKit.BoxMesh(color); for (int i = 0; i < count; i++) { ref var b = ref bits[next]; next = (next + 1) % bits.Length; b.Body.GetComponent<MeshFilter>().sharedMesh = mesh; b.Body.SetPositionAndRotation(at + Random.insideUnitSphere * .9f, Random.rotation); b.Age = 0; b.Size = Random.Range(.12f, .22f); b.Speed = Vector3.up * Random.Range(1.6f, 2.8f); b.Light = true; }
        }
        /// <summary>Small bright splinters from iron on stone.</summary>
        public void Sparks(Vector3 at, int count) { for (int i = 0; i < count; i++) { ref var b = ref bits[next]; next = (next + 1) % bits.Length; b.Body.GetComponent<MeshFilter>().sharedMesh = MeshKit.BoxMesh(new Color(1, .86f, .42f)); b.Body.SetPositionAndRotation(at, Random.rotation); b.Age = .45f; b.Light = false; b.Size = Random.Range(.07f, .13f); var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); b.Speed = d * Random.Range(5f, 9f); } }
        /// <summary>Clouds of dust that swell and vanish.</summary>
        public void Dust(Vector3 at, float around, int count, float size, Color? color = null)
        {
            var c = color ?? new Color(.80f, .74f, .64f); for (int i = 0; i < count; i++) { var d = Random.insideUnitCircle; float s = size * Random.Range(.7f, 1.25f); Clouds.Add(at + new Vector3(d.x * around, Random.value * size * .4f, d.y * around), new Vector3(d.x, Random.Range(.35f, .8f), d.y) * size * 1.3f, s * .6f, s * 2.3f, Random.Range(.9f, 1.7f), c, .62f); }
        }
        readonly List<(Transform flame, float age, float size)> fires = new(); readonly Stack<Transform> cold = new();
        /// <summary>A puddle of fire that burns for a moment.</summary>
        public void Blaze(Vector3 at, float around) { Burst(at, new Color(1, .62f, .16f), 10, 6); for (int i = 0; i < 5; i++) { var d = Random.insideUnitCircle * around; var f = cold.Count > 0 ? cold.Pop() : Game.Current.Assets.Spawn("Flame", transform).transform; f.gameObject.SetActive(true); f.position = at + new Vector3(d.x, -.4f, d.y); f.localScale = Vector3.zero; fires.Add((f, -i * .05f, Random.Range(1.1f, 2))); Clouds.Add(at + new Vector3(d.x, .8f, d.y), new Vector3(0, 2.2f, 0), .7f, 2.2f, Random.Range(.9f, 1.5f), new Color(.24f, .21f, .2f), .5f); } }
        /// <summary>White steam where water meets fire.</summary>
        public void Steam(Vector3 at, float size) { for (int i = 0; i < 3; i++) Clouds.Add(at + Random.insideUnitSphere * .5f, new Vector3(.6f, Random.Range(1.6f, 2.8f), .2f), .5f * size, 1.9f * size, Random.Range(.9f, 1.6f), new Color(.93f, .95f, .97f), .6f, .8f); }
        /// <summary>A bucket of water flies in an arc into the flames.</summary>
        public void Pour(Vector3 from, Vector3 to)
        {
            const float time = .42f; var v = (to - from) / time + Vector3.up * (8 * time); for (int i = 0; i < 14; i++) { ref var b = ref bits[next]; next = (next + 1) % bits.Length; b.Body.GetComponent<MeshFilter>().sharedMesh = MeshKit.BoxMesh(i % 3 == 0 ? new Color(.86f, .96f, 1) : new Color(.38f, .76f, .93f)); b.Body.SetPositionAndRotation(from + Random.insideUnitSphere * .15f, Random.rotation); b.Age = .3f; b.Light = false; b.Size = Random.Range(.16f, .34f); b.Speed = v * Random.Range(.82f, 1.08f) + Random.insideUnitSphere * 1.1f; }
            for (int i = 0; i < 3; i++) Clouds.Add(from, v * (.55f + .15f * i), .2f, .9f, .45f, new Color(.8f, .94f, 1), .5f, .2f); wet.Add((to, 0));
        }
        readonly List<(Vector3 at, float age)> wet = new();
        void MoveWater(float dt) { for (int i = wet.Count - 1; i >= 0; i--) { var (at, age) = wet[i]; age += dt; wet[i] = (at, age); if (age < .38f) continue; Steam(at, 1.1f); wet.RemoveAt(i); } }
        void MoveFires(float dt) { for (int i = fires.Count - 1; i >= 0; i--) { var (f, age, size) = fires[i]; age += dt; fires[i] = (f, age, size); f.localScale = Vector3.one * (size * Mathf.Clamp01(age * 6) * Mathf.Clamp01((1.5f - age) * 1.6f) * (1 + .2f * Mathf.Sin(age * 24 + i))); if (age < 1.5f) continue; f.gameObject.SetActive(false); cold.Push(f); fires.RemoveAt(i); } }
        /// <summary>Water that flies up from a bow, an oar or a blow.</summary>
        public void Spray(Vector3 at, Vector3 speed, float size) => Clouds.Add(at, speed, size * .4f, size * 1.9f, Random.Range(.6f, 1.1f), new Color(.95f, .98f, 1), .7f, 1.6f);
        public Clouds Clouds { get; private set; }

        readonly List<(LineRenderer line, float age, float start)> bolts = new();
        public void Lightning(Vector3 at, int count, float radius, bool visible)
        {
            if (!visible) return; for (int i = 0; i < count; i++)
            {
                var p = at + (i == 0 ? Vector3.zero : new Vector3(Random.Range(-1f, 1f), 0, Random.Range(-1f, 1f)) * radius * .8f); var line = new GameObject("Lightning").AddComponent<LineRenderer>(); line.transform.SetParent(transform, false); line.sharedMaterial = Glow; line.startColor = line.endColor = new Color(1, 1, .75f); line.startWidth = 1.1f; line.endWidth = .35f; line.positionCount = 9; line.enabled = false; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                for (int k = 0; k < 9; k++) line.SetPosition(k, p + Vector3.up * (70 - k * 8.7f) + (k == 8 ? Vector3.zero : new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)))); bolts.Add((line, 0, i * .14f)); Burst(p + Vector3.up, new Color(1, .95f, .6f), 10, 9);
            }
        }
        /// <summary>Unlit vertex colours, also used by the health bars.</summary>
        public Material Glow;
        void MoveBolts(float dt) { for (int i = bolts.Count - 1; i >= 0; i--) { var (l, age, start) = bolts[i]; age += dt; bolts[i] = (l, age, start); l.enabled = age > start && (age - start < .09f || age - start is > .14f and < .3f); if (age - start < .35f) continue; Destroy(l.gameObject); bolts.RemoveAt(i); } }

        // ---------- sinking ships and collapsing buildings ----------
        readonly List<(Transform body, float age, float speed, float tilt, GameObject rubble)> sinking = new();
        public void Sink(Transform ship) { ship.SetParent(transform, true); sinking.Add((ship, 0, 1.6f, 9, null)); Burst(ship.position + Vector3.up * 3, new Color(.85f, .95f, 1), 26, 8); }
        /// <summary>Somebody goes under in deep water.</summary>
        public void Drown(Transform body) { body.SetParent(transform, true); sinking.Add((body, 0, .9f, 16, null)); var at = body.position; at.y = .2f; Burst(at, new Color(.88f, .96f, 1), 16, 6); for (int i = 0; i < 5; i++) Spray(at + new Vector3(Random.Range(-.8f, .8f), .2f, Random.Range(-.8f, .8f)), new Vector3(Random.Range(-.8f, .8f), Random.Range(1.5f, 3), Random.Range(-.8f, .8f)), .8f); }
        const float RubbleStays = 150; readonly List<(Transform house, Renderer[] walls, GameObject rubble, float age)> ruins = new(); MaterialPropertyBlock ruin; static readonly int RuinId = Shader.PropertyToID("_Ruin");
        /// <summary>The building breaks apart into its stones and beams, and only rubble is left.</summary>
        public void Collapse(Transform house, Transform model, GameObject rubble, float wide) { house.SetParent(transform, true); foreach (Transform c in house) if (c != model) Destroy(c.gameObject); ruins.Add((house, model.GetComponentsInChildren<Renderer>(), rubble, 0)); Dust(house.position + Vector3.up, wide * .8f, 26, wide * .55f); Burst(house.position + Vector3.up * 3, new Color(.8f, .75f, .68f), 30, 10); }
        /// <summary>A new house is built where the rubble lies.</summary>
        public void Tidy(System.Predicate<Vector3> inTheWay) { foreach (var r in ruins) if (r.rubble && inTheWay(r.rubble.transform.position)) Destroy(r.rubble); }
        /// <summary>What has fallen smoulders for a while.</summary>
        void Smoulder(Transform rubble, float age, float dt)
        {
            if (age is < 3 or > 100 || Random.value > dt * 1.3f * (1.1f - age / 100) || !Game.Current.Fog.IsVisible(rubble.position)) return; var d = Random.insideUnitSphere * 2.2f; float dark = Random.Range(.20f, .36f);
            Clouds.Add(rubble.TransformPoint(new Vector3(d.x, .5f, d.z)), new Vector3(.9f, Random.Range(1.3f, 2.1f), .3f), .5f, 2.7f, Random.Range(3.5f, 5.5f), new Color(dark * 1.04f, dark, dark * .97f), .55f, .25f);
        }
        void MoveRuins(float dt)
        {
            ruin ??= new MaterialPropertyBlock(); for (int i = ruins.Count - 1; i >= 0; i--)
            {
                var (house, walls, rubble, age) = ruins[i]; age += dt; if (house) { foreach (var w in walls) if (w) { w.GetPropertyBlock(ruin); ruin.SetFloat(RuinId, age); w.SetPropertyBlock(ruin); } if (age > 5.2f) { Destroy(house.gameObject); house = null; } } if (rubble) { float s = Mathf.SmoothStep(0, 1, (age - .5f) / 1.2f); if (age < 2) rubble.transform.localScale = new Vector3(rubble.transform.localScale.x, Mathf.Max(.01f, s * 1.2f), rubble.transform.localScale.z); if (age > RubbleStays) rubble.transform.position += Vector3.down * dt * .3f; Smoulder(rubble.transform, age, dt); }
                ruins[i] = (house, walls, rubble, age); if (rubble && age < RubbleStays + 10 || age < 6) continue; if (rubble) Destroy(rubble); ruins.RemoveAt(i);
            }
        }
        void MoveSinking(float dt)
        {
            for (int i = sinking.Count - 1; i >= 0; i--)
            {
                var (body, age, speed, tilt, rubble) = sinking[i]; age += dt; if (body) { body.position += Vector3.down * speed * dt; body.Rotate(tilt * dt, 0, tilt * .6f * dt); if (age > (rubble ? 2.5f : 7)) { Destroy(body.gameObject); body = null; } }
                if (rubble && age > 40) rubble.transform.position += Vector3.down * dt * .3f; sinking[i] = (body, age, speed, tilt, rubble); if (body || (rubble && age < 50)) continue; if (rubble) Destroy(rubble); sinking.RemoveAt(i);
            }
        }

        readonly List<(Transform body, Vector3 from, Vector3 to, float age, float length)> tossed = new();
        /// <summary>A bundle that is thrown from hand to hand, from the ship to the pier.</summary>
        public void Toss(Vector3 from, Vector3 to, string model) { var g = Game.Current.Assets.Spawn(model, transform).transform; g.position = from; g.localScale = Vector3.one * 1.7f; float length = Mathf.Clamp(Vector3.Distance(from, to) / 26, .7f, 1.8f); tossed.Add((g, from, to, 0, length)); Sounds.Stored(model, to, length); }
        void MoveTossed(float dt)
        {
            for (int i = tossed.Count - 1; i >= 0; i--) { var (g, a, b, age, length) = tossed[i]; age += dt; float k = Mathf.Clamp01(age / length); g.position = Vector3.Lerp(a, b, k) + Vector3.up * (Vector3.Distance(a, b) * .9f * k * (1 - k)); g.Rotate(60 * dt, 140 * dt, 0); tossed[i] = (g, a, b, age, length); if (k < 1) continue; Burst(b, new Color(.86f, .78f, .62f), 4, 2.5f); Destroy(g.gameObject); tossed.RemoveAt(i); }
        }

        readonly Queue<Limbs> dead = new();
        /// <summary>Someone who has fallen lies there for a while. After a great slaughter the first ones go earlier.</summary>
        public void Fell(Unit u) { var body = u.GiveBody(); u.Visual.SetParent(transform, true); if (!body) { Destroy(u.Visual.gameObject); return; } body.Die(); dead.Enqueue(body); while (dead.Count > 60 || dead.Count > 0 && !dead.Peek()) { var first = dead.Dequeue(); if (first) first.GoUnder(); } }

        void Update()
        {
            float dt = Time.deltaTime; MoveSinking(dt); MoveBolts(dt); MoveTossed(dt); MoveRuins(dt); MoveFires(dt); MoveWater(dt);
            for (int i = 0; i < bits.Length; i++)
            {
                ref var b = ref bits[i]; if (b.Age > 1) continue; b.Age += dt * 1.3f;
                if (!b.Light) b.Speed.y -= 16 * dt; b.Body.position += b.Speed * dt; b.Body.Rotate(300 * dt, 200 * dt, 0); b.Body.localScale = Vector3.one * (b.Age >= 1 ? 0 : b.Size * (1 - b.Age * b.Age));
            }
        }
    }
}
