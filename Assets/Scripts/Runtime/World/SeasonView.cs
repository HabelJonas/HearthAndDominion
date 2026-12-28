using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HearthAndDominion
{
    /// <summary>Shows the time of the year: how much snow and ice the shaders draw, how low the sun stands, what falls from the sky and what lies on the roofs. It only looks at the match and never changes it.</summary>
    public sealed class SeasonView : MonoBehaviour
    {
        /// <summary>The light of one season.</summary>
        readonly struct Daylight { public readonly Color Sun, Sky, Level, Ground; public readonly float Power, Height, Shadow; public Daylight(Color sun, float power, float height, float shadow, Color sky, Color level, Color ground) { Sun = sun; Power = power; Height = height; Shadow = shadow; Sky = sky; Level = level; Ground = ground; } public static Daylight Mix(Daylight a, Daylight b, float t) => t <= 0 ? a : new(Color.Lerp(a.Sun, b.Sun, t), Mathf.Lerp(a.Power, b.Power, t), Mathf.Lerp(a.Height, b.Height, t), Mathf.Lerp(a.Shadow, b.Shadow, t), Color.Lerp(a.Sky, b.Sky, t), Color.Lerp(a.Level, b.Level, t), Color.Lerp(a.Ground, b.Ground, t)); }
        static readonly Daylight autumn = new(new Color(1, .865f, .69f), 2, 29, .88f, new Color(.585f, .63f, .69f), new Color(.53f, .53f, .53f), new Color(.33f, .30f, .265f)), winter = new(new Color(1, .93f, .86f), 1.6f, 25, .80f, new Color(.50f, .575f, .68f), new Color(.46f, .505f, .565f), new Color(.40f, .42f, .445f)), great = new(new Color(.99f, .92f, .87f), 1.3f, 20, .74f, new Color(.44f, .515f, .63f), new Color(.40f, .445f, .51f), new Color(.35f, .37f, .40f));
        static readonly int YearId = Shader.PropertyToID("_HDYear"), IceId = Shader.PropertyToID("_HDIce"), WarmId = Shader.PropertyToID("_HDWarm"), DryId = Shader.PropertyToID("_HDDry"), ShoreId = Shader.PropertyToID("_HDShoreTex"), WindId = Shader.PropertyToID("_HDWind"), BoxId = Shader.PropertyToID("_HDBox");
        const int Warm = 8, Flakes = 9000; const float Box = 84, MildRadius = 150;
        Daylight summer; Light sun; float turn; Texture2D shore; Mesh flakes; Material falling, snow, sky; readonly Vector4[] warm = new Vector4[Warm]; readonly float[] mild = new float[MatchSetup.Most]; Vector3 blown; bool shown;
        /// <summary>How much snow is in the air, from 0 to 1, for the sounds of the wind.</summary>
        public float Storm { get; private set; }

        public void Setup(IslandMap map, GameAssets assets)
        {
            var nav = map.Nav; shore = new Texture2D(nav.Cells, nav.Cells, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Metres To The Shore" }; shore.SetPixelData(nav.Offshore, 0); shore.Apply(false, true); Shader.SetGlobalTexture(ShoreId, shore); Shader.SetGlobalFloat("_HDShoreSpan", 1 / (nav.Cells * NavGrid.Cell));
            falling = assets.Flakes; snow = new Material(assets.Paint) { name = "HD_Snow", hideFlags = HideFlags.DontSave }; snow.SetFloat("_Cap", 1); snow.SetFloat("_Smoothness", .16f); if (Camera.main is { } eye && Resources.Load<Shader>("Sky") is { } above) { sky = new Material(above) { name = "HD_Sky", hideFlags = HideFlags.DontSave }; (eye.GetComponent<Skybox>() is { } old && old ? old : eye.gameObject.AddComponent<Skybox>()).material = sky; eye.clearFlags = CameraClearFlags.Skybox; } sun = RenderSettings.sun; if (sun) { var a = sun.transform.eulerAngles; turn = a.y; summer = new Daylight(sun.color, sun.intensity, a.x, sun.shadowStrength, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor); } Show(default);
        }
        void OnDestroy() { Show(default); if (shore) Destroy(shore); if (flakes) Destroy(flakes); if (snow) Destroy(snow); if (sky) Destroy(sky); }

        void Update()
        {
            var game = Game.Current; if (!game || !game.Running) return; var y = game.Year; if (!game.Setup.Winters) { if (shown) Show(default); return; }
            float dt = Time.deltaTime; for (int i = 0; i < game.Players.Count; i++) mild[i] = Mathf.MoveTowards(mild[i], y.IsWinter && game.Players[i].Of(Stat.Mild) > 0 ? 1 : 0, dt / 6); Heat(game); Show(y); Caps(game, y); Stoves(game, y); Fall(y, game.Clock, dt);
        }

        /// <summary>Snow never stays around a Hearth or beside a burning house. While a prayer keeps the winter away, the whole town is green.</summary>
        void Heat(Game game)
        {
            int n = 0; System.Array.Clear(warm, 0, Warm); foreach (var p in game.Players) { if (!p.Home) continue; var at = p.Home.transform.position; float m = Mathf.SmoothStep(0, 1, mild[p.Index]); warm[n++] = new Vector4(at.x, at.z, Mathf.Lerp(p.Home.Complete ? 25 : 8, MildRadius, m), m > 0 ? 1 : 0); }
            if (game.Year.Snow > 0) foreach (var p in game.Players) foreach (var b in p.Buildings)
                {
                    if (!b || !b.Burning || !b.Shown) continue; var at = b.transform.position; var w = new Vector4(at.x, at.z, b.Info.Foot.x * .8f + 4, 1); if (n < Warm) { warm[n++] = w; continue; } // when more than six houses burn, the closest ones count
                    var eye = Camera.main ? Camera.main.transform.position : at; int far = 2; for (int i = 3; i < Warm; i++) if (Away(warm[i], eye) > Away(warm[far], eye)) far = i; if (Away(w, eye) < Away(warm[far], eye)) warm[far] = w;
                }
            Shader.SetGlobalVectorArray(WarmId, warm); places = n;
        }
        static float Away(Vector4 w, Vector3 eye) => (w.x - eye.x) * (w.x - eye.x) + (w.y - eye.z) * (w.y - eye.z);
        int places;

        void Show(Year y)
        {
            shown = y.Snow > 0 || y.Gold > 0 || y.Bare > 0 || y.Ice > 0; float dry = y.Season == Season.Spring && y.Winter > 1 ? 1 - Mathf.SmoothStep(0, 1, y.Passed / 60) : y.Gold; Shader.SetGlobalVector(YearId, new Vector4(y.Snow, y.Gold, y.Bare, places)); Shader.SetGlobalVector(IceId, new Vector4(y.Ice, y.Thin, y.Adrift, y.Winter < 2 ? 0 : y.Great ? 1 : .6f)); Shader.SetGlobalFloat(DryId, dry); if (!sun) return;
            var l = Daylight.Mix(Daylight.Mix(Daylight.Mix(summer, autumn, dry), winter, y.Snow), great, y.Great ? Mathf.SmoothStep(0, 1, y.Passed / 200) : 0); sun.color = l.Sun; sun.intensity = l.Power; sun.shadowStrength = l.Shadow; sun.transform.rotation = Quaternion.Euler(l.Height, turn, 0); RenderSettings.ambientSkyColor = l.Sky; RenderSettings.ambientEquatorColor = l.Level; RenderSettings.ambientGroundColor = l.Ground;
        }

        // ---------- snow on the roofs ----------
        readonly Dictionary<MeshFilter, MeshRenderer> caps = new(); readonly List<MeshFilter> gone = new(), parts = new(); static MaterialPropertyBlock block; float look;
        /// <summary>For the debug display.</summary>
        public int Roofs { get; private set; }
        void Caps(Game game, Year y)
        {
            bool soon = y.Snow > 0 || y.Season == Season.Autumn && y.Left < 40; if (!soon) { if (caps.Count > 0) { foreach (var r in caps.Values) if (r) Destroy(r.gameObject); caps.Clear(); Roofs = 0; } return; } if ((look -= Time.unscaledDeltaTime) > 0) return; look = .3f;
            foreach (var p in game.Players) foreach (var b in p.Buildings)
            {
                if (!b || !b.Model) continue; b.Model.GetComponentsInChildren(true, parts); foreach (var f in parts)
                {
                    if (caps.ContainsKey(f) || f.name == "Snow") continue; var body = f.GetComponent<MeshRenderer>(); var mesh = SnowCaps.For(f.sharedMesh, body.sharedMaterials); if (!mesh) continue; var go = new GameObject("Snow") { layer = f.gameObject.layer }; go.transform.SetParent(f.transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = snow; r.shadowCastingMode = ShadowCastingMode.Off;
                    if (body.HasPropertyBlock()) { block ??= new MaterialPropertyBlock(); body.GetPropertyBlock(block); r.SetPropertyBlock(block); } caps[f] = r;
                }
            }
            gone.Clear(); foreach (var f in caps.Keys) if (!f) gone.Add(f); foreach (var f in gone) caps.Remove(f); Roofs = caps.Count;
        }

        // ---------- smoke over the houses ----------
        readonly Dictionary<Building, Puffs> stoves = new(); readonly List<Building> cold = new(); float ask;
        /// <summary>Whoever has firewood heats their house, and everybody can see it. No smoke in winter means that people freeze.</summary>
        void Stoves(Game game, Year y)
        {
            if ((ask -= Time.unscaledDeltaTime) > 0) return; ask = .7f; cold.Clear(); foreach (var (b, s) in stoves) if (!b || !s || !Heats(b, y)) { if (s) Destroy(s.gameObject); cold.Add(b); } foreach (var b in cold) stoves.Remove(b); if (!y.IsWinter) return;
            foreach (var p in game.Players) foreach (var b in p.Buildings) { if (!b || stoves.ContainsKey(b) || !Heats(b, y)) continue; var points = ModelPoints.All[b.Shape]; if (points.Smoke.Length + points.Fire.Length == 0) continue; stoves[b] = Puffs.Smoke(b.Visual, points.Smoke.Length > 0 ? points.Smoke[0] : points.Fire[0] + Vector3.up * .3f, .42f, 2.2f); }
        }
        bool Heats(Building b, Year y) => y.IsWinter && b.Kind == BuildingKind.House && b.Complete && b.Shown && !b.Burning && !b.Owner.Cold && mild[b.Owner.Index] < .5f;

        // ---------- what falls from the sky ----------
        void Fall(Year y, float clock, float dt)
        {
            float cold = y.IsWinter ? y.Passed : y.Season == Season.Autumn ? -y.Left : -99, gust = Mathf.PerlinNoise(clock * .021f, 3.7f), much = Mathf.SmoothStep(0, 1, (cold + 9) / 22) * Mathf.Lerp(y.Great ? .55f : .22f, 1, Mathf.Max(1 - Mathf.Clamp01((cold - 30) / 40), Mathf.SmoothStep(.35f, .75f, gust))); if (y.IsWinter && !y.Great) much *= Mathf.Clamp01(y.Left / 25); Storm = much; bool leaves = y.Gold > 0 && y.Bare < 1 && !y.IsWinter || y.IsWinter && y.Bare < 1;
            if (much <= 0 && !leaves || !falling) return; float wind = Mathf.Lerp(.7f, y.Great ? 3.4f : 2.2f, gust); blown += new Vector3(-2.5f * wind, Mathf.Lerp(-3.2f, -5.5f, gust), 1.3f * wind) * dt; if (!flakes) flakes = Loose(); var cam = Camera.main; if (!cam) return; var at = cam.transform.position + cam.transform.forward * 36; Shader.SetGlobalVector(WindId, new Vector4(blown.x, blown.y, blown.z, much)); Shader.SetGlobalVector(BoxId, new Vector4(at.x, at.y, at.z, Box));
            Graphics.RenderMesh(new RenderParams(falling) { worldBounds = new Bounds(at, Vector3.one * (Box + 4)), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, flakes, 0, Matrix4x4.identity);
        }
        static Mesh Loose()
        {
            var r = new System.Random(12); var seat = new Vector3[Flakes * 3]; var uv = new Vector3[Flakes * 3]; var t = new int[Flakes * 3]; for (int i = 0; i < Flakes; i++) { var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); float a = (float)r.NextDouble(), b = (float)r.NextDouble(); for (int k = 0; k < 3; k++) { int j = i * 3 + k; seat[j] = p; uv[j] = new Vector3(k, a, b); t[j] = j; } }
            var m = new Mesh { name = "Flakes", hideFlags = HideFlags.DontSave }; m.SetVertices(seat); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.UploadMeshData(true); return m;
        }
    }
}
