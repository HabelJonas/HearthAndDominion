using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Records what a player hears, music included, as sound files. Only when HD_SHOTS points to a folder; otherwise does nothing. The loudspeakers stay silent meanwhile.</summary>
    public sealed class RecordingTests : MatchBase
    {
        static string Folder => System.Environment.GetEnvironmentVariable("HD_SHOTS");
        readonly List<float> tape = new(); readonly List<string> heard = new(); float started; void Hear(string name, Vector3? at) => heard.Add($"{Time.unscaledTime - started:0.00} {name}{(at is null ? "" : " @")}");
        const int Rate = 30;

        /// <summary>Plays the match at normal speed and does each thing at its second.</summary>
        IEnumerator Record(string name, Vector3 at, float distance, float seconds, params (float at, System.Action what)[] plan)
        {
            var rig = Object.FindAnyObjectByType<RtsCamera>(); rig.EdgeScroll = false; rig.Look(30, distance); rig.Focus(at, true); yield return null; yield return null; int target = Application.targetFrameRate, sync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; Application.targetFrameRate = Rate; Time.captureFramerate = Rate; tape.Clear(); heard.Clear(); started = Time.unscaledTime; Sounds.Played += Hear;
            Assert.IsTrue(AudioRenderer.Start(), "records"); AudioListener.volume = 1; game.enabled = true; int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2, next = 0; var todo = plan.OrderBy(p => p.at).ToList(); float real = Time.realtimeSinceStartup;
            for (int f = 0; f < seconds * Rate; f++)
            {
                while (next < todo.Count && todo[next].at <= f / (float)Rate) todo[next++].what(); yield return null; int n = AudioRenderer.GetSampleCountForCaptureFrame() * channels; using var part = new NativeArray<float>(n, Allocator.Temp); if (n > 0 && AudioRenderer.Render(part)) tape.AddRange(part);
            }
            real = Time.realtimeSinceStartup - real; AudioListener.volume = 0; AudioRenderer.Stop(); Sounds.Played -= Hear; game.enabled = false; Time.captureFramerate = 0; Application.targetFrameRate = target; QualitySettings.vSyncCount = sync; int rate = AudioSettings.outputSampleRate; var path = Path.Combine(Folder, name + ".wav"); Write(path, rate, channels); File.WriteAllLines(Path.Combine(Folder, name + ".txt"), heard);
            float peak = tape.Count == 0 ? 0 : tape.Max(Mathf.Abs); Debug.Log($"PLAYTEST {name}: {tape.Count / (float)(rate * channels):0.0} s recorded in {real:0.0} s, peak {peak:0.00}, {heard.Count} sounds"); Assert.Greater(peak, .02f, "one hears something");
        }
        void Write(string path, int rate, int channels)
        {
            using var w = new BinaryWriter(File.Create(path)); int bytes = tape.Count * 2; w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes); foreach (var v in tape) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767), -32768, 32767));
        }
        static System.Action Click(params Entity[] who) => () => { var c = Object.FindAnyObjectByType<Controls>(); c.Select(who.Where(e => e).ToArray()); Sounds.Greet(c.Selection); };

        /// <summary>Games that a player saved with an older version open, go on for two minutes and can be saved again. Only when HD_SAVES points to a folder with copies of them.</summary>
        [UnityTest]
        public IEnumerator OldGamesGoOn()
        {
            var folder = System.Environment.GetEnvironmentVariable("HD_SAVES"); if (string.IsNullOrEmpty(folder)) yield break; string own = Saves.Folder; Saves.Folder = folder; var all = Saves.All().ToList(); Saves.Folder = own; Assert.IsNotEmpty(all); int n = 0;
            foreach (var s in all)
            {
                Assert.IsNull(s.Problem, s.Name); Assert.IsTrue(Saves.Read(s, out var match, out var problem), problem); yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.enabled = false; game.Resume(match); Assert.IsTrue(game.Running);
                string Sum() => $"{game.Clock / 60:0.0} min: " + string.Join("; ", game.Players.Select(p => $"{p.Civ.Name} {p.People} people, {p.Buildings.Count()} buildings, {p.Age}, {p.Buildings.Count(b => b.Info.Prayers && b.Complete)} temples, {p.Monks.Count()} monks, {p.VillagerCount} villagers, meals {p.MealsLeft(ResourceKind.Food)}/{p.MealsLeft(ResourceKind.Water)}, {p.Prayers()} prayers, {p.Patrons} patrons")); string before = Sum(); for (int i = 0; i < 150; i++) { for (int k = 0; k < 20; k++) game.Tick(.1f); yield return null; } Assert.Greater(game.Save().Length, 9999); Debug.Log($"PLAYTEST {s.Name} at {before} | at {Sum()}");
                var home = game.Human.Home; if (home) yield return Shot("old-game-" + ++n, Object.FindAnyObjectByType<RtsCamera>(), home.transform.position, home.transform.eulerAngles.y + 155, 70);
            }
        }

        [UnityTest]
        public IEnumerator ATownToListenTo([Values(CivKind.Germans, CivKind.Greeks)] CivKind civ)
        {
            if (string.IsNullOrEmpty(Folder)) yield break; yield return Settled(3, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Me.Reach(Age.Dominion); var at = Field(Me, 14, 30); Villager New(int i) => Make<Villager>(Me, UnitKind.Villager, at + Quaternion.Euler(0, i * 40, 0) * Vector3.forward * 4);
            var trees = game.Nodes.Where(n => n.Kind == ResourceKind.Wood && game.SameLand(n.Position, at)).OrderBy(n => Game.Flat(n.Position, at)).Take(3).ToList(); var men = Enumerable.Range(0, 5).Select(New).ToList(); for (int i = 0; i < 4; i++) men[i].Gather(trees[i % 3]); var stone = game.AddNode(new NodeSpawn(game.Nodes.First(n => n.Kind == ResourceKind.Stone && !n.Owner).name, ResourceKind.Stone, game.Map.OnGround(at + Vector3.right * 10), 400)); New(5).Gather(stone); New(6).Gather(stone);
            var smithy = Put(Me, BuildingKind.Smithy, 24, true); var barracks = Put(Me, BuildingKind.Barracks, 24, true); var temple = Put(Me, BuildingKind.Temple, 30, true); var farm = Put(Me, BuildingKind.Farm, 30, true); New(7).Gather(farm.Source); var well = Put(Me, BuildingKind.Well, 24, true); New(8).Gather(well.Source); var house = Put(Me, BuildingKind.House, 24); New(9).Build(house); New(10).Build(house); var monk = Make<Monk>(Me, UnitKind.Monk, at); Run(5);
            var orders = game.Orders; yield return Record("listen-town-" + civ, at, 62, 34, (1, Click(Me.Hearth)), (3.5f, Click(men[0])), (5, () => orders.Give(men[0], new Errand { Deed = Deed.Gather, Node = trees[0], Kind = ResourceKind.Wood, At = trees[0].Position, Text = "cut wood" }, false)), (7, Click(men[1])), (8.5f, () => orders.Give(men[1], new Errand { Deed = Deed.Work, Who = house, At = house.transform.position, Text = "build" }, false)),
                (10.5f, Click(smithy)), (12.5f, Click(barracks)), (15, Click(temple)), (18, Click(farm)), (20, Click(well)), (22, Click(monk)), (24, () => Sounds.Cry("wood")), (24, () => Sounds.Here("no")), (27, () => Me.Learn(Upgrade.Boots)), (29, Click(Me.Ship)));
        }

        [UnityTest]
        public IEnumerator ABattleToListenTo()
        {
            if (string.IsNullOrEmpty(Folder)) yield break; yield return Settled(4, CivKind.Germans, CivKind.Greeks); foreach (var p in game.Players) p.Reach(Age.Dominion); var at = Field(Me, 20, 60); var line = Vector3.right; var mine = new List<Soldier>();
            for (int i = 0; i < 8; i++) { mine.Add(Make<Soldier>(Me, i % 4 == 0 ? UnitKind.Rider : i % 4 == 1 ? UnitKind.Champion : UnitKind.Spearman, at + line * (i * 2.4f - 8) - Vector3.forward * 16)); Make<Soldier>(Foe, i % 4 == 0 ? UnitKind.Champion : UnitKind.Spearman, at + line * (i * 2.4f - 8) + Vector3.forward * 14).Hold(); if (i < 4) { mine.Add(Make<Soldier>(Me, UnitKind.Archer, at + line * (i * 3 - 4) - Vector3.forward * 22)); Make<Soldier>(Foe, UnitKind.Archer, at + line * (i * 3 - 4) + Vector3.forward * 20); } } Run(1);
            var first = Foe.Soldiers.First(); yield return Record("listen-battle", at, 58, 30, (1, Click(mine.ToArray())), (2.5f, () => { foreach (var s in mine) game.Orders.Give(s, new Errand { Deed = Deed.Walk, Fight = true, At = at + Vector3.forward * 14, Text = "attack" }, false); }));
        }

        [UnityTest]
        public IEnumerator ASiegeToListenTo()
        {
            if (string.IsNullOrEmpty(Folder)) yield break; yield return Settled(4, CivKind.Greeks, CivKind.Germans); foreach (var p in game.Players) p.Reach(Age.Dominion); var at = Field(Me, 20, 60); var line = Vector3.right; var wall = game.PlaceWall(Me, BuildingKind.Wall, at - line * 12, at + line * 12); Assert.IsNotEmpty(wall); Finish(wall); var tower = Put(Me, BuildingKind.CatapultTower, Game.Flat(at, Me.Hearth.transform.position), true); for (int i = 0; i < 4; i++) Make<Soldier>(Me, UnitKind.Archer, at + line * (i * 3 - 4) - Vector3.forward * 6);
            for (int i = 0; i < 2; i++) { At<Soldier>(Foe, UnitKind.Catapult, at + line * (i * 9 - 4) + Vector3.forward * 44).Assault(wall[i]); At<Soldier>(Foe, UnitKind.Ram, at + line * (i * 7 - 3) + Vector3.forward * 24).Assault(wall[i]); At<Soldier>(Foe, UnitKind.Ballista, at + line * (i * 7) + Vector3.forward * 34).Assault(wall[2]); } foreach (var w in wall) game.Blow(Foe.Soldiers.First(s => s.Kind == UnitKind.Ram), w, w.Health * .7f, 0);
            yield return Record("listen-siege", at, 72, 34, (2, Click(Me.Soldiers.Cast<Entity>().ToArray())), (4, () => { foreach (var s in Me.Soldiers) game.Orders.Give(s, new Errand { Deed = Deed.Attack, Who = Foe.Soldiers.First(x => x.Kind == UnitKind.Ram), At = at, Text = "attack" }, false); }), (24, () => game.Cast(Me, Blessing.Thunder, at + Vector3.forward * 20)));
        }
    }
}
