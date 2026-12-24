using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Small generated meshes for loads, rings and puffs.</summary>
    public static class MeshKit
    {
        static readonly Dictionary<Color32, Mesh> boxes = new(); static readonly Dictionary<Color32, Mesh> blobs = new();

        public static Mesh BoxMesh(Color color) => Cached(boxes, color, c => Faceted("Box", c, new[] { new Vector3(-.5f, -.5f, -.5f), new(.5f, -.5f, -.5f), new(.5f, .5f, -.5f), new(-.5f, .5f, -.5f), new(-.5f, -.5f, .5f), new(.5f, -.5f, .5f), new(.5f, .5f, .5f), new(-.5f, .5f, .5f) },
            new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7, 0, 1, 5, 0, 5, 4, 3, 7, 6, 3, 6, 2, 0, 4, 7, 0, 7, 3, 1, 2, 6, 1, 6, 5 }));

        public static Mesh BlobMesh(Color color) => Cached(blobs, color, c =>
        {
            float t = 1.618f; var v = new[] { new Vector3(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0), new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t), new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1) };
            for (int i = 0; i < v.Length; i++) v[i] = v[i].normalized * (.42f + Noise.Hash(i, 3, 8) * .16f);
            return Faceted("Blob", c, v, new[] { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 });
        });

        static Mesh Cached(Dictionary<Color32, Mesh> cache, Color32 color, System.Func<Color32, Mesh> make) { if (!cache.TryGetValue(color, out var m) || !m) cache[color] = m = make(color); return m; }

        static Mesh Faceted(string name, Color32 color, Vector3[] v, int[] t)
        {
            var p = new Vector3[t.Length]; var c = new Color32[t.Length]; var k = new int[t.Length]; for (int i = 0; i < t.Length; i++) { p[i] = v[t[i]]; c[i] = color; k[i] = i; }
            var m = new Mesh { name = name, vertices = p, colors32 = c, triangles = k, hideFlags = HideFlags.DontSave }; m.RecalculateNormals(); return m;
        }

        public static GameObject Box(string name, Transform parent, Vector3 size, Color color, Material material) => Object(name, parent, BoxMesh(color), size, material);
        public static GameObject Object(string name, Transform parent, Mesh mesh, Vector3 size, Material material)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localScale = size; go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material; return go;
        }

        static readonly Dictionary<(float, float), Mesh> rings = new();
        public static Mesh Ring(float radius, float width, int n = 40)
        {
            if (rings.TryGetValue((radius, width), out var known) && known) return known;
            var v = new Vector3[n * 2]; var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v[i * 2] = d * radius; v[i * 2 + 1] = d * (radius + width); int j = (i + 1) % n;
                t[i * 6] = i * 2; t[i * 6 + 1] = j * 2; t[i * 6 + 2] = i * 2 + 1; t[i * 6 + 3] = i * 2 + 1; t[i * 6 + 4] = j * 2; t[i * 6 + 5] = j * 2 + 1;
            }
            var m = new Mesh { name = "Ring", vertices = v, triangles = t, hideFlags = HideFlags.DontSave }; m.RecalculateBounds(); return rings[(radius, width)] = m;
        }
    }

    /// <summary>Smoke from a chimney, or from a ship's stove while she lies still. Visual only.</summary>
    public sealed class Puffs : MonoBehaviour
    {
        float size, wait, rest = 1; Vector3 last;
        public static Puffs Smoke(Transform parent, Vector3 at, float size, float rest = 1) { var p = new GameObject("Smoke").AddComponent<Puffs>(); p.transform.SetParent(parent, false); p.transform.localPosition = at; p.size = size; p.rest = rest; p.wait = Random.Range(0, rest); return p; }
        void Update()
        {
            var here = transform.position; float moved = Vector3.Distance(here, last); if ((wait -= Time.deltaTime) > 0 || !Game.Current || !Game.Current.Effects) return; bool sails = moved > size * .8f; last = here; wait = Random.Range(.24f, .4f) * rest; if (sails) return; float grey = Random.Range(.86f, .97f); Game.Current.Effects.Clouds.Add(transform.position + Random.insideUnitSphere * .2f, new Vector3(-.7f, 2.1f, .3f) + Random.insideUnitSphere * .3f, size * 1.1f, size * 5, Random.Range(4f, 5.6f), new Color(grey, grey * .985f, grey * .96f), .55f, .16f);
        }
    }
}
