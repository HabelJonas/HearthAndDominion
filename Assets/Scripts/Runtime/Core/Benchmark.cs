using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Started with "-benchmark": two computers play up to a big town, then the frame rate is measured at several places, and the game closes. Silent, and the settings of the player stay as they are.</summary>
    public sealed class Benchmark : MonoBehaviour
    {
        public static bool On { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Look()
        {
            if (Application.isEditor || !System.Environment.GetCommandLineArgs().Contains("-benchmark")) return;
            On = true; AudioListener.volume = 0; Application.runInBackground = true; var go = new GameObject("Benchmark"); DontDestroyOnLoad(go); go.AddComponent<Benchmark>();
        }

        IEnumerator Start()
        {
            yield return null; yield return null; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var game = Game.Current; var rig = FindAnyObjectByType<RtsCamera>(); rig.enabled = false; // the pointer must not move the camera
            yield return Measure("menu", 3); game.Begin(new MatchSetup { Seed = 5, Human = CivKind.Greeks, Rival = CivKind.Germans, ComputerControlsHuman = true }); yield return null; yield return Measure("start at sea", 4);
            game.enabled = false; yield return Skip(game, 8); game.enabled = true; rig.Focus(game.Human.Home.transform.position, true); yield return Measure("small town, 8 min", 4);
            game.enabled = false; yield return Skip(game, 26); game.enabled = true; game.Fog.Revealed = true; rig.Look(20, 130); var home = game.Human.Home.transform.position;
            rig.Focus(home, true); yield return Measure("big town, 26 min", 5); rig.Look(20, 60); rig.Focus(home, true); yield return Measure("big town, close", 5); rig.Look(20, rig.MaxDistance); rig.Focus(home, true); yield return Measure("big town, far away", 5);
            rig.Look(20, 90); var wood = game.Nodes.Where(n => n.Kind == ResourceKind.Wood).OrderByDescending(n => game.Nodes.Count(o => o.Kind == ResourceKind.Wood && Game.Flat(o.Position, n.Position) < 25)).First(); rig.Focus(wood.Position, true); yield return Measure("deep forest", 5);
            Debug.Log("BENCHMARK done"); Application.Quit();
        }

        static IEnumerator Skip(Game game, float minute) { var watch = System.Diagnostics.Stopwatch.StartNew(); while (game.Clock < minute * 60 && game.Winner == null) { watch.Restart(); while (watch.ElapsedMilliseconds < 200 && game.Clock < minute * 60) game.Tick(.1f); yield return null; } }

        static IEnumerator Measure(string name, float seconds)
        {
            for (float t = 0; t < 1.5f; t += Time.unscaledDeltaTime) yield return null; var frames = new List<float>(); double cpu = 0, gpu = 0, tick = 0, most = 0; int n = 0; var timing = new FrameTiming[1]; int gc = System.GC.CollectionCount(0);
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                yield return null; frames.Add(Time.unscaledDeltaTime); FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { cpu += timing[0].cpuMainThreadFrameTime; gpu += timing[0].gpuFrameTime; n++; }
                double ms = Game.Current ? Game.Current.TickMilliseconds : 0; tick += ms; most = System.Math.Max(most, ms);
            }
            frames.Sort(); int c = frames.Count, w = Mathf.Max(1, c / 100); float all = frames.Sum() / c, slow = frames.Skip(c - w).Average(); n = Mathf.Max(1, n);
            Debug.Log($"BENCHMARK {name,-20} {1 / all,5:0} FPS, slowest 1% {1 / slow,4:0}, worst {frames[c - 1] * 1000:0.0} ms, main thread {cpu / n:0.0} ms, graphics {gpu / n:0.0} ms, rules {tick / c:0.00} ms (most {most:0.0}), {frames.Count(f => f > .0167f)} frames over 16.7 ms, {System.GC.CollectionCount(0) - gc} collections, {Screen.width}x{Screen.height}");
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath, "benchmark-" + name.Replace(' ', '-').Replace(",", "") + ".png")); yield return null; yield return null;
        }
    }
}
