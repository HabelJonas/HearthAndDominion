using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>The rows of a farm. Farmers walk along them: they sow and hoe, the grain grows and turns golden, and then they mow it.</summary>
    public sealed partial class Field : MonoBehaviour
    {
        const float Ripe = .8f, GrowSeconds = 62, Step = 1.05f;
        struct Plant { public Vector3 At; public float Grown, Dice; public bool Cut, Sheaf; }
        sealed class Farmer { public int Place, Way = 1; public float Left = -1; }
        Plant[] plants; [Unsaved] readonly int[] first = new int[9]; readonly Dictionary<Villager, Farmer> farmers = new(); [Unsaved] Matrix4x4[] green, gold, bound; [Unsaved] int greens, golds, bounds; [Unsaved] float redraw; Building farm; Material paint, straw; Mesh low, high, sheaf; [Unsaved] Matrix4x4 lowAt, highAt, sheafAt;

        public void Setup(Building b, GameAssets assets)
        {
            farm = b; var list = new List<Plant>(); for (int row = 0; row < 8; row++) { first[row] = list.Count; float z = 5.7f - 1.42f * row, from = row < 5 ? -7.2f : -1.9f; for (float x = from; x < 7.5f; x += Step) { if (row == 7 && Mathf.Abs(x - 5.4f) < 1.2f || row == 7 && b.Owner.Civ.Kind == CivKind.Greeks) continue; float d = Noise.Hash(row, (int)(x * 9), 5); list.Add(new Plant { At = new Vector3(x + (d - .5f) * .2f, .28f, z), Dice = d, Grown = .1f + d * .22f }); } } first[8] = list.Count; plants = list.ToArray();
            green = new Matrix4x4[plants.Length]; gold = new Matrix4x4[plants.Length]; bound = new Matrix4x4[plants.Length]; paint = new Material(assets.Foliage) { hideFlags = HideFlags.DontSave }; paint.SetFloat("_Sway", 11); straw = assets.Paint; Take("CropGreen", out low, out lowAt); Take("CropRipe", out high, out highAt); Take("Sheaf", out sheaf, out sheafAt); Draw();
            void Take(string model, out Mesh m, out Matrix4x4 at) { var f = assets.Prefab(model).GetComponentInChildren<MeshFilter>(); m = f.sharedMesh; at = f.transform.localToWorldMatrix; }
        }
        void OnDestroy() { if (paint) Destroy(paint); }

        /// <summary>In winter the field is mown and lies under the snow. In spring it is sown again.</summary>
        public bool Rests { get; private set; }
        public void Rest(bool on) { if (Rests == on) return; Rests = on; for (int i = 0; i < plants.Length; i++) { ref var p = ref plants[i]; p.Cut = on; p.Sheaf = on && p.Dice > .86f; p.Grown = on ? 0 : .04f + p.Dice * .1f; } farmers.Clear(); redraw = 0; }

        public void Grow(float dt) { for (int i = 0; i < plants.Length; i++) if (!plants[i].Cut && plants[i].Grown < 1) plants[i].Grown = Mathf.Min(1, plants[i].Grown + dt / GrowSeconds * (.8f + plants[i].Dice * .4f)); }

        Farmer Of(Villager v, int slot) { if (!farmers.TryGetValue(v, out var f)) farmers[v] = f = new Farmer { Place = -1 }; if (f.Place < 0) { float near = 1e9f; for (int i = first[slot * 2]; i < first[slot * 2 + 2]; i++) { float d = Game.Flat(farm.transform.TransformPoint(plants[i].At), v.transform.position); if (d < near) { near = d; f.Place = i; } } } return f; }
        public void Leave(Villager v) => farmers.Remove(v);

        /// <summary>One moment of work. Tells where to stand and look, and whether the grain there is mown or the soil is hoed.</summary>
        public void Work(Villager v, int slot, float dt, out Vector3 stand, out Vector3 look, out bool mows)
        {
            var f = Of(v, slot); int a = first[slot * 2], mid = first[slot * 2 + 1], b = first[slot * 2 + 2]; bool back = f.Place >= mid; float dir = back ? -1 : 1; ref var p = ref plants[Mathf.Clamp(f.Place, a, b - 1)]; mows = f.Left > 0 ? f.Way < 0 : p.Grown >= Ripe && !p.Cut; stand = farm.transform.TransformPoint(p.At - new Vector3(dir * 1.35f, 0, 0)); look = farm.transform.TransformPoint(p.At);
            if (Game.Flat(v.transform.position, stand) > .25f) return; if (f.Left <= 0) { f.Way = mows ? -1 : 1; f.Left = mows ? 1.9f : 1.5f; } f.Left -= dt; if (f.Left > 0) return;
            if (mows) { p.Cut = true; p.Grown = 0; p.Sheaf = p.Dice > .8f; } else if (p.Cut) { p.Cut = p.Sheaf = false; p.Grown = .04f; } redraw = 0; v.Told?.Till(farm, f.Place, p.Cut, p.Sheaf);
            f.Place = back ? f.Place - 1 < mid ? a : f.Place - 1 : f.Place + 1 >= mid ? b - 1 : f.Place + 1; // up one row and down the other
        }

        void Draw()
        {
            greens = golds = bounds = 0; var m = transform.localToWorldMatrix; foreach (var p in plants)
            {
                var turn = Quaternion.Euler(0, p.Dice * 360, 0); if (p.Sheaf) bound[bounds++] = m * Matrix4x4.TRS(p.At + new Vector3(0, -.05f, .5f), turn, Vector3.one * 1.1f) * sheafAt; if (p.Cut) continue;
                if (p.Grown < Ripe) green[greens++] = m * Matrix4x4.TRS(p.At, turn, new Vector3(1, .16f + p.Grown * 1.25f, 1) * (.85f + p.Dice * .25f)) * lowAt; else gold[golds++] = m * Matrix4x4.TRS(p.At, turn, new Vector3(1, .7f + (p.Grown - Ripe) * 1.5f, 1) * (.95f + p.Dice * .2f)) * highAt;
            }
        }
        void Update()
        {
            if (!farm || !farm.Shown) return; if ((redraw -= Time.deltaTime) <= 0) { redraw = .4f; Draw(); } var b = new Bounds(transform.position + Vector3.up, new Vector3(26, 6, 26)); Put(low, paint, green, greens); Put(high, paint, gold, golds); Put(sheaf, straw, bound, bounds);
            void Put(Mesh mesh, Material mat, Matrix4x4[] at, int n) { if (n > 0) Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = b, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true }, mesh, 0, at, n); }
        }
    }
}
