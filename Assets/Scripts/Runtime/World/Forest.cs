using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Draws thousands of trees, bushes and rocks in large groups. Only what someone works on becomes an object of its own.</summary>
    public sealed class Forest : MonoBehaviour
    {
        const int Most = 511;
        sealed class Sort { public Mesh Mesh, Wood; public Material Material; public Matrix4x4 Local; public float High, Wide, Tile; public bool Shadows; }
        sealed class Group { public Sort Sort; public readonly List<Matrix4x4> At = new(); public readonly List<int> Handles = new(); public Bounds Bounds; }
        GameAssets assets; readonly Dictionary<string, Sort> sorts = new(); readonly Dictionary<(Sort, int), Group> groups = new(); readonly List<Group> all = new(); readonly List<(Group group, int place)> handles = new(); readonly Stack<int> free = new(); readonly Plane[] planes = new Plane[6];
        /// <summary>For the debug display.</summary>
        public int Count { get; private set; } public int Drawn { get; private set; } public int Calls { get; private set; }

        Material falls, withers, wood, stone;
        public void Setup(GameAssets a) { assets = a; falls = Sheds(1); withers = Sheds(.5f); wood = Sheds(.2f); stone = new Material(a.Paint) { hideFlags = HideFlags.DontSave }; stone.SetFloat("_Snowy", 1); Material Sheds(float turns) { var m = new Material(a.Foliage) { hideFlags = HideFlags.DontSave }; m.SetFloat("_Turns", turns); return m; } }
        void OnDestroy() { foreach (var m in new[] { falls, withers, wood, stone }) if (m) Destroy(m); }
        /// <summary>What is left of this plant in winter: its trunk and its bare branches.</summary>
        public static string Bare(string model) => model + "Bare";
        /// <summary>Paints a single plant or stone the way the seasons want it. Bare: it only shows when the leaves fall.</summary>
        public void Paint(GameObject thing, string model, bool bare = false) { bool plant = bare || PaintOf(model) != stone; foreach (var r in thing.GetComponentsInChildren<Renderer>()) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (plant || m[i] == assets.Paint) m[i] = bare ? wood : PaintOf(model); r.sharedMaterials = m; } }
        Material PaintOf(string model) => model.StartsWith("Rock") || model.StartsWith("Old") || model.EndsWith("Deposit") || model is "Rubble" or "Stump" or "Shrine" or "ConstructionSite" || model.StartsWith("Trunk") ? stone : assets.Has(Bare(model)) ? falls : model is "BerryBush" or "Fern" or "Reeds" ? withers : assets.Foliage;
        Sort SortOf(string model, bool shadows)
        {
            if (sorts.TryGetValue(model, out var s)) return s; var prefab = assets.Prefab(model); var f = prefab.GetComponentInChildren<MeshFilter>(); var b = f.sharedMesh.bounds; var twin = assets.Has(Bare(model)) ? assets.Prefab(Bare(model)).GetComponentInChildren<MeshFilter>().sharedMesh : null;
            return sorts[model] = new Sort { Mesh = f.sharedMesh, Wood = twin, Material = PaintOf(model), Local = f.transform.localToWorldMatrix, High = b.max.y, Wide = Mathf.Max(b.extents.x, b.extents.z), Shadows = shadows, Tile = model.StartsWith("Old") || model.StartsWith("Dead") ? 600 : 75 }; // what is rare shares large groups
        }
        /// <summary>Some kinds have a twin, so that a forest looks less uniform.</summary>
        public string Variant(string model, Vector3 p) => assets.Has(model + "2") && Noise.Hash((int)(p.x * 3), (int)(p.z * 3), 9) > .5f ? model + "2" : model;
        public float HeightOf(string model) => SortOf(model, true).High;

        public int Add(string model, Vector3 p, float size, float turn, bool shadows = true)
        {
            var sort = SortOf(model, shadows); int tile = Mathf.FloorToInt((p.x + IslandMap.Half) / sort.Tile) + Mathf.FloorToInt((p.z + IslandMap.Half) / sort.Tile) * 1000; for (; ; tile += 1000000)
            {
                if (!groups.TryGetValue((sort, tile), out var g)) { g = new Group { Sort = sort, Bounds = new Bounds(p, Vector3.one) }; groups[(sort, tile)] = g; all.Add(g); } if (g.At.Count >= Most) continue;
                int h = free.Count > 0 ? free.Pop() : handles.Count; if (h == handles.Count) handles.Add(default); handles[h] = (g, g.At.Count); g.Handles.Add(h); g.At.Add(Matrix4x4.TRS(p, Quaternion.Euler(0, turn, 0), Vector3.one * size) * sort.Local); float w = sort.Wide * size + 1; g.Bounds.Encapsulate(new Bounds(p + Vector3.up * sort.High * size * .5f, new Vector3(w * 2, sort.High * size + 2, w * 2))); Count++; return h;
            }
        }
        public void Remove(int handle)
        {
            var (g, i) = handles[handle]; int last = g.At.Count - 1; g.At[i] = g.At[last]; g.Handles[i] = g.Handles[last]; handles[g.Handles[i]] = (g, i); g.At.RemoveAt(last); g.Handles.RemoveAt(last); handles[handle] = default; free.Push(handle); Count--;
        }

        void Update()
        {
            var cam = Camera.main; if (!cam || !assets) return; GeometryUtility.CalculateFrustumPlanes(cam, planes); var eye = cam.transform.position; for (int i = 0; i < 6; i++) planes[i].distance += i == 4 ? 60 : 45; Drawn = Calls = 0; float bare = Game.Current ? Game.Current.Year.Bare : 0; // a wide margin, because shadows fall into the picture from outside
            foreach (var g in all)
            {
                if (g.At.Count == 0 || !GeometryUtility.TestPlanesAABB(planes, g.Bounds)) continue; if (!g.Sort.Shadows && (g.Bounds.ClosestPoint(eye) - eye).sqrMagnitude > 330 * 330) continue;
                var rp = new RenderParams(g.Sort.Material) { worldBounds = g.Bounds, shadowCastingMode = g.Sort.Shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true };
                if (bare < 1 || !g.Sort.Wood) { Graphics.RenderMeshInstanced(rp, g.Sort.Mesh, 0, g.At, g.At.Count); Calls++; } if (bare > 0 && g.Sort.Wood) { rp.material = wood; Graphics.RenderMeshInstanced(rp, g.Sort.Wood, 0, g.At, g.At.Count); Calls++; } Drawn += g.At.Count;
            }
        }
    }
}
