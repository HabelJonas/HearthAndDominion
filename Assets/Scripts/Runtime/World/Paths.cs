using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Where people walk, the grass wears down to earth. Worn paths are visible and a little faster.</summary>
    public sealed class Paths
    {
        const float Cell = 2.5f; static int N;
        readonly float[] wear; [Unsaved] readonly byte[] pixels; readonly Texture2D texture; [Unsaved] bool dirty = true; [Unsaved] float next;

        public Paths()
        {
            N = Mathf.RoundToInt(IslandMap.Size / Cell); wear = new float[N * N]; pixels = new byte[N * N];
            texture = new Texture2D(N, N, TextureFormat.R8, false, true) { name = "Paths", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            Shader.SetGlobalTexture("_HDWearTex", texture); Shader.SetGlobalVector("_HDWearParams", new Vector4(1 / IslandMap.Size, IslandMap.Half)); Upload();
        }
        public void Dispose() => Object.Destroy(texture);

        static int Index(Vector3 p) => Mathf.Clamp((int)((p.z + IslandMap.Half) / Cell), 0, N - 1) * N + Mathf.Clamp((int)((p.x + IslandMap.Half) / Cell), 0, N - 1);
        public float At(Vector3 p) => wear[Index(p)];
        public bool IsPath(Vector3 p) => At(p) > .5f;
        public void Tread(Vector3 p, float amount) { ref float w = ref wear[Index(p)]; if (w >= .8f) return; w = Mathf.Min(.8f, w + amount); dirty = true; }

        /// <summary>After loading: the ground shows the old paths again.</summary>
        public void Restored() { dirty = true; next = 0; Upload(); }

        /// <summary>Bare earth around a building, up to 3 m from it.</summary>
        public void Yard(Footprint foot, float worn)
        {
            if (worn <= 0) return; const float wide = 3; int r = Mathf.CeilToInt((new Vector2(foot.X, foot.Z).magnitude + wide) / Cell), c = Index(foot.Center), cx = c % N, cz = c / N; for (int z = Mathf.Max(0, cz - r); z <= Mathf.Min(N - 1, cz + r); z++) for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(N - 1, cx + r); x++)
            {
                float d = foot.Distance(new Vector3((x + .5f) * Cell - IslandMap.Half, 0, (z + .5f) * Cell - IslandMap.Half)); ref float w = ref wear[z * N + x]; w = Mathf.Max(w, Mathf.Clamp01(1.25f - d / wide) * worn);
            }
            dirty = true;
        }

        public void Upload()
        {
            if (!dirty || Time.unscaledTime < next) return; next = Time.unscaledTime + .4f; dirty = false;
            for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)(wear[i] * 255); texture.SetPixelData(pixels, 0); texture.Apply(false);
        }
    }
}
