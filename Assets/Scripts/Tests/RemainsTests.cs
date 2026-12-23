using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Ruins and crows give the world its graver face. Nothing of it may get in anybody's way.</summary>
    public sealed class RemainsTests : MatchBase
    {
        [UnityTest]
        public IEnumerator BuildingsTakeThePlaceOfRuinsForGood()
        {
            yield return Settled(3); Me.KnowsMap = true; Building house = null; DecorSpawn ruin = default; int before = game.Scenery.Count();
            foreach (var d in game.Scenery.Where(d => d.Room > 0 && d.Model != "OldWreck").OrderBy(d => Game.Flat(d.Position, Me.Home.transform.position)).ToList()) if (game.CanPlace(Me, BuildingKind.House, d.Position, Quaternion.identity, out _)) { ruin = d; house = game.PlaceBuilding(Me, BuildingKind.House, d.Position, Quaternion.identity); break; }
            Assert.IsNotNull(house, "a ruin does not stop anybody from building"); Assert.IsFalse(game.Scenery.Any(d => Game.Flat(d.Position, ruin.Position) < 2 && d.Model == ruin.Model), ruin.Model + " made room"); Assert.Less(game.Scenery.Count(), before);
            int left = game.Scenery.Count(d => d.Model.StartsWith("Old")); var data = game.Save(); yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.Resume(data); game.enabled = false; yield return null; yield return null; Assert.AreEqual(left, game.Scenery.Count(d => d.Model.StartsWith("Old")), "the ruins are the same after loading"); Assert.IsFalse(game.Crows.LiveAt(ruin.Position), "no crows live where the ruin was"); Assert.IsTrue(game.Scenery.Any(d => d.Model.StartsWith("Old") && game.Crows.LiveAt(d.Position)), "but at the others");
        }

        [UnityTest]
        public IEnumerator RubbleGoesWhenSomebodyBuildsThere()
        {
            yield return Settled(2); game.Fog.Revealed = true; Me.KnowsMap = true; var old = Put(Me, BuildingKind.House, 30, true); var at = old.transform.position; yield return null; old.Hurt(1e6f, null); Run(.2f); yield return null; Transform Heap() => Object.FindObjectsByType<Transform>().FirstOrDefault(t => t.name.StartsWith("Rubble") && Game.Flat(t.position, at) < 2);
            Assert.IsTrue(Heap(), "a fallen house leaves rubble"); var made = game.PlaceBuilding(Me, BuildingKind.House, at, Quaternion.identity); Assert.IsNotNull(made, "rubble does not stop anybody from building"); yield return null; Assert.IsFalse(Heap(), "the rubble is cleared away");
        }

        [UnityTest]
        public IEnumerator PeopleWalkThroughRuins()
        {
            yield return Settled(3); var d = game.Scenery.Where(d => d.Room > 0 && d.Model != "OldWreck" && game.Map.Nav.SameRegion(d.Position, Me.Home.Doorstep)).OrderBy(d => Game.Flat(d.Position, Me.Home.transform.position)).First(); var side = Vector3.right * (d.Room + 3); if (!game.Map.Nav.IsWalkable(d.Position + side) || !game.Map.Nav.IsWalkable(d.Position - side)) side = new Vector3(0, 0, side.x);
            var man = Make<Villager>(Me, UnitKind.Villager, d.Position - side); man.MoveTo(d.Position + side); Assert.IsTrue(Run(30, () => Game.Flat(man.transform.position, d.Position + side) < 3), "crosses " + d.Model);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CrowsComeToTheDeadRiseAndLeave()
        {
            yield return Settled(2); var rig = Object.FindAnyObjectByType<RtsCamera>(); game.Fog.Revealed = true; Calm(); var at = Field(Me, 14, 70); rig.Look(20, 60); rig.Focus(at, true); yield return null; Assert.AreEqual(0, game.Crows.Around(at, 60, out _), "nobody has died yet");
            for (int i = 0; i < 9; i++) Make<Soldier>(Foe, UnitKind.Spearman, at + Quaternion.Euler(0, i * 40, 0) * Vector3.forward * 5).Hurt(1e6f, null); Run(1); Time.timeScale = 10; int most = 0, down = 0;
            for (float until = Time.time + 55; Time.time < until && (most < 6 || down < 2);) { yield return null; most = Mathf.Max(most, game.Crows.Around(at, 30, out _)); down = Mathf.Max(down, game.Crows.Around(at, 14, out _, true)); } Debug.Log($"PLAYTEST crows: {most} came, {down} sat down"); Assert.GreaterOrEqual(most, 6, "crows gather"); Assert.GreaterOrEqual(down, 2, "some land");
            var man = Make<Villager>(Me, UnitKind.Villager, at); for (float until = Time.time + 4; Time.time < until;) yield return null; Assert.AreEqual(0, game.Crows.Around(at, 8, out _, true), "they rise when someone comes"); Me.Entities.Remove(man); Object.Destroy(man.gameObject);
            for (float until = Time.time + 95; Time.time < until && game.Crows.Around(at, 60, out _) > 0;) yield return null; Assert.AreEqual(0, game.Crows.Around(at, 60, out _), "in the end they fly away");
        }

        [UnityTest]
        public IEnumerator BrightnessChangesThePictureAndIsKept()
        {
            yield return Load(4); var hud = Object.FindAnyObjectByType<Hud>(); float normal = hud.Exposure;
            Settings.Brightness = .8f; Settings.Save(); Assert.Greater(hud.Exposure, normal + .4f); Settings.Brightness = .1f; Settings.Load(); Assert.AreEqual(.8f, Settings.Brightness, .001f, "kept"); Settings.Reset(); Assert.AreEqual(normal, hud.Exposure, .001f, "back to normal");
        }
    }
}
