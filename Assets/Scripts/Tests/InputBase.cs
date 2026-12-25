using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Mouse = UnityEngine.InputSystem.Mouse;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace HearthAndDominion.Tests
{
    /// <summary>A virtual mouse and keyboard for the real game scene, and ways to find things on the screen.</summary>
    public abstract class InputBase
    {
        protected Game game; protected Controls controls; protected RtsCamera rig; protected Camera cam; protected Mouse mouse; protected Keyboard keys; InputSettings.BackgroundBehavior background; InputSettings.EditorInputBehaviorInPlayMode editor;

        /// <summary>Begin a match right away, or wait in the start menu?</summary>
        protected virtual bool StartsAtOnce => true;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            background = InputSystem.settings.backgroundBehavior; editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            focus = Focus(() => true); SceneManager.sceneLoaded += Hold; yield return SceneManager.LoadSceneAsync("Game"); SceneManager.sceneLoaded -= Hold;
            // nobody notices the very first movement of a new mouse, so it already happens here
            mouse = InputSystem.AddDevice<Mouse>("Test Mouse"); keys = InputSystem.AddDevice<Keyboard>("Test Keyboard"); mouse.MakeCurrent(); keys.MakeCurrent();
            Find(); rig.EdgeScroll = false; yield return Point(new Vector2(2, 2)); yield return Point(new Vector2(3, 3)); if (StartsAtOnce) { game.Begin(3); game.Computers.Clear(); } yield return null; yield return null;
        }
        [TearDown] public void TearDown() { Focus(focus); InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keys); InputSystem.settings.backgroundBehavior = background; InputSystem.settings.editorInputBehaviorInPlayMode = editor; }
        protected static void Hold(Scene s, LoadSceneMode m) => Object.FindAnyObjectByType<Game>().AutoStart = false;
        // UI Toolkit drops input while the window has no focus, and a batch run never has a focused window. The remote flag is its own way around that.
        protected System.Func<bool> focus;
        protected static System.Func<bool> Focus(System.Func<bool> value)
        {
            var f = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.DefaultEventSystem").GetField("IsEditorRemoteConnected", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            Assert.IsNotNull(f, "UI Toolkit changed: find another way to test without focus"); var old = (System.Func<bool>)f.GetValue(null); f.SetValue(null, value); return old;
        }
        protected void Find() { game = Object.FindAnyObjectByType<Game>(); controls = Object.FindAnyObjectByType<Controls>(); rig = Object.FindAnyObjectByType<RtsCamera>(); cam = rig.GetComponent<Camera>(); }

        protected IEnumerator Point(Vector2 at, MouseButton? button = null) { var s = new MouseState { position = at }; if (button is { } b) s = s.WithButton(b); InputSystem.QueueStateEvent(mouse, s); yield return null; yield return null; }
        protected IEnumerator Click(Vector2 at, MouseButton button = MouseButton.Left) { yield return Point(at); yield return Point(at, button); yield return Point(at); }
        protected IEnumerator Press(Key key) { InputSystem.QueueStateEvent(keys, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return null; }
        protected IEnumerator Show(Vector3 p, float distance = 70) { rig.Look(20, distance); rig.Focus(p, true); yield return null; yield return null; }
        protected Vector2 At(Vector3 p) => cam.WorldToScreenPoint(p);
        protected void Run(float seconds) { for (float t = 0; t < seconds; t += .1f) game.Tick(.1f); }

        protected VisualElement Root => Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
        protected Vector2 Middle(VisualElement e) { var p = e.worldBound.center; var s = Root.panel.visualTree.worldBound.size; return new Vector2(p.x / s.x * Screen.width, (1 - p.y / s.y) * Screen.height); }
        protected Button Find(string text) => Root.Query<Button>().Where(b => b.text == text && b.worldBound.width > 0).ToList().OrderBy(b => b.enabledInHierarchy && b.pickingMode == PickingMode.Position ? 0 : 1).FirstOrDefault();

        protected IEnumerator Until(System.Func<bool> done, string what) { for (float t = 0; t < 40; t += Time.unscaledDeltaTime) { yield return null; if (done()) yield break; } Assert.Fail("nothing happened: " + what); }
        /// <summary>Waits for the scene of the loaded match.</summary>
        protected IEnumerator Loaded() { var old = game; yield return Until(() => !old && Object.FindAnyObjectByType<Game>() is { Running: true }, "loading"); Find(); rig.EdgeScroll = false; game.Computers.Clear(); for (int i = 0; i < 4; i++) yield return null; }
        protected IEnumerator Written(string name) { yield return Until(() => Saves.All().Exists(s => s.Name == name), "saving " + name); for (int i = 0; i < 3; i++) yield return null; }
        protected IEnumerator Type(string text) { foreach (char c in text) { InputSystem.QueueTextEvent(keys, c); yield return null; } }

        /// <summary>Saves a picture of the whole screen when HD_SHOTS points to a folder; otherwise does nothing.</summary>
        protected IEnumerator Shot(string name, int w = 1920, int h = 1080)
        {
            var folder = System.Environment.GetEnvironmentVariable("HD_SHOTS"); if (string.IsNullOrEmpty(folder)) yield break; var doc = Object.FindAnyObjectByType<UIDocument>(); cam = Object.FindAnyObjectByType<RtsCamera>().GetComponent<Camera>(); RenderTexture New() => new(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var world = New(); var ui = New(); var panel = doc.panelSettings; panel.targetTexture = ui; panel.clearColor = true; panel.colorClearValue = Color.clear; cam.targetTexture = world; for (int i = 0; i < 6; i++) yield return null; MatchBase.Save(world, System.IO.Path.Combine(folder, name + "-world.png"), false); MatchBase.Save(ui, System.IO.Path.Combine(folder, name + "-ui.png"), true); panel.targetTexture = null; panel.clearColor = false; cam.targetTexture = null; Object.Destroy(world); Object.Destroy(ui); for (int i = 0; i < 4; i++) yield return null;
        }
    }
}
