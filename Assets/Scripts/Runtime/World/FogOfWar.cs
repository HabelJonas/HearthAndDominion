using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What a person can see now and has seen before. The one of the person at this screen is uploaded as a texture for all world shaders.</summary>
    public sealed class FogOfWar
    {
        static readonly int Tex = Shader.PropertyToID("_HDFogTex"), Params = Shader.PropertyToID("_HDFogParams");
        public const float Cell = 5; /// <summary>How many cells the world is wide. The map sets it.</summary>
        public static int N = 300;
        [Unsaved] readonly byte[] visible = new byte[N * N]; readonly byte[] explored = new byte[N * N];
        [Unsaved] readonly float[] shownVisible = new float[N * N], shownExplored = new float[N * N];
        [Unsaved] readonly Color32[] pixels = new Color32[N * N];
        readonly Texture2D texture;
        public bool Revealed;

        public FogOfWar(bool onScreen = true)
        {
            if (!onScreen) return;
            texture = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Fog Of War" };
            Shader.SetGlobalTexture(Tex, texture); Shader.SetGlobalVector(Params, new Vector4(1 / IslandMap.Size, IslandMap.Half, 1));
        }
        public void Dispose() { if (!texture) return; Shader.SetGlobalVector(Params, Vector4.zero); if (Application.isPlaying) Object.Destroy(texture); else Object.DestroyImmediate(texture); }

        static int Index(Vector3 p) => Mathf.Clamp((int)((p.z + IslandMap.Half) / Cell), 0, N - 1) * N + Mathf.Clamp((int)((p.x + IslandMap.Half) / Cell), 0, N - 1);
        public bool IsVisible(Vector3 p) => Revealed || visible[Index(p)] != 0;
        public bool IsExplored(Vector3 p) => Revealed || explored[Index(p)] != 0;
        /// <summary>Is this place or something close to it explored?</summary>
        public bool IsNearExplored(Vector3 p) => IsExplored(p) || IsExplored(p + new Vector3(8, 0, 8)) || IsExplored(p + new Vector3(-8, 0, 8)) || IsExplored(p + new Vector3(8, 0, -8)) || IsExplored(p + new Vector3(-8, 0, -8));
        public bool CellVisible(int i) => Revealed || visible[i] != 0;
        public bool CellExplored(int i) => Revealed || explored[i] != 0;

        /// <summary>Allies tell each other everything they see.</summary>
        public void Recalculate(Player player, System.Collections.Generic.List<Player> all)
        {
            System.Array.Clear(visible, 0, visible.Length);
            foreach (var p in all) if (p.Allied(player)) foreach (var e in p.Entities) if (e) Stamp(e.transform.position, e.Sight);
        }

        void Stamp(Vector3 p, float radius)
        {
            float c = Cell, x = (p.x + IslandMap.Half) / c - .5f, z = (p.z + IslandMap.Half) / c - .5f, r = radius / c;
            for (int j = Mathf.Max(0, Mathf.FloorToInt(z - r)); j <= Mathf.Min(N - 1, Mathf.CeilToInt(z + r)); j++)
                for (int i = Mathf.Max(0, Mathf.FloorToInt(x - r)); i <= Mathf.Min(N - 1, Mathf.CeilToInt(x + r)); i++)
                    if ((i - x) * (i - x) + (j - z) * (j - z) < r * r) { visible[j * N + i] = 1; explored[j * N + i] = 1; }
        }

        /// <summary>Fades the texture towards the current state so borders move smoothly.</summary>
        public void Fade(float dt)
        {
            if (!texture) return; float step = dt * 2.2f; bool any = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                float v = Revealed || visible[i] != 0 ? 1 : 0, e = Revealed || explored[i] != 0 ? 1 : 0; if (shownVisible[i] == v && shownExplored[i] == e) continue; any = true;
                shownVisible[i] = Mathf.MoveTowards(shownVisible[i], v, step); shownExplored[i] = Mathf.MoveTowards(shownExplored[i], e, step); pixels[i] = new Color32((byte)(shownVisible[i] * 255), (byte)(shownExplored[i] * 255), 0, 255);
            }
            if (!any) return; texture.SetPixels32(pixels); texture.Apply(false);
        }
    }
}
