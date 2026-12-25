using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearthAndDominion
{
    /// <summary>Builds the terrain chunks and the sea from an IslandMap.</summary>
    public sealed class WorldView : MonoBehaviour
    {
        const int ChunkCells = 40; const float Cell = IslandMap.Step;
        static readonly int HeightTex = Shader.PropertyToID("_HDHeightTex"), HeightParams = Shader.PropertyToID("_HDHeightParams"), CoverTex = Shader.PropertyToID("_HDCoverTex"), TintTex = Shader.PropertyToID("_HDTintTex");
        readonly Dictionary<Vector2Int, Mesh> chunks = new(); IslandMap map; Material ground; Texture2D heights, cover, tint;
        public Paths Paths { get; private set; } public Meadow Meadow { get; private set; } public Forest Forest { get; private set; } public SeasonView Seasons { get; private set; }

        public void Build(IslandMap islandMap, GameAssets assets)
        {
            map = islandMap; ground = assets.Ground; Paths = new Paths(); const int n = 0; int size = IslandMap.Resolution + n;
            heights = new Texture2D(size, size, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Heights" }; UploadHeights();
            cover = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Cover" }; cover.SetPixels32(map.Cover); cover.Apply(false); Shader.SetGlobalTexture(CoverTex, cover);
            tint = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Tint" }; tint.SetPixels32(Tints()); tint.Apply(false); Shader.SetGlobalTexture(TintTex, tint);
            int count = Mathf.RoundToInt(IslandMap.Size / (ChunkCells * Cell)); for (int z = 0; z < count; z++) for (int x = 0; x < count; x++) BuildChunk(new Vector2Int(x, z)); BuildSea(assets.Sea);
            Meadow = gameObject.AddComponent<Meadow>(); Meadow.Setup(map, assets.Grass); Forest = gameObject.AddComponent<Forest>(); Forest.Setup(assets); Seasons = gameObject.AddComponent<SeasonView>(); Seasons.Setup(map, assets);
        }

        /// <summary>The colour of the grass, and in alpha how densely it grows.</summary>
        Color32[] Tints()
        {
            const float step = IslandMap.Step; float half = IslandMap.Half; int n = IslandMap.Resolution; var c = new Color32[n * n]; System.Threading.Tasks.Parallel.For(0, n, z =>
            {
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector3(x * step - half, map.Heights[z * n + x], z * step - half); if (p.y < -3) continue; Color g = GrassTint(p); float slope = map.SlopeAt(p.x, p.z), lush = Noise.Fbm(p.x / 33, p.z / 33, 3, 77) * 1.3f + .72f; var k = map.Cover[z * n + x];
                    g.a = Mathf.Clamp01(lush) * Mathf.SmoothStep(0, 1, (p.y - 2) / .9f) * Mathf.SmoothStep(0, 1, (.62f - slope) / .25f) * Mathf.SmoothStep(0, 1, (34 - p.y) / 8) * (1 - k.r / 255f * .62f); if (k.b > 90 && p.y < 15) g.a = Mathf.Max(g.a, .7f * Mathf.SmoothStep(0, 1, (p.y - .9f) / .7f)); c[z * n + x] = g;
                }
            }); return c;
        }

        void OnDestroy() { if (heights) Destroy(heights); if (cover) Destroy(cover); if (tint) Destroy(tint); Paths?.Dispose(); foreach (var m in chunks.Values) Destroy(m); }
        void LateUpdate() => Paths?.Upload();

        void UploadHeights()
        {
            heights.SetPixelData(map.Heights, 0); heights.Apply(false);
            Shader.SetGlobalTexture(HeightTex, heights); Shader.SetGlobalVector(HeightParams, new Vector4(1 / IslandMap.Size, IslandMap.Half, 1f / IslandMap.Resolution));
        }

        public void Rebuild(Vector3 center, float radius)
        {
            float w = ChunkCells * Cell;
            int x0 = Mathf.FloorToInt((center.x - radius - 5 + IslandMap.Half) / w), x1 = Mathf.FloorToInt((center.x + radius + 5 + IslandMap.Half) / w);
            int z0 = Mathf.FloorToInt((center.z - radius - 5 + IslandMap.Half) / w), z1 = Mathf.FloorToInt((center.z + radius + 5 + IslandMap.Half) / w);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) if (chunks.TryGetValue(new Vector2Int(x, z), out var chunk)) Fill(chunk, new Vector2Int(x, z));
            UploadHeights();
        }

        void BuildChunk(Vector2Int id)
        {
            bool any = false;
            for (int z = 0; z <= ChunkCells && !any; z += 2) for (int x = 0; x <= ChunkCells && !any; x += 2) any = map.HeightAt((id.x * ChunkCells + x) * Cell - IslandMap.Half, (id.y * ChunkCells + z) * Cell - IslandMap.Half) > -18;
            if (!any) return;
            var mesh = new Mesh { name = "Ground", indexFormat = IndexFormat.UInt32 }; var go = new GameObject($"Ground {id.x},{id.y}"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = ground; chunks[id] = mesh; Fill(mesh, id);
        }

        Vector3 NormalAt(float x, float z) => new Vector3(map.HeightAt(x - Cell, z) - map.HeightAt(x + Cell, z), 2 * Cell, map.HeightAt(x, z - Cell) - map.HeightAt(x, z + Cell)).normalized;

        void Fill(Mesh g, Vector2Int id)
        {
            const int n = ChunkCells + 1; var v = new Vector3[n * n]; var normals = new Vector3[n * n]; var t = new List<int>(ChunkCells * ChunkCells * 6);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                float px = (id.x * ChunkCells + x) * Cell - IslandMap.Half, pz = (id.y * ChunkCells + z) * Cell - IslandMap.Half; int i = z * n + x;
                v[i] = new Vector3(px, map.HeightAt(px, pz), pz); normals[i] = NormalAt(px, pz);
            }
            for (int z = 0; z < ChunkCells; z++) for (int x = 0; x < ChunkCells; x++)
            {
                int i = z * n + x, j = i + n; if (Mathf.Max(Mathf.Max(v[i].y, v[i + 1].y), Mathf.Max(v[j].y, v[j + 1].y)) < -18) continue;
                if (Mathf.Abs(v[i].y - v[j + 1].y) < Mathf.Abs(v[i + 1].y - v[j].y)) { t.Add(i); t.Add(j + 1); t.Add(i + 1); t.Add(i); t.Add(j); t.Add(j + 1); } else { t.Add(i); t.Add(j); t.Add(i + 1); t.Add(i + 1); t.Add(j); t.Add(j + 1); }
            }
            g.Clear(); g.indexFormat = IndexFormat.UInt32; g.SetVertices(v); g.SetNormals(normals); g.SetTriangles(t, 0); g.RecalculateBounds();
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        // temperate, mediterranean, highland, tropical: meadow, sunny spots, shady spots
        static readonly Color[][] Grass = { new[] { Hex("#63703f"), Hex("#7e7b4a"), Hex("#4a5a3a") }, new[] { Hex("#807a50"), Hex("#988a60"), Hex("#636743") }, new[] { Hex("#5b664a"), Hex("#77745a"), Hex("#465545") }, new[] { Hex("#546a42"), Hex("#6e7849"), Hex("#3c563b") } };
        static readonly Color Sand = Hex("#a3977a"), Rock = Hex("#726f69");

        public Color GrassTint(Vector3 p)
        {
            var island = map.IslandAt(p, 9); var set = Grass[(int)(island?.Biome ?? Biome.Temperate)];
            var g = Color.Lerp(set[0], set[1], Mathf.SmoothStep(0, 1, Noise.Fbm(p.x / 38, p.z / 38, 3, 11) * 1.8f + .45f)); g = Color.Lerp(g, set[2], Mathf.SmoothStep(0, 1, Noise.Fbm(p.x / 20, p.z / 20, 2, 23) * 2) * .6f); g.a = 1; return g;
        }

        /// <summary>Flat colour for the minimap.</summary>
        public Color MapColor(Vector3 p, float up) { var k = map.CoverAt(p); var c = Color.Lerp(GrassTint(p), Hex("#26352a"), k.r / 255f * .75f); c = Color.Lerp(c, Hex("#7d7049"), k.g / 255f * .3f); c = Color.Lerp(c, Rock, Mathf.SmoothStep(0, 1, (.88f - up) / .1f)); if (p.y > 15) c = Color.Lerp(c, Hex("#b9c0c4"), k.b / 255f * .8f); return Color.Lerp(c, Sand, Mathf.SmoothStep(0, 1, (2 - p.y) / .5f)); }

        void BuildSea(Material material)
        {
            const float cell = 7; int n = Mathf.CeilToInt((IslandMap.Size + 1440) / cell); var v = new Vector3[(n + 1) * (n + 1)]; var t = new int[n * n * 6]; int k = 0;
            for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) v[z * (n + 1) + x] = new Vector3((x - n / 2f + (Noise.Hash(x, z, 5) - .5f) * .62f) * cell, 0, (z - n / 2f + (Noise.Hash(x, z, 6) - .5f) * .62f) * cell);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                int i = z * (n + 1) + x; bool flip = Noise.Hash(x, z, 7) > .5f;
                foreach (int o in flip ? new[] { 0, n + 1, 1, 1, n + 1, n + 2 } : new[] { 0, n + 1, n + 2, 0, n + 2, 1 }) t[k++] = i + o;
            }
            var mesh = new Mesh { name = "Sea", indexFormat = IndexFormat.UInt32, vertices = v, triangles = t }; mesh.bounds = new Bounds(Vector3.zero, new Vector3(n * cell, 10, n * cell));
            var go = new GameObject("Sea"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
