using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Builds scenes that show everything at once. Pictures are only saved when HD_SHOTS points to a folder.</summary>
    public sealed class PictureTests : MatchBase
    {
        RtsCamera rig; Controls controls;
        /// <summary>Pictures show the land without circles.</summary>
        [SetUp] public void WithoutCircles() => Settings.Ranges = false;
        [TearDown] public void WithCircles() => Settings.Ranges = true;
        void Find() { rig = Object.FindAnyObjectByType<RtsCamera>(); controls = Object.FindAnyObjectByType<Controls>(); rig.EdgeScroll = false; game.Fog.Revealed = true; }

        /// <summary>The landscape alone: the thickest forest, the shore and the whole of an island for each kind of land.</summary>
        /// <summary>The first minute of every match: the ship sails, and turns.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Voyage()
        {
            yield return Load(5, false, CivKind.Germans); var rig = Object.FindAnyObjectByType<RtsCamera>(); game.Fog.Revealed = true; var ship = Me.Ship; var sea = ship.transform.position; var goal = sea; for (int i = 0; i < 16; i++) { var q = sea + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * 150; if (game.Map.Nav.IsDeep(sea, q)) goal = q; } ship.MoveTo(goal); game.enabled = false;
            for (int i = 0; i < 160; i++) { game.Tick(Time.deltaTime); yield return null; if (game.Clock > 7) break; } while (game.Clock < 8) { game.Tick(Time.deltaTime); yield return null; } yield return Shot("voyage-1", rig, ship.transform.position - ship.transform.forward * 14, ship.transform.eulerAngles.y + 35, 95);
            ship.MoveTo(sea + Quaternion.Euler(0, 70, 0) * (goal - sea)); float until = game.Clock + 7; while (game.Clock < until) { game.Tick(Time.deltaTime); yield return null; } yield return Shot("voyage-2", rig, ship.transform.position - ship.transform.forward * 10, ship.transform.eulerAngles.y - 50, 55);
        }

        /// <summary>The same town before and after loading, and the menus with saved games.</summary>
        [UnityTest, Timeout(170000)]
        public IEnumerator SavedTown()
        {
            foreach (var s in Saves.All()) Saves.Delete(s); yield return Load(5, true, CivKind.Greeks, CivKind.Germans); var rig = Object.FindAnyObjectByType<RtsCamera>(); while (game.Clock < 60 * 16) { for (int i = 0; i < 300; i++) game.Tick(.1f); yield return null; }
            var home = Me.Home.transform.position; for (int i = 0; i < 60; i++) { game.Tick(.1f); yield return new WaitForSeconds(.05f); } yield return Shot("save-1-before", rig, home, 25, 105); game.enabled = false; Debug.Log($"PLAYTEST wrecks and corpses still on screen: {game.Effects.transform.childCount}, rival ships shown {Foe.Ships.Count(s => s.Shown)}"); var data = game.Save(); byte[] photo = null;
            { var cam = rig.GetComponent<Camera>(); var rt = new RenderTexture(384, 216, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; var t = new Texture2D(384, 216, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 384, 216), 0, 0); RenderTexture.active = null; photo = t.EncodeToJPG(82); }
            int k = 0; foreach (var name in new[] { "Harbour of the Greeks", "Autosave 2", "Before the big landing", "Quick save", "Greeks, Stronghold Age, 16 min" }) { Saves.Write(new SavedGame { Name = name, Clock = 300 + 160 * k, Human = CivKind.Greeks, Rival = CivKind.Germans, Difficulty = (Difficulty)(k % 4), Age = (Age)(k / 2), People = 9 + k * 8, Picture = photo }, data); Saves.Finish(); k++; } System.IO.File.WriteAllText(System.IO.Path.Combine(Saves.Folder, "Old village.save"), "nothing useful"); while (Saves.Finished(out _, out _)) { }
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); rig = Object.FindAnyObjectByType<RtsCamera>(); yield return null; yield return Shot("save-2-start", rig, Vector3.zero, 25, 105); var hud = Object.FindAnyObjectByType<Hud>(); hud.ShowSaves(true); yield return null; yield return Shot("save-3-load", rig, Vector3.zero, 25, 105); hud.ShowSaves(false);
            game.Resume(data); game.enabled = false; yield return null; Debug.Log($"PLAYTEST rival ships shown after loading {Foe.Ships.Count(s => s.Shown)}"); yield return Shot("save-4-after", rig, home, 25, 105); hud.ToggleMenu(); yield return Shot("save-5-pause", rig, home, 25, 105); hud.ShowSaves(true, true); yield return null; yield return Shot("save-6-save", rig, home, 25, 105); hud.ShowSaves(false); hud.ShowSettings(true); yield return Shot("save-7-settings", rig, home, 25, 105);
        }

        [UnityTest]
        public IEnumerator Nature([Values(Biome.Temperate, Biome.Mediterranean, Biome.Highland, Biome.Tropical)] Biome biome)
        {
            yield return Settled(3); Find(); controls.Select(); var map = game.Map; var island = map.Islands.Where(i => i.Biome == biome).OrderByDescending(i => i.Radius).First(); var c = map.OnGround(new Vector3(island.Center.x, 0, island.Center.y)); string n = "nature-" + biome.ToString().ToLowerInvariant(); Vector3 wood = c, shore = c; float most = -1, near = 1e9f;
            for (float z = -island.Radius; z < island.Radius; z += 6) for (float x = -island.Radius; x < island.Radius; x += 6) { var p = map.OnGround(c + new Vector3(x, 0, z)); if (map.IslandAt(p) != island) continue; int trees = game.Nodes.Count(k => k.Kind == ResourceKind.Wood && Game.Flat(k.Position, p) < 26); if (trees > most) { most = trees; wood = p; } float s = Mathf.Abs(p.y - 1.6f) * 30 + Vector2.Angle(new Vector2(x, z), new Vector2(.3f, -1)); if (s < near) { near = s; shore = p; } }
            Debug.Log($"PLAYTEST {n}: {most} trees within 26 m, {game.Nodes.Count(k => k.Kind == ResourceKind.Wood)} trees on the map, {map.Decor.Count} plants and stones"); yield return Shot(n + "-1-forest", rig, wood, 25, 85); yield return Shot(n + "-2-shore", rig, shore, 20, 75); yield return Shot(n + "-3-island", rig, c, 25, 210); yield return Shot(n + "-4-close", rig, Vector3.Lerp(wood, shore, .3f), 60, 38);
        }

        /// <summary>What others left behind, each from close up, and crows where many have died.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator Remains()
        {
            yield return Settled(3); Find(); controls.Select(); foreach (var model in new[] { "OldWall", "OldTemple", "OldGraves", "OldStones", "OldWreck", "OldBattle", "OldCairn", "OldBones" }) { var d = game.Map.Decor.Where(x => x.Model == model).OrderBy(x => game.Map.Nodes.Count(n => n.Kind == ResourceKind.Wood && Game.Flat(n.Position, x.Position) < 26)).First(); yield return Shot("old-" + model.Substring(3).ToLowerInvariant(), rig, d.Position, d.Turn + 160, 34); }
            var at = Field(Me, 14, 60); rig.Look(20, 40); rig.Focus(at, true); for (int i = 0; i < 12; i++) Make<Soldier>(i % 2 == 0 ? Foe : Me, UnitKind.Spearman, at + Quaternion.Euler(0, i * 77, 0) * Vector3.forward * (2 + i * .5f)).Hurt(1e6f, null); game.Tick(.1f); Time.timeScale = 4; for (float until = Time.time + 24; Time.time < until && game.Crows.Around(at, 14, out _, true) < 5;) yield return null; Time.timeScale = 1; yield return Shot("old-crows", rig, at, 20, 34);
        }

        /// <summary>Every movement as a strip of eight moments, to judge the poses. Rows float in the air in front of a plain background.</summary>
        [UnityTest]
        public IEnumerator Movements([Values(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17)] int page)
        {
            yield return Settled(2); Find(); var rows = new List<(string model, float scale, string weapon, string tool, string load, Act act, float speed, int blows)>(); void Row(string m, Act a, string weapon = null, string tool = null, string load = null, float speed = 0, int blows = 0, float scale = 1.5f) => rows.Add((m, scale, weapon, tool, load, a, speed, blows));
            switch (page)
            {
                case 0: Row("GermanVillager2", Act.None, speed: 2.5f); Row("GreekVillager5", Act.None, speed: 7); Row("GermanVillager", Act.Chop, tool: "ToolAxe"); Row("GreekVillager", Act.Split, tool: "ToolAxe"); Row("GermanVillager4", Act.Mine, tool: "ToolPick"); break;
                case 1: Row("GreekVillager2", Act.Berries, tool: "ToolBasket"); Row("GermanVillager6", Act.Hoe, tool: "ToolHoe"); Row("GreekVillager3", Act.Scythe, tool: "ToolScythe"); Row("GermanVillager3", Act.Haul); Row("GreekVillager4", Act.Fish, tool: "ToolRod"); break;
                case 2: Row("GermanVillager5", Act.Hammer, tool: "ToolHammer"); Row("GreekHunter", Act.Butcher, "Bow", "ToolKnife"); Row("GermanMonk", Act.Pray, "Crozier"); Row("GermanVillager2", Act.Pray); Row("GreekVillager6", Act.Pray); break;
                case 3: Row("GermanVillager", Act.None, load: "LoadWood", speed: 6); Row("GreekVillager4", Act.None, load: "LoadWater", speed: 6); Row("GermanVillager6", Act.None, load: "LoadFood", speed: 6); Row("GermanSpearman", Act.None, "Spear", speed: 6); Row("GreekArcher", Act.None, "Bow", speed: 6); break;
                case 4: Row("GermanSpearman", Act.Fight, "Spear"); Row("GreekSpearman", Act.Fight, "Dory"); Row("GermanChampion", Act.Fight, "Greatsword", scale: 1.55f); Row("GermanChampion", Act.Fight, "Greatsword", blows: 1, scale: 1.55f); Row("GermanChampion", Act.Fight, "Greatsword", blows: 3, scale: 1.55f); break;
                case 5: Row("GreekArcher", Act.Shoot, "Bow"); Row("GermanArcher", Act.Shoot, "Crossbow"); Row("GermanHunter", Act.Throw, "Spear"); Row("GermanVillager4", Act.None, blows: -1); Row("GreekSpearman", Act.None, "Dory", blows: -1); break;
                case 7: Row("GermanVillager", Act.Dip, tool: "ToolBucket"); Row("GreekVillager", Act.None, tool: "ToolBucketFull", speed: 6); Row("GermanVillager", Act.Douse, tool: "ToolBucketFull"); Row("GreekVillager", Act.None, tool: "ToolBucket", speed: 6); Row("GermanSpearman", Act.Douse, tool: "ToolBucketFull"); break;
                case 8: Row("GermanVillager2", Act.Pray); Row("GreekVillager6", Act.Pray); Row("GermanVillager4", Act.Berries, tool: "ToolBasket"); Row("GreekVillager2", Act.Butcher, tool: "ToolKnife"); Row("GermanVillager3", Act.Pray); break; // the same moment from all sides
                case 9: Row("GermanSpearman", Act.None, "Spear"); Row("GermanArcher", Act.None, "Crossbow"); Row("GermanChampion", Act.None, "Greatsword", scale: 1.55f); Row("GermanMonk", Act.None, "Crozier"); Row("GermanMonk", Act.Pray, "Crozier"); break;
                case 10: Row("GreekSpearman", Act.None, "Dory"); Row("GreekArcher", Act.None, "Bow"); Row("GreekMonk", Act.None, "Thyrsos"); Row("GreekMonk", Act.Pray, "Thyrsos"); Row("GreekSpearman", Act.Pray, "Dory"); break;
                case 11: Row("GermanRider", Act.None, "Lance"); Row("GreekRider", Act.None, "Dory"); Row("GreekChampion", Act.None, "Xyston"); Row("GreekBeast", Act.None, "Labrys", scale: 1.72f); Row("GermanBeast", Act.None, scale: 1.7f); break;
                case 12: Row("GreekChampion", Act.Fight, "Xyston"); Row("GermanRider", Act.Fight, "Lance"); Row("GreekRider", Act.None, "Dory", speed: 13); Row("GreekBeast", Act.None, "Labrys", speed: 8.2f, scale: 1.72f); Row("GermanBeast", Act.None, speed: 7, scale: 1.7f); break;
                case 13: Row("GermanMonk", Act.Bless, "Crozier"); Row("GreekMonk", Act.Preach, "Thyrsos"); Row("GermanMonk", Act.None, "Crozier", speed: 6); Row("GreekMonk", Act.None, "Thyrsos", speed: 6.3f); Row("GermanChampion", Act.None, "Greatsword", speed: 5.4f, scale: 1.55f); break;
                case 14: Row("GermanChampion", Act.None, blows: -1, scale: 1.55f); Row("GermanMonk", Act.None, blows: -1); Row("GreekMonk", Act.None, blows: -1); Row("GermanSpearman", Act.None, "Spear", blows: -1); Row("GreekArcher", Act.None, blows: -1); break;
                case 15: Row("GermanRider", Act.None, "Lance", blows: -1); Row("GreekRider", Act.None, "Dory", blows: -1); Row("GreekChampion", Act.None, "Xyston", blows: -1); Row("GreekBeast", Act.None, "Labrys", blows: -1, scale: 1.72f); Row("GermanBeast", Act.None, blows: -1, scale: 1.7f); break;
                case 16: Row("GreekSpearman", Act.None, "Dory", speed: 6); Row("GermanArcher", Act.None, "Crossbow", speed: 6); Row("GermanSpearman", Act.Hammer, "Spear", tool: "ToolHammer"); Row("GreekSpearman", Act.Fight, "Dory", blows: 3); Row("GreekSpearman", Act.None, "Dory", load: "Push", speed: 3); break;
                case 17: Row("GreekMonk", Act.Pray, "Thyrsos"); Row("GermanMonk", Act.Pray, "Crozier"); Row("GermanVillager", Act.Pray); Row("GreekVillager", Act.Pray); Row("GreekVillager6", Act.Pray); break;
                default: Row("GermanRider", Act.None, "Lance", speed: 11); Row("GreekRider", Act.Fight, "Dory"); Row("GreekBeast", Act.Fight, "Labrys", scale: 1.72f); Row("GermanBeast", Act.Fight, scale: 1.5f); Row("GreekChampion", Act.None, "Xyston", blows: -1); break;
            }
            bool wide = page is 6 or 11 or 12 or 15, turned = page is 8 or 9 or 10 or 11; float dx = wide ? 6.5f : 2.7f, dy = wide ? 6.4f : 3.7f; var at = game.Map.OnGround(Me.Home.transform.position) + Vector3.up * 70;
            for (int r = 0; r < rows.Count; r++) for (int i = 0; i < 8; i++)
            {
                var (model, scale, weapon, tool, load, act, speed, blows) = rows[r]; var g = new GameObject("Strip"); g.transform.SetParent(game.transform, false); g.transform.position = at + new Vector3((i - 3.5f) * dx, (rows.Count - 1 - r) * dy, 0); g.transform.rotation = Quaternion.Euler(0, 145 + (turned ? i * 45 : 0), 0); g.transform.localScale = Vector3.one * scale; var side = r % 2 == 0 ? Me : Foe; var b = Limbs.For(game.Assets, model, g.transform, side, i * 0 + r + 3, scale); b.Always = true;
                float k = i / 8f; if (blows < 0) { b.Die(); typeof(Limbs).GetField("dying", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(b, .02f + i * .17f); b.Freeze(); continue; }
                var m = new Mood { Dt = .5f, Speed = speed, Rate = 1, Act = act, Weapon = weapon, Tool = tool, Load = load, Hurt = 9, Shown = true, Interval = 1.6f, Blows = blows, Blow = 9, Focus = g.transform.position + (act == Act.Haul ? g.transform.forward * 2.2f + Vector3.up * 3.9f : g.transform.forward * 5) }; bool strikes = act is Act.Fight or Act.Shoot or Act.Throw;
                if (strikes) { m.Blow = new[] { 0, .12f, .2f, .25f, .36f, .55f, .9f, 1.3f }[i]; b.Step(m); } else if (act != Act.None) { float seconds = act switch { Act.Pray => 9, Act.Fish => 7.5f, _ => 1.4f }; m.Dt = .0001f; b.Step(m); m.Dt = .25f; m.Rate = 0; b.Step(m); m.Rate = 1; b.SetRound(turned ? .4f : k); m.Dt = .0001f; b.Step(m); }
                else { b.Step(m); b.Step(m); m.Dt = .001f; m.Moved = turned ? 0 : k * Moves.Stride(Mathf.InverseLerp(2.4f, 4.6f, speed / scale)) * scale; b.Step(m); m.Moved = 0; }
            }
            var folder = System.Environment.GetEnvironmentVariable("HD_SHOTS"); if (string.IsNullOrEmpty(folder)) yield break; for (int i = 0; i < 5; i++) { game.Fog.Fade(10); yield return null; } game.enabled = false; var eye = Object.Instantiate(rig.gameObject).GetComponent<Camera>(); Object.Destroy(eye.GetComponent<RtsCamera>()); foreach (var l in eye.GetComponents<AudioListener>()) Object.Destroy(l); eye.fieldOfView = 18; float mid = (rows.Count - 1) * dy * .5f + dy * .4f, far = wide ? 136 : 60; eye.transform.position = at + new Vector3(0, mid + far * .12f, -far); eye.transform.LookAt(at + Vector3.up * mid); eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = new Color(.42f, .52f, .6f); var rt = new RenderTexture(1920, 1300, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); eye.targetTexture = rt; for (int i = 0; i < 4; i++) yield return null; eye.Render(); RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, "moves-" + page + ".png"), t.EncodeToPNG());
        }

        /// <summary>A town under burning arrows: fires of every size, people with buckets, and the soot that stays.</summary>
        [UnityTest]
        public IEnumerator Fires([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(2, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); foreach (var p in game.Players) p.Reach(Age.Stronghold); string n = "fire-" + civ.ToString().ToLowerInvariant(); var all = new[] { BuildingKind.Well, BuildingKind.Smithy, BuildingKind.House, BuildingKind.Barracks, BuildingKind.Temple, BuildingKind.Storehouse, BuildingKind.ArcheryRange, BuildingKind.House, BuildingKind.Farm }.Select(k => Put(Me, k, 21, true)).ToList(); var (well, smithy, house, barracks, temple, store, range) = (all[0], all[1], all[2], all[3], all[4], all[5], all[6]);
            IEnumerator Live(float seconds) { Time.captureDeltaTime = .05f; for (float t = 0; t < seconds; t += .05f) { game.Tick(.05f); yield return null; } Time.captureDeltaTime = 0; } barracks.Ignite(-1); store.Ignite(-1); Run(30); smithy.Ignite(-1); temple.Ignite(-1); Run(20); var out1 = smithy.Foot.Edge(smithy.transform.position + (smithy.transform.position - Me.Home.transform.position).normalized * 30, 15); var bows = Enumerable.Range(0, 5).Select(i => At<Soldier>(Foe, UnitKind.Archer, out1 + new Vector3(i * 1.8f - 4, 0, 0))).ToList(); foreach (var a in bows) a.Assault(smithy);
            var men = Enumerable.Range(0, 9).Select(i => Make<Villager>(Me, UnitKind.Villager, well.transform.position + Vector3.right * (i - 4))).ToList(); for (int i = 0; i < men.Count; i++) men[i].Douse(i < 5 ? smithy : i < 7 ? temple : barracks, true); controls.Select(men[0]); yield return Live(7);
            var back = Me.Home.transform.eulerAngles.y + 155; yield return Shot(n + "-1-town", rig, Me.Home.transform.position, back, 105); yield return Live(.6f); yield return Shot(n + "-2-smithy", rig, smithy.transform.position, back + 20, 44); yield return Live(.5f); yield return Shot(n + "-3-barracks", rig, barracks.transform.position, back - 20, 44); yield return Live(.5f); yield return Shot(n + "-4-temple", rig, temple.transform.position, back, 44); yield return Shot(n + "-5-well", rig, well.transform.position, back + 60, 26); yield return Shot(n + "-6-store", rig, store.transform.position, back, 40);
            foreach (var a in bows) game.Died(a, null); foreach (var b in all) while (b.Here() && b.Burning) b.Quench(); yield return Live(1.2f); yield return Shot(n + "-7-steam", rig, barracks.transform.position, back - 20, 44); yield return Live(6); yield return Shot(n + "-8-soot", rig, Me.Home.transform.position, back, 105);
        }

        /// <summary>Everybody who lives in a town side by side: from close up, and as the player usually sees them.</summary>
        [UnityTest]
        public IEnumerator Folk([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(2, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); Me.Reach(Age.Kingdom); controls.Select(); string n = "folk-" + civ.ToString().ToLowerInvariant(); var at = Field(Me, 16, 60); foreach (var t in game.Nodes.ToList()) if (Game.Flat(t.Position, at) < 34) t.Remove(); game.ClearScenery(d => Game.Flat(d.Position, at) < 34 && !d.Model.Contains("Flower")); float yaw = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional).transform.eulerAngles.y + 35; var side = Quaternion.Euler(0, yaw, 0) * Vector3.right; var row = new List<Unit>(); int looks = Me.Info(UnitKind.Villager).Looks; // no trees, and the sun on their faces
            for (int i = 0; i < 90 && row.Count < looks; i++) { var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); if (!row.Exists(o => o.Look == v.Look)) row.Add(v); } Assert.AreEqual(looks, row.Count, "one of every look"); row = row.OrderBy(v => v.Look).ToList(); foreach (var k in new[] { UnitKind.Hunter, UnitKind.Monk, UnitKind.Spearman, UnitKind.Archer }) row.Add(game.SpawnUnit(Me, k, at));
            for (int i = 0; i < row.Count; i++) { row[i].transform.SetPositionAndRotation(game.Map.OnGround(at + side * ((i - (row.Count - 1) / 2f) * 2.3f)), Quaternion.Euler(0, yaw + 180 + (i % 3 - 1) * 14, 0)); }
            UnityEngine.UIElements.UQueryExtensions.Q(Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>().rootVisualElement, null, "toasts")?.Clear(); float below = at.y * .4f + 1.4f; IEnumerator Look(string k, float dist, float shift) => Shot(n + "-" + k, rig, at + side * shift + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (below / .75f), yaw, dist + below / .6f); // the camera turns around a point below the ground of hills
            foreach (var (k, dist, shift) in new[] { ("1-close", 11f, -8.5f), ("2-close", 11f, -1.5f), ("3-all", 20f, -2.5f), ("4-usual", 50f, 0f) }) yield return Look(k, dist, shift); foreach (var u in row) u.transform.rotation = Quaternion.Euler(0, yaw + 20, 0); yield return Look("5-behind", 14, -5);
            // a picture of the villagers alone, without the panels
            var hud = Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>().rootVisualElement; hud.style.display = UnityEngine.UIElements.DisplayStyle.None; for (int i = 0; i < row.Count; i++) row[i].transform.SetPositionAndRotation(game.Map.OnGround(at + side * (i <= looks ? (i - looks / 2f) * 1.7f : 40 + i)), Quaternion.Euler(0, yaw + 180 + (i % 3 - 1) * 16, 0)); game.enabled = true; for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null; yield return Look("6-portrait", 11, 0); hud.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }

        /// <summary>Soldiers, monks, riders and beasts beside two villagers: from close up, from behind, and as the player usually sees them.</summary>
        [UnityTest]
        public IEnumerator Troops([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(2, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); Me.Reach(Age.Kingdom); controls.Select(); string n = "troops-" + civ.ToString().ToLowerInvariant(); var at = Field(Me, 16, 60); foreach (var t in game.Nodes.ToList()) if (Game.Flat(t.Position, at) < 40) t.Remove(); game.ClearScenery(d => Game.Flat(d.Position, at) < 40 && !d.Model.Contains("Flower")); float yaw = Object.FindObjectsByType<Light>().First(l => l.type == LightType.Directional).transform.eulerAngles.y + 35; var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            var order = new[] { UnitKind.Villager, UnitKind.Spearman, UnitKind.Archer, UnitKind.Champion, UnitKind.Monk, UnitKind.Villager, UnitKind.Rider, UnitKind.Beast }; float Half(UnitKind k) => k == UnitKind.Beast ? 3.4f : Me.Info(k).Legs == 4 ? 2 : 1.2f; var x = new float[order.Length]; for (int i = 1; i < x.Length; i++) x[i] = x[i - 1] + Half(order[i - 1]) + Half(order[i]); float mid = x[^1] / 2; Vector3 Place(int i) => game.Map.OnGround(at + side * (x[i] - mid)); // everybody is born where they stand, because soldiers go back to their post
            Unit Of(int look) { for (int i = 0; i < 90; i++) { var v = Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); if (v.Look == look) return v; } return null; } var row = order.Select((k, i) => k == UnitKind.Villager ? Of(i == 0 ? 0 : 3) : game.SpawnUnit(Me, k, Place(i))).ToList();
            void Stand(float turn) { for (int i = 0; i < row.Count; i++) row[i].transform.SetPositionAndRotation(Place(i), Quaternion.Euler(0, yaw + turn + (i % 3 - 1) * 12 + (row[i].Info.Legs == 4 || row[i].Kind == UnitKind.Beast ? 38 : 0), 0)); } Stand(180); float foot = x[2] - mid, horse = x[6] - mid, beast = x[7] - mid;
            UnityEngine.UIElements.UQueryExtensions.Q(Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>().rootVisualElement, null, "toasts")?.Clear(); float below = at.y * .4f + 1.4f; IEnumerator Look(string k, float dist, float shift) { game.enabled = true; for (float t = 0; t < .5f; t += Time.deltaTime) yield return null; yield return Shot(n + "-" + k, rig, at + side * shift + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (below / .75f), yaw, dist + below / .6f); }
            yield return Look("4-usual", 50, 0); var hud = Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>().rootVisualElement; hud.style.display = UnityEngine.UIElements.DisplayStyle.None; foreach (var (k, dist, shift) in new[] { ("1-foot", 9f, foot + 1), ("2-horse", 14f, horse - .5f), ("3-beast", 17f, beast), ("5-all", 26f, 0f) }) yield return Look(k, dist, shift); Stand(20); yield return Look("6-behind", 10, foot + 1); yield return Look("7-behind", 17, horse + 2); hud.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
            foreach (var k in new[] { "1-foot", "6-behind" }) Assert.Greater(StrongBlue(n + "-" + k), .8f, "people wear the colour of their owner openly, only roofs and walls have a dull one: " + k);
        }
        /// <summary>How much of the blue on the ground of a picture is strong. The upper part is left out, because the sea is there.</summary>
        static float StrongBlue(string name)
        {
            var folder = System.Environment.GetEnvironmentVariable("HD_SHOTS"); if (string.IsNullOrEmpty(folder)) return 1; var t = new Texture2D(2, 2); t.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(folder, name + "-world.png"))); var c = t.GetPixels32(); int blue = 0, strong = 0;
            for (int i = c.Length * 4 / 5; i >= 0; i--) { int hi = Mathf.Max(c[i].r, c[i].g, c[i].b), lo = Mathf.Min(c[i].r, c[i].g, c[i].b); if (hi != c[i].b || hi < 60) continue; if (hi - lo > hi * .35f) blue++; if (hi - lo > hi * .62f) strong++; } Object.Destroy(t); Debug.Log($"PLAYTEST {name}: {strong} of {blue} blue points are strong"); Assert.Greater(blue, 5000, "somebody wears blue in " + name); return strong / (float)blue;
        }

        /// <summary>Building sites that nobody works on, right after they were placed, left halfway and destroyed. No piece may hang in the air: a soldier on the bare ground of a new farm is seen as well as one beside it, and what enemies destroy falls down.</summary>
        [UnityTest]
        public IEnumerator Sites([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(4, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); Me.Reach(Age.Stronghold); controls.Select(); string n = "sites-" + civ.ToString().ToLowerInvariant(); var at = Field(Me, 40, 60); foreach (var t in game.Nodes.ToList()) if (Game.Flat(t.Position, at) < 64) t.Remove(); game.ClearScenery(d => Game.Flat(d.Position, at) < 64);
            float yaw = Enumerable.Range(0, 24).Select(a => a * 15f).OrderBy(a => Enumerable.Range(-6, 12).Max(d => game.Map.HeightAt(at + Quaternion.Euler(0, a, 0) * Vector3.back * d * 8))).First(); var side = Quaternion.Euler(0, yaw, 0) * Vector3.right; var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var hud = Object.FindAnyObjectByType<UnityEngine.UIElements.UIDocument>().rootVisualElement; hud.style.display = UnityEngine.UIElements.DisplayStyle.None;
            Building Begin(BuildingKind kind, Vector3 p) { p = game.Map.OnGround(p); return (Building)typeof(Game).GetMethod("Construct", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(game, new object[] { Me, kind, p, Quaternion.Euler(0, yaw + 180, 0), Mathf.Max(2, p.y) }); }
            IEnumerator Wait(float seconds) { game.enabled = true; Time.captureDeltaTime = .05f; for (float t = 0; t < seconds; t += .05f) yield return null; Time.captureDeltaTime = 0; }
            var near = at - ahead * 24; var farm = Begin(BuildingKind.Farm, near - side * 9); foreach (var p in new[] { farm.transform.position, near + side * 9 }) game.SpawnUnit(Me, UnitKind.Spearman, game.Map.OnGround(p)).transform.rotation = Quaternion.Euler(0, yaw + 180, 0); yield return Wait(5); yield return Shot(n + "-1-farm", rig, near, yaw, 30);
            var row = new[] { BuildingKind.House, BuildingKind.Barracks, BuildingKind.Temple }.Select((k, i) => Begin(k, at + side * ((i - 1) * 23) + ahead * 6)).ToList(); Assert.IsFalse(row.Any(b => b.Settled), "the first stones are on their way"); yield return Wait(5); Assert.IsTrue(row.All(b => b.Settled), "and lie in their places soon"); yield return Shot(n + "-2-fresh", rig, at + ahead * 6, yaw, 52);
            foreach (var b in row) b.Work(b.Info.Seconds * .4f); Assert.IsFalse(row.Any(b => b.Settled)); yield return Wait(5); Assert.IsTrue(row.All(b => b.Settled)); yield return Shot(n + "-3-halfway", rig, at + ahead * 6, yaw, 52); foreach (var b in row) b.Hurt(99999, null); yield return Wait(4.3f); yield return Shot(n + "-4-destroyed", rig, at + ahead * 6, yaw, 52); hud.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
            if (string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("HD_SHOTS"))) yield break; // no pictures to look at
            var (on, beside) = (Blue(n + "-1-farm", 0, .5f), Blue(n + "-1-farm", .5f, 1)); var (stood, fell) = (Blue(n + "-3-halfway", 0, 1), Blue(n + "-4-destroyed", 0, 1)); Debug.Log($"PLAYTEST {n}: {on} blue points on the farm, {beside} beside it, {stood} on the walls, {fell} when they were destroyed"); Assert.Greater(on, beside * .75f, "the ground of a new farm lies on the ground, and does not hide who stands there"); Assert.LessOrEqual(fell, stood * .1f, "nothing stays in the air when enemies destroy a building site");
        }
        /// <summary>How many strongly blue points a part of a picture has, from its left to its right side. The upper part is left out, because the sea is there.</summary>
        static int Blue(string name, float from, float to)
        {
            var t = new Texture2D(2, 2); t.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("HD_SHOTS"), name + "-world.png"))); var c = t.GetPixels32(); int w = t.width, n = 0; Object.Destroy(t);
            for (int i = c.Length * 4 / 5; i >= 0; i--) { float x = i % w / (float)w; int hi = Mathf.Max(c[i].r, c[i].g, c[i].b), lo = Mathf.Min(c[i].r, c[i].g, c[i].b); if (x >= from && x < to && hi == c[i].b && hi >= 60 && hi - lo > hi * .62f) n++; } return n;
        }

        /// <summary>People at work in a real town: everybody close by, and a building that is half finished.</summary>
        [UnityTest]
        public IEnumerator Work([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(2, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); Me.Reach(Age.Kingdom); string n = "work-" + civ.ToString().ToLowerInvariant(); var well = Put(Me, BuildingKind.Well, 24, true); var farm = Put(Me, BuildingKind.Farm, 34, true); var pier = Put(Me, BuildingKind.FisherHut, 30, true); var site = Put(Me, BuildingKind.Barracks, 40, false); var temple = Put(Me, BuildingKind.Temple, 30, true);
            Villager New() => Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); for (int i = 0; i < 3; i++) { New().Gather(well.Source); New().Gather(pier.Source); } for (int i = 0; i < 4; i++) New().Gather(farm.Source); for (int i = 0; i < 3; i++) ((Monk)game.SpawnUnit(Me, UnitKind.Monk, Me.Home.Doorstep)).Pray(temple);
            ResourceNode Near(ResourceKind k) => game.Nodes.Where(x => x.Kind == k && !x.Owner).OrderBy(x => Game.Flat(x.Position, Me.Home.transform.position)).First(); var tree = Near(ResourceKind.Wood); var rock = Near(ResourceKind.Stone); var bush = Near(ResourceKind.Food); for (int i = 0; i < 3; i++) { New().Gather(tree); New().Gather(rock); New().Gather(bush); }
            controls.Select(); for (int i = 0; i < 260; i++) { game.Tick(.066f); if (i == 170) for (int k = 0; k < 4; k++) New().Build(site); if (i > 200) yield return null; }
            foreach (var (name, at, dist) in new[] { ("1-farm", farm.transform.position, 38f), ("2-site", site.transform.position, 44f), ("3-well", well.transform.position, 26f), ("4-pier", pier.Source.transform.position + pier.transform.forward * 7, 32f), ("5-tree", tree ? tree.Position : Me.Villagers.First(v => v.GatheringKind == ResourceKind.Wood).transform.position, 26f), ("6-rock", rock.Position, 26f), ("7-bush", bush ? bush.Position : Me.Home.Doorstep, 26f), ("8-temple", temple.transform.position, 40f) }) { if (name is "6-rock" or "7-bush") { float asked = game.Clock; bool There() => Me.Villagers.Count(v => Game.Flat(v.transform.position, at) < 6 && !v.IsMoving) > 1; Assert.IsTrue(Run(60, There), "people work at " + name); Debug.Log($"PLAYTEST {name}: at work after {game.Clock - asked:0} s"); } for (int i = 0; i < 25; i++) { game.Tick(.033f); yield return null; } yield return Shot(n + "-" + name, rig, at, Clear(at, dist), dist); game.enabled = true; }
        }

        /// <summary>The direction from which nothing stands in front of this place.</summary>
        float Clear(Vector3 at, float dist) { float best = -1, yaw = 0; for (int a = 0; a < 24; a++) { var back = Quaternion.Euler(0, a * 15, 0) * Vector3.back; float free = 99; for (float d = 5; d < dist * .75f; d += 2) { var p = at + back * d; foreach (var b in Me.Buildings) if (Game.Flat(b.transform.position, at) > 9) free = Mathf.Min(free, Game.Flat(b.transform.position, p) - 9); foreach (var t in game.Nodes) if (t.Kind == ResourceKind.Wood) free = Mathf.Min(free, Game.Flat(t.Position, p) - 2 + d * .25f); } free += Vector3.Dot(back, new Vector3(.6f, 0, -.6f)) * 2; if (free > best || a == 0) { best = free; yaw = a * 15; } } return yaw; }

        /// <summary>Villagers and monks who kneel before their temple while a patron listens.</summary>
        [UnityTest]
        public IEnumerator Prayer([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(2, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); Me.Reach(Age.Kingdom); var temple = Put(Me, BuildingKind.Temple, 38, true); foreach (var t in game.Nodes.ToList()) if (t.Kind == ResourceKind.Wood && Game.Flat(t.Position, temple.Doorstep) < 26) Object.Destroy(t.gameObject); yield return null; for (int i = 0; i < 2; i++) Make<Monk>(Me, UnitKind.Monk, temple.Doorstep).Pray(temple); for (int i = 0; i < 7; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep).Pray(temple);
            controls.Select(temple); Run(45); for (int i = 0; i < 40; i++) { game.Tick(.033f); yield return null; } string n = "prayer-" + civ.ToString().ToLowerInvariant(); yield return Shot(n + "-1", rig, temple.Doorstep, Clear(temple.Doorstep, 34), 34); game.enabled = true; controls.Select(); var at = temple.Doorstep + temple.transform.forward * 4; float front = temple.transform.eulerAngles.y, below = at.y * .4f + 1; IEnumerator Look(string k, float yaw, float dist) => Shot(n + "-" + k, rig, at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (below / .75f), yaw, dist + below / .6f); float Free(params float[] turns) => turns.Select(t => front + t).OrderByDescending(yaw => { var back = Quaternion.Euler(0, yaw, 0) * Vector3.back; float free = 9; for (float d = 6; d < 20; d += 2) { var p = at + back * d; foreach (var b in Me.Buildings) if (b != temple) free = Mathf.Min(free, Game.Flat(b.transform.position, p) - 10); foreach (var t in game.Nodes) if (t.Kind == ResourceKind.Wood) free = Mathf.Min(free, Game.Flat(t.Position, p) - 3 + d * .2f); } return free; }).First();
            yield return Look("2-close", Free(180, 165, 195, 150, 210), 17); game.enabled = true; yield return Look("3-side", Free(110, 250, 120, 240, 130, 230), 15);
        }

        [UnityTest]
        public IEnumerator Town([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(2, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Find(); Calm(); string n = civ.ToString().ToLowerInvariant();
            foreach (var k in new[] { BuildingKind.Well, BuildingKind.House, BuildingKind.House, BuildingKind.Storehouse, BuildingKind.Workshop, BuildingKind.HunterLodge, BuildingKind.ForesterLodge, BuildingKind.FisherHut, BuildingKind.Lookout }) Put(Me, k, 21, true); for (int i = 0; i < 9; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); var all = Me.Villagers.ToList(); for (int i = 0; i < 9; i++) { var node = game.FindNode(Me, (ResourceKind)(i % 5), Me.Home.Doorstep, 200); if (node) all[i].Gather(node); }
            Run(25); controls.Select(all[0]); yield return Shot(n + "-1-first-age", rig, Me.Home.transform.position - Me.Home.transform.forward * 14, Me.Home.transform.eulerAngles.y + 155, 105);
            Me.Reach(Age.Kingdom); foreach (var k in new[] { BuildingKind.Farm, BuildingKind.Farm, BuildingKind.Barracks, BuildingKind.ArcheryRange, BuildingKind.Stable, BuildingKind.Smithy, BuildingKind.Temple, BuildingKind.Dock, BuildingKind.House, BuildingKind.House, BuildingKind.House, BuildingKind.House }) Put(Me, k, 24, true); Run(5);
            controls.Select(Me.Buildings.First(b => b.Kind == BuildingKind.Temple)); yield return Shot(n + "-2-kingdom", rig, Me.Home.transform.position - Me.Home.transform.forward * 26, Me.Home.transform.eulerAngles.y + 155, 150); yield return Shot(n + "-3-close", rig, Me.Home.transform.position, Me.Home.transform.eulerAngles.y + 205, 62);
        }

        [UnityTest]
        public IEnumerator Landmarks([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            yield return Settled(4, civ, civ); Find(); Calm(); var at = Field(Me, 40, 60); int i = 0; foreach (var kind in Me.Civ.Landmarks)
            {
                var p = game.Map.OnGround(at + new Vector3((i % 4 - 1.5f) * 30, 0, (i / 4 - .5f) * -32)); foreach (var n in game.Nodes.ToList()) if (Game.Flat(n.transform.position, p) < 19) n.Remove(); var b = (Building)typeof(Game).GetMethod("Construct", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(game, new object[] { Me, kind, p, Quaternion.Euler(0, 200, 0), Mathf.Max(2, p.y) }); if (i != 7) b.Work(1000); else b.Work(120); i++;
            }
            Run(3); controls.Select(); yield return Shot(civ.ToString().ToLowerInvariant() + "-4-landmarks", rig, at, 20, 120);
        }

        List<Unit> Group(Player p, UnitKind k, int n, Vector3 at, Vector3 look) { var side = new Vector3(look.z, 0, -look.x); var l = new List<Unit>(); for (int i = 0; i < n; i++) { var u = game.SpawnUnit(p, k, game.Map.OnGround(at + side * ((i % 8 - 3.5f) * (k is UnitKind.Rider or UnitKind.Champion ? 3 : 2)) - look * (i / 8) * 3)); u.transform.rotation = Quaternion.LookRotation(look); l.Add(u); } return l; }

        [UnityTest]
        public IEnumerator Battle()
        {
            yield return Settled(2, CivKind.Germans, CivKind.Greeks); Find(); Calm(); foreach (var p in game.Players) p.Reach(Age.Dominion); var at = Field(Me, 24); foreach (var n in game.Nodes.ToList()) if (Game.Flat(n.transform.position, at) < 20) n.Remove(); var mine = new List<Unit>(); var theirs = new List<Unit>(); var f = Vector3.forward;
            // a parade first: everyone side by side
            var kinds = new[] { UnitKind.Villager, UnitKind.Hunter, UnitKind.Monk, UnitKind.Spearman, UnitKind.Archer, UnitKind.Rider, UnitKind.Champion, UnitKind.Beast }; var parade = new List<Unit>(); for (int i = 0; i < 8; i++) { parade.Add(game.SpawnUnit(Me, kinds[i], game.Map.OnGround(at + new Vector3((i - 3.5f) * 4.2f, 0, 3)))); parade.Add(game.SpawnUnit(Foe, kinds[i], game.Map.OnGround(at + new Vector3((i - 3.5f) * 4.2f, 0, -4)))); } foreach (var u in parade) { u.transform.rotation = Quaternion.Euler(0, 200, 0); if (u is Soldier s) s.Hold(); }
            controls.Select(parade.Where(u => u.Owner == Me).Cast<Entity>().ToArray()); yield return Shot("battle-1-parade", rig, at, 20, 34); foreach (var u in parade) { u.Owner.Entities.Remove(u); Object.Destroy(u.gameObject); }
            mine.AddRange(Group(Me, UnitKind.Spearman, 14, at - f * 9, f)); mine.AddRange(Group(Me, UnitKind.Archer, 8, at - f * 16, f)); mine.AddRange(Group(Me, UnitKind.Champion, 6, at - f * 6, f)); mine.AddRange(Group(Me, UnitKind.Beast, 1, at - f * 7 + Vector3.right * 12, f)); theirs.AddRange(Group(Foe, UnitKind.Spearman, 14, at + f * 9, -f)); theirs.AddRange(Group(Foe, UnitKind.Archer, 8, at + f * 16, -f)); theirs.AddRange(Group(Foe, UnitKind.Champion, 6, at + f * 12, -f)); theirs.AddRange(Group(Foe, UnitKind.Beast, 1, at + f * 8 - Vector3.right * 10, -f));
            foreach (var u in mine) ((Fighter)u).AttackMove(at + f * 10); foreach (var u in theirs) ((Fighter)u).AttackMove(at - f * 10); controls.Select(mine.Cast<Entity>().ToArray()); for (int i = 0; i < 60; i++) { game.Tick(.066f); yield return null; } yield return Shot("battle-2-fight", rig, at, 25, 52);
        }

        [UnityTest]
        public IEnumerator Sea()
        {
            yield return Settled(1, CivKind.Greeks, CivKind.Germans); Find(); var dock = Put(Me, BuildingKind.HunterLodge, 24, true); Me.Reach(Age.Stronghold); dock = Put(Me, BuildingKind.Dock, 24, true); var land = Field(Me, 10, 30); game.Map.Nav.Nearest(dock.transform.position + dock.transform.forward * 34, true, 40, out var sea); var a = (Ship)game.SpawnUnit(Me, UnitKind.Transport, sea); game.Map.Nav.Nearest(sea + dock.transform.right * 26, true, 40, out var q); var b = (Ship)game.SpawnUnit(Me, UnitKind.Warship, q); game.Map.Nav.Nearest(sea + dock.transform.forward * 34, true, 40, out q); var c = (Ship)game.SpawnUnit(Foe, UnitKind.Warship, q); game.Map.Nav.Nearest(q - dock.transform.right * 26, true, 40, out q); game.SpawnUnit(Foe, UnitKind.Transport, q);
            foreach (var u in Group(Me, UnitKind.Spearman, 9, land, Vector3.forward)) a.TakeAboard(u); b.Assault(c); controls.Select(a); for (int i = 0; i < 50; i++) { game.Tick(.066f); yield return null; } yield return Shot("sea-1-ships", rig, sea + dock.transform.forward * 12, dock.transform.eulerAngles.y + 160, 84); Assert.IsTrue(a.Land(land)); Run(60, () => a.Passengers.Count < 4); for (int i = 0; i < 12; i++) { game.Tick(.066f); yield return null; } yield return Shot("sea-2-landing", rig, a.transform.position, 30, 60); controls.Select(dock); yield return Shot("sea-3-merchants", rig, dock.transform.position, dock.transform.eulerAngles.y + 160, 60);
            var deer = game.Herds.Where(h => h.Kind == AnimalKind.Deer).OrderBy(h => Game.Flat(h.Home, Me.Home.transform.position)).First(); var hunters = Group(Me, UnitKind.Hunter, 2, deer.Home + Vector3.back * 16, Vector3.forward); foreach (var h in hunters) ((Villager)h).Hunt(deer.Members[0]); for (int i = 0; i < 45; i++) { game.Tick(.066f); yield return null; } controls.Select(hunters.Cast<Entity>().ToArray()); yield return Shot("wild-1-hunt", rig, deer.Home, 20, 44); var wolf = game.Herds.Where(h => h.Kind == AnimalKind.Wolf).OrderBy(h => game.Map.Nodes.Count(n => Game.Flat(n.Position, h.Home) < 22)).First(); controls.Select(wolf.Members[0]); yield return Shot("wild-2-wolves", rig, wolf.Members[0].transform.position, 20, 40); yield return Shot("wild-3-relic", rig, game.Relics[0].transform.position, 20, 36);
        }

        [UnityTest]
        public IEnumerator Interface()
        {
            yield return Settled(4, rich: false); Find(); Calm(); var hud = Object.FindAnyObjectByType<Hud>(); foreach (var k in Balance.Gathered) Me.Stock.Add(k, 400); var shop = Put(Me, BuildingKind.Workshop, 24, true); Put(Me, BuildingKind.House, 24, true); for (int i = 0; i < 7; i++) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Me.Learn(Upgrade.Boots); Me.Stock.Pay(new Cost(wood: Me.Stock[ResourceKind.Wood] - 130, stone: Me.Stock[ResourceKind.Stone] - 22)); Run(2);
            controls.Select(Me.Villagers.First()); hud.ShowAge(true); yield return Shot("ui-1-build-and-age", rig, Me.Home.transform.position, 20, 90); hud.ShowAge(false); controls.Select(Me.Hearth); yield return Shot("ui-2-hearth", rig, Me.Home.transform.position, 20, 90); controls.Select(shop); yield return Shot("ui-3-workshop", rig, Me.Home.transform.position, 20, 90);
            Rich(Me); while (Me.People < 18) Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep); Me.Reach(Age.Settlement); var smith = Put(Me, BuildingKind.Smithy, 24, true); Me.Learn(Upgrade.Blades1); hud.ShowAge(true); controls.Select(smith); yield return Shot("ui-4-smithy-ready", rig, Me.Home.transform.position, 20, 90); hud.ShowAge(false); controls.Select(Me.Villagers.First()); yield return Shot("ui-5-build-settlement", rig, Me.Home.transform.position, 20, 90); hud.ToggleMenu(); hud.ShowSettings(true); yield return Shot("ui-6-settings", rig, Me.Home.transform.position, 20, 90); hud.ShowSettings(false); hud.ToggleMenu();
        }

        [UnityTest]
        public IEnumerator Bridges()
        {
            yield return Settled(1); Find(); Calm(); var b = game.Map.Bridges[0]; var mid = new Vector3(b.Middle.x, 0, b.Middle.y); Vector2 d = b.Line[^1] - b.Line[0]; float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; controls.Select(); yield return Shot("bridge-1-wide", rig, mid, yaw + 60, 205); yield return Shot("bridge-2-close", rig, mid, yaw + 20, 80);
            var home = Field(Me, 18, 30); var tree = game.FindNode(Me, ResourceKind.Wood, home, 200); var house = Put(Me, BuildingKind.House, 34); var team = Enumerable.Range(0, 3).Select(i => Make<Villager>(Me, UnitKind.Villager, home + Vector3.right * i * 2)).Cast<Entity>().ToArray(); controls.Select(team); controls.Command(null, null, home + Vector3.forward * 16); controls.Command(null, tree, tree.transform.position, false, true); controls.Command(house, null, house.transform.position, false, true); controls.Command(null, null, game.Map.OnGround(home), false, true);
            for (int i = 0; i < 20; i++) { game.Tick(.066f); yield return null; } yield return Shot("queue-1", rig, (home + house.transform.position) / 2, 20, 90);
        }

        [UnityTest]
        public IEnumerator Menus()
        {
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); rig = Object.FindAnyObjectByType<RtsCamera>(); yield return null; yield return Shot("menu-1-start", rig, Vector3.zero, 20, 90);
            yield return Settled(5); Find(); var hud = Object.FindAnyObjectByType<Hud>(); hud.ToggleMenu(); yield return Shot("menu-2-pause", rig, Me.Home.transform.position, 20, 90); hud.ToggleMenu(); Foe.Hearth.Hurt(1e9f, null); Run(3); yield return Shot("menu-3-victory", rig, Me.Home.transform.position, 20, 90);
        }
    }
}
