using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace HearthAndDominion.Tests
{
    /// <summary>Starts real matches in the game scene and runs them faster than real time.</summary>
    public abstract class MatchBase
    {
        protected Game game; protected Player Me => game.Human; protected Player Foe => game.Players[1];
        protected static readonly CivKind[] Civs = { CivKind.Germans, CivKind.Greeks };

        [SetUp] public void HoldStart() => SceneManager.sceneLoaded += Hold;
        [TearDown] public void LetGo() { SceneManager.sceneLoaded -= Hold; Time.timeScale = 1; }
        static void Hold(Scene s, LoadSceneMode m) { var g = Object.FindAnyObjectByType<Game>(); if (g) g.AutoStart = false; }

        /// <summary>Loads the scene and starts a match. Without computers nobody moves unless the test says so.</summary>
        protected IEnumerator Load(int seed, bool computers = false, CivKind me = CivKind.Germans, CivKind foe = CivKind.Greeks, Difficulty level = Difficulty.Normal)
        {
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.AutoStart = false; Assert.IsFalse(game.Running, "the game waits for the menu");
            game.Begin(new MatchSetup { Seed = seed, Human = me, Rival = foe, Difficulty = level, ComputerControlsHuman = computers }); game.enabled = false; if (!computers) game.Computers.Clear(); yield return null;
        }

        protected bool Run(float seconds, System.Func<bool> until = null) { for (float t = 0; t < seconds; t += .1f) { game.Tick(.1f); if (until != null && until()) return true; } return until == null; }

        /// <summary>Both sides have a finished Hearth and full stores. The rival sits on another island.</summary>
        protected IEnumerator Settled(int seed, CivKind me = CivKind.Germans, CivKind foe = CivKind.Greeks, bool rich = true)
        {
            yield return Load(seed, false, me, foe); Island taken = null; foreach (var p in game.Players)
            {
                p.KnowsMap = true; var site = game.Map.Islands.Where(i => i != taken).SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(p.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, p.Ship.transform.position)).First();
                taken = game.Map.IslandAt(site.Position); Assert.IsTrue(p.Ship.Found(site), "founds"); Assert.IsTrue(Run(200, () => p.Hearth && p.Hearth.Complete), p.Name + " lights a Hearth: " + p.Ship.Status); if (rich) Rich(p);
            }
        }
        protected static void Rich(Player p) { foreach (var k in Balance.Resources) p.Stock.Add(k, 20000); }

        protected static Quaternion Toward(Vector3 from, Vector3 to) { var d = to - from; d.y = 0; return Quaternion.LookRotation(d); }
        /// <summary>Finds a legal place around the Hearth the way a player would and pays for the building.</summary>
        protected Building Put(Player p, BuildingKind kind, float near = 24, bool done = false)
        {
            string why = "", last = ""; var reasons = new Dictionary<string, int>(); var home = p.Home.transform.position;
            for (int i = 0; i < 2600; i++)
            {
                var q = game.Map.OnGround(home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (near + i * .05f)); if (q.x == home.x && q.z == home.z) continue; var turn = Toward(q, home); if (Balance.AtShore(kind) && !game.Map.FindShoreSite(q, 14, out q, out turn)) continue;
                if (!game.CanPlace(p, kind, q, turn, out why)) { last = why; reasons[why] = reasons.GetValueOrDefault(why) + 1; continue; }
                var b = game.PlaceBuilding(p, kind, q, turn); Assert.IsNotNull(b, "placed " + kind); if (done) { b.Work(1000); Assert.IsTrue(b.Complete, kind + " done"); } return b;
            }
            Assert.Fail($"no place for {kind}: {string.Join(", ", reasons.Select(r => r.Key + " x" + r.Value))}"); return null;
        }
        protected T Make<T>(Player p, UnitKind kind, Vector3 at) where T : Unit { game.Map.Nav.NearestOn(at, p.Home ? p.Home.Doorstep : at, 60, out var q); return (T)game.SpawnUnit(p, kind, game.Map.OnGround(typeof(T) == typeof(Ship) ? at : q)); }
        /// <summary>Open, flat ground on the island of this player.</summary>
        protected Vector3 Field(Player p, float room = 14, float near = 45)
        {
            for (int i = 0; i < 4000; i++) { var q = p.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (near + i * .03f); bool ok = true; for (int a = 0; a < 16 && ok; a++) { var e = q + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * room * (a < 8 ? 1 : .5f); ok = game.Map.Nav.IsWalkable(e) && game.Map.Nav.SameRegion(e, p.Home.Doorstep); } if (ok) return game.Map.OnGround(q); }
            Assert.Fail("no open field"); return default;
        }
        protected static int Have(Player p, UnitKind k) => p.Entities.Count(e => e is Unit { Alive: true } u && u.Kind == k);
        /// <summary>Removes all wild animals, for tests that need quiet.</summary>
        protected void Calm() { foreach (var h in game.Herds) h.Members.Clear(); foreach (var e in game.Wild.Entities) Object.Destroy(e.gameObject); game.Wild.Entities.Clear(); game.Herds.Clear(); }

        /// <summary>Saves a picture with the HUD when HD_SHOTS points to a folder; otherwise does nothing.</summary>
        protected IEnumerator Shot(string name, RtsCamera rig, Vector3 at, float yaw, float distance)
        {
            var folder = System.Environment.GetEnvironmentVariable("HD_SHOTS"); if (string.IsNullOrEmpty(folder)) yield break;
            rig.Look(yaw, distance); rig.Focus(at, true); game.Fog?.Fade(10); game.enabled = false; var cam = rig.GetComponent<Camera>(); var doc = Object.FindAnyObjectByType<UIDocument>();
            var world = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var ui = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var panel = doc.panelSettings; panel.targetTexture = ui; panel.clearColor = true; panel.colorClearValue = Color.clear; cam.targetTexture = world;
            for (int i = 0; i < 12; i++) yield return null;
            var probe = new Texture2D(1, 1); var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) { cam.Render(); RenderTexture.active = world; probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); } Debug.Log($"PLAYTEST speed {name}: {clock.Elapsed.TotalMilliseconds / 40:0.0} ms per picture at 1920x1080"); Object.Destroy(probe);
            Save(world, Path.Combine(folder, name + "-world.png"), false); Save(ui, Path.Combine(folder, name + "-ui.png"), true); panel.targetTexture = null; panel.clearColor = false; cam.targetTexture = null; Object.Destroy(world); Object.Destroy(ui);
        }
        internal static void Save(RenderTexture rt, string path, bool alpha) { RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; Object.Destroy(t); }
    }
}
