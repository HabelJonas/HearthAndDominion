using System.Collections.Generic;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>All dust, smoke and spray of the world, drawn together in one or two calls.</summary>
    public sealed class Clouds : MonoBehaviour
    {
        struct Puff { public Vector3 At, Speed; public Quaternion Turn; public Vector4 Tint; public float Age, Life, Small, Large, Drag; }
        const int Most = 900; static readonly int PuffId = Shader.PropertyToID("_Puff"); readonly List<Puff> puffs = new(); readonly Matrix4x4[] at = new Matrix4x4[500]; readonly Vector4[] tint = new Vector4[500]; MaterialPropertyBlock block; Material material; Mesh mesh;
        public int Count => puffs.Count;
        public void Setup(Material m) { material = m; mesh = MeshKit.BlobMesh(Color.white); block = new MaterialPropertyBlock(); }

        /// <param name="small">Size in metres when it appears.</param> <param name="large">Size when it vanishes.</param> <param name="thick">How much it hides, 0 to 1. With more than 1 it stays thick for longer.</param> <param name="drag">How fast it loses its own speed; smoke keeps drifting.</param>
        public void Add(Vector3 p, Vector3 speed, float small, float large, float life, Color colour, float thick, float drag = 2.2f)
        {
            if (puffs.Count >= Most) puffs.RemoveAt(0); var c = colour.linear; puffs.Add(new Puff { At = p, Speed = speed, Turn = Random.rotationUniform, Tint = new Vector4(c.r, c.g, c.b, thick), Life = life, Small = small, Large = large, Drag = drag });
        }
        void Update()
        {
            float dt = Time.deltaTime; int n = 0; for (int i = puffs.Count - 1; i >= 0; i--) { var p = puffs[i]; p.Age += dt; if (p.Age >= p.Life) { puffs.RemoveAt(i); continue; } p.Speed *= Mathf.Exp(-p.Drag * dt); p.At += p.Speed * dt; puffs[i] = p; } if (!material) return;
            for (int i = 0; i < puffs.Count; i++)
            {
                var p = puffs[i]; float k = p.Age / p.Life, s = Mathf.Lerp(p.Small, p.Large, Mathf.Sqrt(k)); at[n] = Matrix4x4.TRS(p.At, Quaternion.AngleAxis(p.Age * 24, Vector3.up) * p.Turn, Vector3.one * s); var t = p.Tint; t.w = Mathf.Min(.97f, t.w * Mathf.Clamp01(k * 9) * (1 - k) * (1 - k * .35f)); tint[n++] = t; if (n == at.Length) { Draw(n); n = 0; }
            }
            if (n > 0) Draw(n);
        }
        void Draw(int n) { block.SetVectorArray(PuffId, tint); Graphics.RenderMeshInstanced(new RenderParams(material) { matProps = block, worldBounds = new Bounds(Vector3.zero, Vector3.one * 4000), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false }, mesh, 0, at, n); }
    }
}
