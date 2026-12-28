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
        /// <summary>Set this before the match is loaded, for tests that need winters.</summary>
        protected bool winters;
        /// <summary>The same for goods and mood.</summary>
        protected bool goods;
        /// <summary>More peoples, and who stands where.</summary>
        protected CivKind[] more = { }; protected int friends; protected bool leagued;
        protected static readonly CivKind[] Civs = { CivKind.Germans, CivKind.Greeks };

        [SetUp] public void HoldStart() { SceneManager.sceneLoaded += Hold; more = new CivKind[0]; friends = 0; leagued = false; }
        /// <summary>For tests that only make worlds: nothing of the match before may go on in them.</summary>
        internal static void Leave() { var s = SceneManager.GetSceneByName("Game"); if (s.isLoaded) foreach (var o in s.GetRootGameObjects()) o.SetActive(false); }
        [TearDown] public void LetGo() { SceneManager.sceneLoaded -= Hold; Time.timeScale = 1; }
        static void Hold(Scene s, LoadSceneMode m) { var g = Object.FindAnyObjectByType<Game>(); if (g) g.AutoStart = false; }

        /// <summary>Loads the scene and starts a match. Without computers nobody moves unless the test says so.</summary>
        protected IEnumerator Load(int seed, bool computers = false, CivKind me = CivKind.Germans, CivKind foe = CivKind.Greeks, Difficulty level = Difficulty.Normal)
        {
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.AutoStart = false; Assert.IsFalse(game.Running, "the game waits for the menu");
            game.Begin(new MatchSetup { Seed = seed, Human = me, Rival = foe, Difficulty = level, ComputerControlsHuman = computers, Winters = winters, Goods = goods, More = more, Friends = friends, Leagued = leagued }); game.enabled = false; if (!computers) game.Computers.Clear(); yield return null;
        }

        protected bool Run(float seconds, System.Func<bool> until = null) { for (float t = 0; t < seconds; t += .1f) { game.Tick(.1f); if (until != null && until()) return true; } return until == null; }

        /// <summary>Both sides have a finished Hearth and full stores. The rival sits on another island.</summary>
        protected IEnumerator Settled(int seed, CivKind me = CivKind.Germans, CivKind foe = CivKind.Greeks, bool rich = true)
        {
            yield return Load(seed, false, me, foe); var taken = new HashSet<Island>(); foreach (var p in game.Players)
            {
                p.KnowsMap = true; var site = game.Map.Islands.Where(i => !taken.Contains(i)).SelectMany(i => game.Map.HearthSites(i)).Where(s => game.Map.Nav.SameRegion(p.Ship.transform.position, s.Anchorage)).OrderBy(s => Game.Flat(s.Anchorage, p.Ship.transform.position)).First();
                taken.Add(game.Map.IslandAt(site.Position)); Assert.IsTrue(p.Ship.Found(site), "founds"); Assert.IsTrue(Run(200, () => p.Hearth && p.Hearth.Complete), p.Name + " lights a Hearth: " + p.Ship.Status); if (rich) Rich(p);
            }
        }
        protected static void Rich(Player p) { foreach (var k in Balance.Resources) p.Stock.Add(k, 20000); }

        protected static Quaternion Toward(Vector3 from, Vector3 to) { var d = to - from; d.y = 0; return Quaternion.LookRotation(d); }
        static float Near(Player p, BuildingKind kind, Vector3 q, Quaternion turn) { Game.Fit(kind, ref q, ref turn); var foot = Game.FootOf(kind, q, turn); return p.Buildings.Min(b => b.Foot.Gap(foot)); }
        /// <summary>Finds a legal place around the Hearth the way a player would and pays for the building. With a street, there is room for one on all sides.</summary>
        protected Building Put(Player p, BuildingKind kind, float near = 24, bool done = false, float street = 0)
        {
            string why = "", last = ""; var reasons = new Dictionary<string, int>(); var home = p.Home.transform.position;
            for (int i = 0; i < 2600; i++)
            {
                var q = game.Map.OnGround(home + Quaternion.Euler(0, i * 37, 0) * Vector3.forward * (near + i * .05f)); if (q.x == home.x && q.z == home.z) continue; var turn = Toward(q, home); if (Balance.AtShore(kind) && !game.Map.FindShoreSite(kind, q, 14, out q, out turn)) continue;
                if (!game.CanPlace(p, kind, q, turn, out why) || street > 0 && Near(p, kind, q, turn) < street) { last = why ??= "no street"; reasons[why] = reasons.GetValueOrDefault(why) + 1; continue; }
                var b = game.PlaceBuilding(p, kind, q, turn); Assert.IsNotNull(b, "placed " + kind); if (done) { b.Work(1000); Assert.IsTrue(b.Complete, kind + " done"); } return b;
            }
            Assert.Fail($"no place for {kind}: {string.Join(", ", reasons.Select(r => r.Key + " x" + r.Value))}"); return null;
        }
        protected T Make<T>(Player p, UnitKind kind, Vector3 at) where T : Unit { game.Map.Nav.NearestOn(at, p.Home ? p.Home.Doorstep : at, 60, out var q); return (T)game.SpawnUnit(p, kind, typeof(T) == typeof(Ship) ? game.Map.OnGround(at) : game.OnFloor(q)); }
        /// <summary>Open, flat ground on the island of this player.</summary>
        protected Vector3 Field(Player p, float room = 14, float near = 45)
        {
            for (int i = 0; i < 4000; i++) { var q = p.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (near + i * .03f); bool ok = true; for (int a = 0; a < 16 && ok; a++) { var e = q + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * room * (a < 8 ? 1 : .5f); ok = game.Map.Nav.IsWalkable(e) && game.Map.Nav.SameRegion(e, p.Home.Doorstep); } if (ok) return game.Map.OnGround(q); }
            Assert.Fail("no open field"); return default;
        }
        protected static void Finish(IEnumerable<Building> all) { foreach (var b in all.ToList()) if (b && !b.Complete) b.Work(5000); }
        /// <summary>A closed ring of walls around a place. Returns its pieces.</summary>
        protected List<Building> Ring(Player p, BuildingKind kind, Vector3 at, float half)
        {
            var c = new[] { new Vector3(-half, 0, -half), new Vector3(half, 0, -half), new Vector3(half, 0, half), new Vector3(-half, 0, half) }; var made = new List<Building>(); for (int i = 0; i < 4; i++) { var line = game.WallLine(p, kind, at + c[i], at + c[(i + 1) % 4]); Assert.IsTrue(line.All(s => s.Problem == null), "side " + i + ": " + string.Join(", ", line.Select(s => s.Problem ?? "ok").Distinct())); made.AddRange(game.PlaceWall(p, kind, at + c[i], at + c[(i + 1) % 4])); } Finish(made); return made;
        }
        /// <summary>Open ground of the own island where a ring of walls can stand, with room around it. The middle of a square.</summary>
        protected Vector3 Site(float half, float room, float near = 45, Player who = null)
        {
            who ??= Me;
            for (int i = 0; i < 5000; i++)
            {
                var q = who.Home.Doorstep + Quaternion.Euler(0, i * 41, 0) * Vector3.forward * (near + i * .03f); q = Raster.Middle(Raster.At(q)); bool ok = true; for (int a = 0; a < 24 && ok; a++) { var e = q + Quaternion.Euler(0, a * 45, 0) * Vector3.forward * room * (1 - a / 8 * .3f); ok = game.Map.Nav.IsWalkable(e) && game.Map.Nav.SameRegion(e, who.Home.Doorstep); }
                var c = new[] { new Vector3(-half, 0, -half), new Vector3(half, 0, -half), new Vector3(half, 0, half), new Vector3(-half, 0, half) }; for (int k = 0; k < 4 && ok; k++) ok = game.WallLine(who, BuildingKind.Palisade, q + c[k], q + c[(k + 1) % 4]).All(s => s.Problem == null); for (int k = -1; k <= 1 && ok; k++) ok = game.WallLine(who, BuildingKind.Palisade, q + new Vector3(-half - 3, 0, k * 6), q + new Vector3(half + 3, 0, k * 6)).All(s => s.Problem == null); if (ok) return game.Map.OnGround(q);
            }
            Assert.Fail("no place for a ring"); return default;
        }
        protected T At<T>(Player p, UnitKind k, Vector3 at) where T : Unit => (T)game.SpawnUnit(p, k, game.Map.OnGround(at));

        /// <summary>A fight for a small fortress: archers on the walls and on ladders, a gate, towers, rams, a siege tower with troops on the bridge, and stones in the air.</summary>
        protected IEnumerator Siege(int seed)
        {
            yield return Settled(seed, Civs[seed % 2], Civs[(seed + 1) % 2]); Calm(); game.Fog.Revealed = true; foreach (var p in game.Players) { p.Reach(Age.Dominion); p.KnowsMap = true; } var at = Site(15, 30, 75); var ring = Ring(Me, BuildingKind.Wall, at, 15); Finish(new[] { game.PlaceGate(Me, BuildingKind.Gate, at + new Vector3(15, 0, 2), Quaternion.identity), game.PlaceGate(Me, BuildingKind.BallistaTower, at + new Vector3(15, 0, 15), Quaternion.identity), game.PlaceGate(Me, BuildingKind.FireTower, at + new Vector3(-15, 0, -15), Quaternion.identity) });
            Building Side(float x) => ring.First(b => b && b.transform.position.z > at.z + 14 && Mathf.Abs(b.transform.position.x - at.x - x) < 1); for (int i = 0; i < 3; i++) Assert.IsTrue(At<Soldier>(Me, UnitKind.Archer, at + new Vector3(i * 1.5f - 4, 0, 5)).Man(Side(6))); Assert.IsTrue(At<Villager>(Me, UnitKind.Hunter, at + new Vector3(-9, 0, 4)).Guard(Side(-6))); for (int i = 0; i < 4; i++) At<Soldier>(Me, UnitKind.Spearman, at + new Vector3(i * 2 - 3, 0, 0));
            var belfry = At<Soldier>(Foe, UnitKind.SiegeTower, at + new Vector3(0, 0, 25)); belfry.Assault(Side(0)); Assert.IsTrue(Run(40, () => belfry.Docked), "docks: " + belfry.Status); for (int i = 0; i < 9; i++) { var s = At<Soldier>(Foe, UnitKind.Spearman, at + new Vector3(i - 4, 0, 24)); if (i % 3 == 0) s.AttackMove(at); else s.MoveTo(at); } for (int i = 0; i < 2; i++) At<Soldier>(Foe, UnitKind.Ram, at + new Vector3(-9 - i * 5, 0, 23)).Assault(Side(-6 - i * 6)); Assert.IsTrue(game.Map.Nav.NearestOn(at + new Vector3(12, 0, 58), at, 40, out var dry)); At<Soldier>(Foe, UnitKind.Catapult, dry).Assault(Side(12)); At<Soldier>(Foe, UnitKind.Ballista, at + new Vector3(4, 0, 40)).Assault(belfry.Docked);
            for (int i = 0; i < 2; i++) { var bow = At<Soldier>(Me, UnitKind.Archer, at + new Vector3(8 + i, 0, -9)); var post = ring.First(b => b.Here() && b.transform.position.z < at.z - 14); Assert.IsTrue(bow.Man(post), $"{bow.transform.position - at} to {post.transform.position - at}, {post.Shape}, free {post.FreePost(bow, bow.transform.position)}, walkable {game.Map.Nav.IsWalkable(bow.transform.position)}"); } for (int i = 0; i < 400; i++) { game.Tick(.1f); if (Foe.Soldiers.Any(s => s.Climbs)) break; } Assert.IsTrue(Foe.Soldiers.Any(s => s.Climbs), "someone is on the bridge: " + string.Join(", ", Foe.Soldiers.Select(s => s.Status)));
        }
        /// <summary>What somebody says they are doing.</summary>
        protected static string Doing(Unit u) => u switch { Villager v => v.Status, Soldier s => s.Status, Monk m => m.Status, Ship s => s.Status, _ => "" };
        protected static int Have(Player p, UnitKind k) => p.Entities.Count(e => e is Unit { Alive: true } u && u.Kind == k);
        /// <summary>Removes all wild animals, for tests that need quiet.</summary>
        protected void Calm() { foreach (var h in game.Herds) h.Members.Clear(); foreach (var e in game.Wild.Entities) Object.Destroy(e.gameObject); game.Wild.Entities.Clear(); game.Herds.Clear(); }

        /// <summary>Saves a picture with the HUD when HD_SHOTS points to a folder; otherwise does nothing.</summary>
        protected IEnumerator Shot(string name, RtsCamera rig, Vector3 at, float yaw, float distance, float tilt = 0)
        {
            var folder = System.Environment.GetEnvironmentVariable("HD_SHOTS"); if (string.IsNullOrEmpty(folder)) yield break;
            rig.Look(yaw, distance, tilt); rig.Focus(at, true); game.Fog?.Fade(10); game.enabled = false; var cam = rig.GetComponent<Camera>(); var doc = Object.FindAnyObjectByType<UIDocument>();
            var world = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var ui = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var panel = doc.panelSettings; panel.targetTexture = ui; panel.clearColor = true; panel.colorClearValue = Color.clear; cam.targetTexture = world;
            for (int i = 0; i < 12; i++) yield return null;
            var probe = new Texture2D(1, 1); var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 40; i++) { cam.Render(); RenderTexture.active = world; probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); } Debug.Log($"PLAYTEST speed {name}: {clock.Elapsed.TotalMilliseconds / 40:0.0} ms per picture at 1920x1080"); Object.Destroy(probe);
            Save(world, Path.Combine(folder, name + "-world.png"), false); Save(ui, Path.Combine(folder, name + "-ui.png"), true); panel.targetTexture = null; panel.clearColor = false; cam.targetTexture = null; Object.Destroy(world); Object.Destroy(ui);
        }
        internal static void Save(RenderTexture rt, string path, bool alpha) { RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); File.WriteAllBytes(path, t.EncodeToPNG()); RenderTexture.active = null; Object.Destroy(t); }
    }
}
