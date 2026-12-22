using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Grass and flowers around the camera. The same patch of blades is drawn everywhere; the shader plants it on the ground.</summary>
    public sealed class Meadow : MonoBehaviour
    {
        const float Patch = 10; const int Tufts = 62, Blades = 6;
        Mesh mesh; Material material; IslandMap map; bool[] grows; int n; readonly List<Matrix4x4>[] at = { new(), new(), new() }; readonly Plane[] planes = new Plane[6];
        /// <summary>For the debug display.</summary>
        public int Drawn { get; private set; }

        public void Setup(IslandMap islands, Material m)
        {
            map = islands; material = m; n = Mathf.CeilToInt(IslandMap.Size / Patch); grows = new bool[n * n]; for (int i = 0; i < grows.Length; i++) { bool any = false; for (int k = 0; k < 9 && !any; k++) { float h = map.HeightAt(((i % n) + (k % 3) * .5f) * Patch - IslandMap.Half, ((i / n) + (k / 3) * .5f) * Patch - IslandMap.Half); any = h > 1.4f && h < 36; } grows[i] = any; }
            var r = new System.Random(4); float R() => (float)r.NextDouble(); var v = new List<Vector3>(); var uv = new List<Vector4>(); var kind = new List<Vector2>(); int side = Mathf.CeilToInt(Mathf.Sqrt(Tufts)); var order = new List<int>(); for (int i = 0; i < Tufts; i++) order.Insert(r.Next(order.Count + 1), i);
            foreach (int i in order) // the first part of the mesh is a thinner meadow for far places
            {
                var root = new Vector2((i % side + .1f + R() * .8f) / side - .5f, (i / side + .1f + R() * .8f) / side - .5f) * Patch; float dice = .04f + .9f * R(), big = .42f + R() * .42f;
                for (int b = 0; b < Blades; b++)
                {
                    float a = (b + R() * .7f) * Mathf.PI * 2 / Blades, h = big * (.6f + R() * .65f), w = .062f + .03f * R(), second = R(); var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var foot = new Vector2(u.y, -u.x) * (.05f + .24f * R()); var tip = foot + new Vector2(u.y, -u.x) * h * (.3f + .5f * R()); var mid = Vector2.Lerp(foot, tip, .42f);
                    void P(Vector2 q, float up) { v.Add(new Vector3(q.x, up, q.y)); uv.Add(new Vector4(root.x, root.y, dice, h)); kind.Add(new Vector2(0, second)); }
                    P(foot - u * w, 0); P(foot + u * w, 0); P(mid + u * w * .8f, .58f); P(foot - u * w, 0); P(mid + u * w * .8f, .58f); P(mid - u * w * .8f, .58f); P(mid - u * w * .8f, .58f); P(mid + u * w * .8f, .58f); P(tip, 1);
                }
                if (i % 2 == 0) continue; float top = big * (1.15f + .5f * R()), tint = R(); var stem = new Vector2(R() - .5f, R() - .5f) * .3f; // a flower in every second tuft, shown only where flowers grow
                void F(Vector2 q, float up, float k) { v.Add(new Vector3(q.x, up, q.y)); uv.Add(new Vector4(root.x, root.y, dice, top)); kind.Add(new Vector2(k, tint)); }
                F(stem - Vector2.right * .02f, 0, 1); F(stem + Vector2.right * .02f, 0, 1); F(stem, 1, 1); float s = .11f + .06f * R(); for (int k = 0; k < 5; k++) { float a = k * Mathf.PI * .4f; F(stem, 1, 2); F(stem + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, 1.06f, 2); F(stem + new Vector2(Mathf.Cos(a + 1.1f), Mathf.Sin(a + 1.1f)) * s, 1.06f, 2); }
            }
            mesh = new Mesh { name = "Meadow", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, kind); int all = v.Count / 3 * 3; mesh.subMeshCount = 3; for (int s = 0; s < 3; s++) { var t = new int[(s == 0 ? all : s == 1 ? all * 3 / 5 : all * 3 / 10) / 3 * 3]; for (int i = 0; i < t.Length; i++) t[i] = i; mesh.SetTriangles(t, s); } mesh.bounds = new Bounds(Vector3.zero, new Vector3(Patch, 200, Patch));
        }
        void OnDestroy() { if (mesh) Destroy(mesh); }

        void Update()
        {
            var cam = Camera.main; if (!cam || !mesh) return; GeometryUtility.CalculateFrustumPlanes(cam, planes); var eye = cam.transform.position; foreach (var l in at) l.Clear(); const float far = 420; int x0 = Cell(eye.x - far), x1 = Cell(eye.x + far), z0 = Cell(eye.z - far), z1 = Cell(eye.z + far); Drawn = 0; var fog = Game.Current ? Game.Current.Fog : null;
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
            {
                if (!grows[z * n + x]) continue; var p = new Vector3((x + .5f) * Patch - IslandMap.Half, 0, (z + .5f) * Patch - IslandMap.Half); p.y = map.HeightAt(p); if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(p, new Vector3(Patch + 2, 9, Patch + 2))) || fog != null && !fog.IsNearExplored(p)) continue;
                float d = (p - eye).magnitude; if (d > far) continue; p.y = 0; at[d < 125 ? 0 : d < 215 ? 1 : 2].Add(Matrix4x4.Translate(p)); Drawn++;
            }
            var rp = new RenderParams(material) { worldBounds = new Bounds(new Vector3(eye.x, 0, eye.z), new Vector3(far * 2, 200, far * 2)), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true };
            for (int s = 0; s < 3; s++) for (int i = 0; i < at[s].Count; i += 500) Graphics.RenderMeshInstanced(rp, mesh, s, at[s], Mathf.Min(500, at[s].Count - i), i);
        }
        int Cell(float v) => Mathf.Clamp((int)((v + IslandMap.Half) / Patch), 0, n - 1);
    }
}
