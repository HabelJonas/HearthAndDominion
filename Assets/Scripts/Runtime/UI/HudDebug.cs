using System;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HearthAndDominion
{
    /// <summary>Technical figures at the top left: frame rate, where the time goes, and how much there is to draw. F3 shows and hides them.</summary>
    public sealed partial class Hud
    {
        VisualElement debug; Label rate, rateMore, debugNames, debugValues; readonly float[] frames = new float[300], sorted = new float[300]; int frameAt, frameCount; float debugTimer, since; int framesSince, searchesBefore; double searchMsBefore; readonly FrameTiming[] timing = new FrameTiming[1]; double cpu, gpu, tick, tickMost;
        ProfilerRecorder draws, triangles, memory; readonly StringBuilder names = new(), values = new();

        void BuildDebug(VisualElement parent)
        {
            debug = Box(parent, "panel debug"); var head = Box(debug, "debug-head"); rate = Text(head, "debug-rate"); rateMore = Text(head, "debug-more"); var table = Box(debug, "debug-table"); debugNames = Text(table, "debug-names"); debugValues = Text(table, "debug-values"); Text(debug, "debug-names", "F3 hides this");
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory"); Settings.Changed += ShowDebug; ShowDebug();
        }
        void ShowDebug() => Show(debug, Settings.Debug);
        void CloseDebug() { Settings.Changed -= ShowDebug; draws.Dispose(); triangles.Dispose(); memory.Dispose(); }

        /// <summary>Counts every frame; the text changes four times a second so that it can be read.</summary>
        void Measure()
        {
            if (Keyboard.current is { } k && k.f3Key.wasPressedThisFrame) { Settings.Debug = !Settings.Debug; Settings.Save(); }
            float dt = Time.unscaledDeltaTime; frames[frameAt] = dt; frameAt = (frameAt + 1) % frames.Length; frameCount = Mathf.Min(frameCount + 1, frames.Length); since += dt; framesSince++; if (!Settings.Debug) return;
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { cpu = cpu * .9 + timing[0].cpuMainThreadFrameTime * .1; gpu = gpu * .9 + timing[0].gpuFrameTime * .1; } tick = tick * .95 + Game.TickMilliseconds * .05; tickMost = Math.Max(tickMost * .997, Game.TickMilliseconds);
            if ((debugTimer -= dt) > 0) return; debugTimer = .25f; WriteDebug();
        }
        void WriteDebug()
        {
            float fps = framesSince / Mathf.Max(since, 1e-5f); Array.Copy(frames, sorted, frameCount); Array.Sort(sorted, 0, frameCount); float slow = 0; int n = Mathf.Max(1, frameCount / 100); for (int i = 0; i < n; i++) slow += sorted[frameCount - 1 - i] / n;
            rate.text = $"{fps:0} FPS"; rateMore.text = $"{1000 / Mathf.Max(fps, .01f):0.0} ms\nslowest 1%: {1 / Mathf.Max(slow, 1e-5f):0}"; rate.EnableInClassList("low", fps < 45); names.Clear(); values.Clear(); var g = Game; var nav = g.Map.Nav;
            void Row(string name, string value) { names.Append(name).Append('\n'); values.Append(value).Append('\n'); }
            Row("CPU / GPU", gpu > 0 ? $"{cpu:0.0} / {gpu:0.0} ms" : cpu > 0 ? $"{cpu:0.0} ms / -" : "-"); Row("Game rules", $"{tick:0.00} ms, up to {tickMost:0.0}"); int s = nav.Searches - searchesBefore; double ms = nav.Milliseconds - searchMsBefore; searchesBefore = nav.Searches; searchMsBefore = nav.Milliseconds; Row("Path searches", $"{s / Mathf.Max(since, .01f):0} / s, {(s > 0 ? ms / s : 0):0.0} ms each"); if (nav.DeadEnds > 0) Row("Dead ends", $"{nav.DeadEnds}");
            if (draws.Valid && draws.LastValue > 0) Row("Draw calls", $"{draws.LastValue:N0}"); if (triangles.Valid && triangles.LastValue > 0) Row("Triangles", $"{triangles.LastValue / 1e6:0.00} million"); Row("Trees, plants", $"{g.World.Forest.Drawn:N0} of {g.World.Forest.Count:N0}"); Row("Grass patches", $"{g.World.Meadow.Drawn:N0}");
            int units = 0, buildings = 0; foreach (var p in g.Players) { units += p.Entities.Count(e => e is Unit); buildings += p.Buildings.Count(); } Row("Units", $"{units}, animals {g.Wild.Entities.Count}"); Row("Buildings", $"{buildings}"); Row("Memory", $"{(memory.Valid && memory.LastValue > 0 ? memory.LastValue : UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()) / 1048576f:N0} MB, scripts {GC.GetTotalMemory(false) / 1048576f:0}");
            Row("Camera", $"{Rig.Pivot.x:0}, {Rig.Pivot.z:0}, away {Rig.Distance:0}"); Row("Island map", $"no. {g.Seed}, {(int)g.Clock / 60}:{(int)g.Clock % 60:00} min"); if (g.Setup.Winters) Row("Season", $"{(g.Year.IsWinter ? $"winter {g.Year.Winter}" : g.Year.Season.ToString().ToLowerInvariant())}{(g.Year.Ice > 0 ? $", {g.Year.Ice:0} m ice" : "")}"); Row("Screen", $"{Screen.width} x {Screen.height}, {Screen.currentResolution.refreshRateRatio.value:0} Hz"); Row("Graphics", Short(SystemInfo.graphicsDeviceName) + ", " + SystemInfo.graphicsDeviceType.ToString().Replace("Core", ""));
            debugNames.text = names.ToString().TrimEnd(); debugValues.text = values.ToString().TrimEnd(); since = 0; framesSince = 0;
        }
        static string Short(string card) { card = card.Replace("NVIDIA ", "").Replace("GeForce ", "").Replace("AMD ", "").Replace("Intel(R) ", ""); int cut = card.IndexOfAny(new[] { '(', '/' }); if (cut > 3) card = card.Substring(0, cut).Trim(); return card.Length > 18 ? card.Substring(0, 18) : card; }
    }
}
