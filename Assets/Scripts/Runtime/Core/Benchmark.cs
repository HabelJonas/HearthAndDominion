using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>Started with "-benchmark": two computers play up to a big town, then the frame rate is measured at several places, and the game closes. Silent, and the settings of the player stay as they are. With "-match file" the town is kept in that file and used again by later runs, so that two versions of the game can be compared with the very same town. "-narrow" makes the smaller islands of older versions. "-battle" measures only the battle in it, and "-winter 3" puts that town into the third winter.</summary>
    public sealed class Benchmark : MonoBehaviour
    {
        public static bool On { get; private set; }
        /// <summary>No sound, no autosave: a run that nobody plays.</summary>
        internal static void Quiet() { On = true; AudioListener.volume = 0; Application.runInBackground = true; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Look()
        {
            if (Application.isEditor || !System.Environment.GetCommandLineArgs().Contains("-benchmark")) return;
            Quiet(); var go = new GameObject("Benchmark"); DontDestroyOnLoad(go); go.AddComponent<Benchmark>();
        }

        IEnumerator Start()
        {
            yield return null; yield return null; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; var game = Game.Current; var rig = FindAnyObjectByType<RtsCamera>(); rig.enabled = false; // the pointer must not move the camera
            var words = System.Environment.GetCommandLineArgs().ToList(); int at = words.IndexOf("-match"); string kept = at >= 0 && at + 1 < words.Count ? words[at + 1] : null; bool same = kept != null && System.IO.File.Exists(kept); at = words.IndexOf("-winter"); int winter = at >= 0 && at + 1 < words.Count && int.TryParse(words[at + 1], out int number) ? Mathf.Clamp(number, 0, Balance.Winters) : 0;
            if (same)
            {
                Game.Pending = System.IO.File.ReadAllBytes(kept); UnityEngine.SceneManagement.SceneManager.LoadScene("Game"); yield return null; yield return null; game = Game.Current; if (!game || !game.Running) { Debug.LogError($"BENCHMARK loading failed: {Game.LoadProblem}"); Application.Quit(); yield break; }
                rig = FindAnyObjectByType<RtsCamera>(); rig.enabled = false; game.Fog.Revealed = true; if (winter > 0) { game.Setup.Winters = true; game.TurnTo(Year.Begins(winter) + 90); foreach (var p in game.Players) p.Stock.Add(ResourceKind.Wood, 1e5f); } yield return words.Contains("-battle") ? Battle(game, rig) : Town(game, rig); Debug.Log("BENCHMARK done"); Application.Quit(); yield break;
            }
            yield return Measure("menu", 3); var setup = new MatchSetup { Seed = 5, Human = CivKind.Greeks, Rival = CivKind.Germans, ComputerControlsHuman = true, Broad = !words.Contains("-narrow") }; if (words.Contains("-four")) { setup.Put(2, CivKind.Germans); setup.Put(3, CivKind.Greeks); setup.Goods = true; } game.Begin(setup); yield return null; yield return Measure("start at sea", 4);
            game.enabled = false; yield return Skip(game, 8); game.enabled = true; rig.Focus(game.Human.Home.transform.position, true); yield return Measure("small town, 8 min", 4);
            game.enabled = false; yield return Skip(game, 26); game.enabled = true; if (kept != null) System.IO.File.WriteAllBytes(kept, game.Save());
            yield return Town(game, rig); yield return LoadAgain(game); Debug.Log("BENCHMARK done"); Application.Quit();
        }

        static IEnumerator Town(Game game, RtsCamera rig)
        {
            game.Fog.Revealed = true; rig.Look(20, 130); var home = game.Human.Home.transform.position;
            rig.Focus(home, true); yield return Measure("big town, 26 min", 5); rig.Look(20, 60); rig.Focus(home, true); yield return Measure("big town, close", 5); rig.Look(20, rig.MaxDistance); rig.Focus(home, true); yield return Measure("big town, far away", 5);
            rig.Look(200, 110, -99); rig.Focus(home, true); yield return Measure("big town, along the ground", 5); rig.Look(290, rig.MaxDistance, -99); rig.Focus(home, true); yield return Measure("big town, to the horizon", 5);
            rig.Look(20, 130); rig.Focus(home, true); foreach (var b in game.Human.Buildings.Where(b => b.Complete && !b.IsWall).OrderBy(b => Game.Flat(b.transform.position, home)).Take(20).ToList()) b.Ignite(-1); yield return Measure("20 fires", 6);
            for (int i = 0; i < 3; i++) { var watch = System.Diagnostics.Stopwatch.StartNew(); int size = game.Save().Length; Debug.Log($"BENCHMARK saving {watch.Elapsed.TotalMilliseconds:0.0} ms, {size / 1024} KB"); yield return null; }
            rig.Look(20, 90); var wood = game.Nodes.Where((n, i) => i % 16 == 0 && n.Kind == ResourceKind.Wood).OrderByDescending(n => game.Nodes.Count(o => o.Kind == ResourceKind.Wood && Game.Flat(o.Position, n.Position) < 25)).First(); rig.Focus(wood.Position, true); yield return Measure("deep forest", 5); yield return Battle(game, rig);
        }

        /// <summary>A hundred soldiers of each people in front of the Hearth, in a fight that nobody loses: everybody is healed at once, so the measure stays the same.</summary>
        static IEnumerator Battle(Game game, RtsCamera rig)
        {
            var home = game.Human.Home.transform.position; Vector3 at = home; int best = -1; for (int a = 0; a < 24; a++) { var q = home + Quaternion.Euler(0, a * 15, 0) * Vector3.forward * 26; int free = 0; for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++) if (game.Map.Nav.SameRegion(home + Vector3.forward * 9, q + new Vector3(x * 5, 0, z * 5))) free++; if (free > best) { best = free; at = q; } }
            var men = new List<Unit>(); foreach (var p in game.Players.Take(2))
            {
                float s = p == game.Human ? -1 : 1; int row = 0; foreach (var (kind, n) in new[] { (UnitKind.Champion, 12), (UnitKind.Spearman, 36), (UnitKind.Rider, 16), (UnitKind.Archer, 24), (UnitKind.Monk, 6), (UnitKind.Beast, 6) })
                {
                    float gap = kind is UnitKind.Rider or UnitKind.Champion ? 3 : kind == UnitKind.Beast ? 5 : 2.1f; int wide = Mathf.RoundToInt(29 / gap); for (int i = 0; i < n; i++) { var u = game.SpawnUnit(p, kind, game.Map.OnGround(at + new Vector3((i % wide - (wide - 1) / 2f) * gap, 0, s * (7 + (row + i / wide) * 2.6f)))); if (u is Soldier f) f.AttackMove(at - Vector3.forward * s * 16); men.Add(u); } row += (n + wide - 1) / wide;
                }
            }
            var healer = rig.StartCoroutine(Heal()); IEnumerator Heal() { while (true) { foreach (var u in men) if (u) u.Heal(1e6f); yield return null; } }
            rig.Look(20, 60); rig.Focus(at, true); for (float t = 0; t < 5; t += Time.unscaledDeltaTime) yield return null; yield return Measure("battle, close", 4); rig.Look(20, 130); rig.Focus(at, true); yield return Measure("battle, 200 soldiers", 4); rig.StopCoroutine(healer); foreach (var u in men) if (u) { u.Owner.Entities.Remove(u); Destroy(u.gameObject); }
        }

        /// <summary>The match goes through a real file and a new scene, in a folder of its own: the saves of the player stay as they are.</summary>
        IEnumerator LoadAgain(Game game)
        {
            string own = System.IO.Path.Combine(Application.temporaryCachePath, "benchmark-saves"); Saves.Folder = own; string Sum(Game g) => $"{g.Clock:0.00} s, {string.Join(" | ", g.Players.Select(p => $"{p.Age}, {p.People} people, {p.Buildings.Count()} buildings, {string.Join(" ", Balance.Resources.Select(k => p.Stock[k].ToString("0.0")))}"))}, {g.Nodes.Count} sources";
            game.enabled = false; string before = Sum(game); Saves.Write(new SavedGame { Name = "Benchmark", Clock = game.Clock }, game.Save()); Saves.Finish(); var file = Saves.All().FirstOrDefault(); if (file == null || !Saves.Read(file, out var match, out var problem)) { Debug.LogError("BENCHMARK the saved match cannot be read"); yield break; }
            long size = new System.IO.FileInfo(file.Path).Length / 1024; var watch = System.Diagnostics.Stopwatch.StartNew(); Game.Pending = match; UnityEngine.SceneManagement.SceneManager.LoadScene("Game"); yield return null; yield return null; var again = Game.Current; long took = watch.ElapsedMilliseconds; Saves.Delete(file); System.IO.Directory.Delete(own);
            if (!again || again == game || !again.Running) { Debug.LogError($"BENCHMARK loading failed: {Game.LoadProblem}"); yield break; }
            again.enabled = false; Debug.Log($"BENCHMARK loading {took} ms from a file of {size} KB"); Debug.Log($"BENCHMARK before {before}"); Debug.Log($"BENCHMARK loaded {Sum(again)}"); again.enabled = true; FindAnyObjectByType<RtsCamera>().enabled = false; yield return Measure("after loading", 5); Debug.Log($"BENCHMARK later  {Sum(again)}");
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
