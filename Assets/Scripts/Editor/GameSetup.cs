using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace HearthAndDominion.Editor
{
    /// <summary>Rebuilds the game assets and the playable scene from the models on disk.</summary>
    public static class GameSetup
    {
        const string ScenePath = "Assets/Scenes/Game.unity", AssetsPath = "Assets/Settings/GameAssets.asset", ThemePath = "Assets/UI/GameTheme.tss", PanelPath = "Assets/UI/GamePanel.asset";

        [MenuItem("Hearth and Dominion/Rebuild Game Scene")]
        public static void Rebuild()
        {
            AssetDatabase.ImportAsset("Assets/Art/Models", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            foreach (var path in Directory.GetFiles("Assets/Art/Textures", "Ground*.png"))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(path); if (t.anisoLevel == 6) continue; t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 6; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.SaveAndReimport();
            }
            var assets = Load<GameAssets>(AssetsPath); var lowPoly = Shader.Find("HearthAndDominion/Low Poly Vertex Color");
            assets.Models = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Models" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            assets.Paint = Make("HD_Paint", lowPoly); assets.Ground = Make("HD_Terrain", Shader.Find("HearthAndDominion/Ground"), m => { foreach (var n in new[] { "Grass", "Sand", "Rock", "Dirt" }) m.SetTexture("_" + n, AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Textures/Ground{n}.png")); }); assets.Grass = Make("HD_Grass", Shader.Find("HearthAndDominion/Grass")); assets.Foliage = Make("HD_Foliage", Shader.Find("HearthAndDominion/Foliage")); assets.Wake = Make("HD_Wake", Shader.Find("HearthAndDominion/Wake")); assets.Cloud = Make("HD_Cloud", Shader.Find("HearthAndDominion/Cloud"), m => m.enableInstancing = true); assets.Flakes = Make("HD_Flakes", Shader.Find("HearthAndDominion/Flakes"));
            assets.Sea = Make("HD_LowPolySea", Shader.Find("HearthAndDominion/Low Poly Sea")); assets.Overlay = Make("HD_Overlay", Shader.Find("HearthAndDominion/Overlay")); assets.Ghost = Make("HD_Ghost", Shader.Find("HearthAndDominion/Ghost")); assets.Zone = Make("HD_Zone", Shader.Find("HearthAndDominion/Zone")); assets.Bars = Make("HD_Bars", Shader.Find("HearthAndDominion/Bars")); EditorUtility.SetDirty(assets);

            if (!File.Exists(ThemePath)) { File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(ThemePath); }
            var panel = Load<PanelSettings>(PanelPath); panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath); panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080); panel.screenMatchMode = PanelScreenMatchMode.Expand; EditorUtility.SetDirty(panel);

            MakeFont("LiberationSans-Regular", "HudText"); MakeFont("LiberationSans-Bold", "HudBold"); MakeFont("LinuxLibertine-Semibold", "HudTitle");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1, .935f, .84f); sun.intensity = 2.05f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .88f; sun.transform.rotation = Quaternion.Euler(35, -42, 0); RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.6f, .665f, .735f); RenderSettings.ambientEquatorColor = new Color(.52f, .54f, .57f); RenderSettings.ambientGroundColor = new Color(.32f, .305f, .285f); RenderSettings.fog = false;
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.21f, .24f, .26f); cam.fieldOfView = 40; cam.nearClipPlane = 1; cam.farClipPlane = 1700; var rig = cam.gameObject.AddComponent<RtsCamera>();
            var look = new GameObject("Low Poly Look").AddComponent<Volume>(); look.isGlobal = true; look.sharedProfile = Look();
            var game = new GameObject("Game").AddComponent<Game>(); game.Assets = assets; var controls = new GameObject("Controls").AddComponent<Controls>(); var doc = new GameObject("HUD").AddComponent<UIDocument>(); doc.panelSettings = panel; var hud = doc.gameObject.AddComponent<Hud>();
            controls.Game = game; controls.Rig = rig; controls.Hud = hud; hud.Game = game; hud.Controls = controls; hud.Rig = rig; var bars = new GameObject("Health Bars").AddComponent<HealthBars>(); bars.Game = game; bars.Controls = controls; bars.Rig = rig;
            EditorSceneManager.SaveScene(scene, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); pipeline.shadowDistance = 380; pipeline.mainLightShadowmapResolution = 4096; pipeline.cascade4Split = new Vector3(.17f, .34f, .6f); pipeline.msaaSampleCount = 4; pipeline.supportsCameraDepthTexture = pipeline.supportsCameraOpaqueTexture = true; EditorUtility.SetDirty(pipeline);
            PlayerSettings.enableFrameTimingStats = true; // processor and graphics times in the technical figures
            AssetDatabase.SaveAssets(); Debug.Log($"Game scene rebuilt with {assets.Models.Length} models.");
        }

        /// <summary>Tone, colour and glow of the finished picture.</summary>
        static VolumeProfile Look()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/LowPolyLook.asset");
            T Get<T>() where T : VolumeComponent { if (p.TryGet(out T c)) return c; c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); return c; }
            void Set<T>(VolumeParameter<T> v, T value) => v.Override(value);
            var tone = Get<Tonemapping>(); Set(tone.mode, TonemappingMode.Neutral);
            var bloom = Get<Bloom>(); Set(bloom.threshold, .9f); Set(bloom.intensity, .5f); Set(bloom.scatter, .7f); Set(bloom.tint, new Color(1, .9f, .78f));
            var colour = Get<ColorAdjustments>(); Set(colour.postExposure, .36f); Set(colour.contrast, 16f); Set(colour.saturation, 0f);
            var parts = Get<ShadowsMidtonesHighlights>(); Set(parts.shadows, new Vector4(.93f, .99f, 1.09f, 0)); Set(parts.midtones, new Vector4(1f, 1, .99f, 0)); Set(parts.highlights, new Vector4(1.04f, 1, .94f, 0));
            var edge = Get<Vignette>(); Set(edge.intensity, .24f); Set(edge.smoothness, .6f); Set(edge.color, new Color(.02f, .025f, .03f)); EditorUtility.SetDirty(p); foreach (var c in p.components) EditorUtility.SetDirty(c); return p;
        }

        /// <summary>A fixed set of letters, so no glyphs are generated while the game runs.</summary>
        static void MakeFont(string source, string name)
        {
            string path = $"Assets/Resources/Fonts/{name}.asset"; if (AssetDatabase.LoadAssetAtPath<FontAsset>(path)) return;
            var font = FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>($"Assets/UI/Fonts/{source}.ttf"), 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024); font.name = name;
            var letters = new string(Enumerable.Range(32, 95).Concat(Enumerable.Range(160, 96)).Select(i => (char)i).ToArray()) + "\u2013\u2018\u2019\u201c\u201d\u2026";
            if (!font.TryAddCharacters(letters, out string missing)) Debug.LogWarning($"{name} lacks: {missing}");
            font.atlasPopulationMode = AtlasPopulationMode.Static; AssetDatabase.CreateAsset(font, path); foreach (var atlas in font.atlasTextures) { atlas.name = name + " Atlas"; AssetDatabase.AddObjectToAsset(atlas, font); }
            font.material.name = name + " Material"; AssetDatabase.AddObjectToAsset(font.material, font); EditorUtility.SetDirty(font);
        }

        static T Load<T>(string path) where T : ScriptableObject { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); } return a; }
        static Material Make(string name, Shader shader, System.Action<Material> setup = null)
        {
            var path = $"Assets/Art/Materials/{name}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m && m.shader == shader) return m; // keep hand made changes
            if (m) AssetDatabase.DeleteAsset(path);
            m = new Material(shader) { enableInstancing = true }; setup?.Invoke(m); AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
