using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Foresters: what is felled around them is planted again, and villagers who work there stay in their wood.</summary>
    public sealed class GroveTests : MatchBase
    {
        IEnumerable<ResourceNode> Trees(Building lodge) => game.Nodes.Where(n => n.Kind == ResourceKind.Wood && Game.Flat(n.Position, lodge.transform.position) < Building.TreeRange);
        List<Vector3> Stumps(Building lodge) => game.Scenery.Where(d => d.Model == "Stump" && Game.Flat(d.Position, lodge.transform.position) < Building.TreeRange).Select(d => d.Position).ToList();
        Building Lodge() { Calm(); Me.Reach(Age.Settlement); return Put(Me, BuildingKind.ForesterLodge, 34, true); }
        static Errand Work(Building b) => new() { Deed = Deed.Work, Who = b, At = b.transform.position };

        /// <summary>New trees stand exactly where the old ones stood, the stumps are gone, and then the gaps are filled until it is a wood.</summary>
        [UnityTest]
        public IEnumerator FelledTreesArePlantedAgain()
        {
            yield return Settled(2); var lodge = Lodge(); foreach (var t in Trees(lodge).ToList()) t.Take(1e6f); Assert.AreEqual(0, lodge.TreesAround); var stumps = Stumps(lodge); Assert.Greater(stumps.Count, 5);
            Assert.IsTrue(Run(stumps.Count * 9 + 60, () => Stumps(lodge).Count == 0), $"{Stumps(lodge).Count} of {stumps.Count} stumps are left"); foreach (var s in stumps) Assert.IsTrue(Trees(lodge).Any(t => Game.Flat(t.Position, s) < .5f), "a tree at the same place"); Assert.Greater(lodge.Grove().young, 0); Run(60);
            Assert.Greater(lodge.Grove().grown, 5, "they grow"); Run(600); int all = lodge.TreesAround; Assert.AreEqual(Building.FullGrove, all, "a full wood"); Run(60); Assert.AreEqual(all, lodge.TreesAround, "and not more"); foreach (var b in Me.Buildings) foreach (var t in Trees(lodge)) Assert.Greater(b.Foot.Distance(t.Position), 1.5f, "no tree in a wall");
        }

        /// <summary>They fell and plant, wait for the trees when all are too young, and never leave the area for wood.</summary>
        [UnityTest]
        public IEnumerator VillagersStayInTheirWood()
        {
            yield return Settled(2); var lodge = Lodge(); var team = Enumerable.Range(0, 4).Select(_ => Make<Villager>(Me, UnitKind.Villager, lodge.Doorstep)).ToList(); foreach (var v in team) Assert.IsTrue(v.Give(Work(lodge), false)); Assert.AreEqual(4, lodge.Tenders);
            var seen = new HashSet<string>(); float far = 0, wood = Me.Stock[ResourceKind.Wood]; int first = lodge.TreesAround; void Watch(float seconds) { for (float t = 0; t < seconds; t += .5f) { Run(.5f); foreach (var v in team) { seen.Add(v.Status); far = Mathf.Max(far, Game.Flat(v.transform.position, lodge.transform.position)); } } }
            Watch(200); Assert.Greater(Me.Stock[ResourceKind.Wood], wood + 300, "they bring wood"); Assert.GreaterOrEqual(lodge.TreesAround, first, "and there are not fewer trees than before"); CollectionAssert.IsSupersetOf(seen, new[] { "Cutting wood", "Planting a tree" }); Assert.Less(far, Building.TreeRange + 4); Assert.IsTrue(team.All(v => v.GatheringKind == ResourceKind.Wood));
            // nothing is ready to be felled
            foreach (var t in Trees(lodge).ToList()) t.Take(1e6f); Watch(45); Assert.Less(far, Building.TreeRange + 4, "they stay"); Assert.Greater(lodge.Grove().young, 8, "everybody plants"); Watch(90); Assert.AreEqual(4, lodge.Tenders); Assert.Greater(team.Count(v => v.Status is "Cutting wood" or "Walking to work" or "Planting a tree" || v.Status.StartsWith("Carrying")), 1);
        }

        [UnityTest]
        public IEnumerator ForestersComeBackToTheirWood()
        {
            yield return Settled(2); var lodge = Lodge(); var v = Make<Villager>(Me, UnitKind.Villager, lodge.Doorstep); Assert.IsTrue(v.Give(Work(lodge), false)); Run(20); Assert.AreSame(lodge, v.Grove);
            // builds something in between
            Rich(Me); var house = Put(Me, BuildingKind.House, 20); v.Give(Work(house), false); Assert.IsTrue(Run(120, () => house.Complete), v.Status); Run(3); Assert.AreSame(lodge, v.Grove, "back to the wood"); Assert.AreEqual(ResourceKind.Wood, v.GatheringKind);
            // whoever builds a forester works there
            var second = Put(Me, BuildingKind.ForesterLodge, 40); var w = Make<Villager>(Me, UnitKind.Villager, second.Doorstep); w.Give(Work(second), false); Assert.IsTrue(Run(120, () => second.Complete)); Run(1); Assert.AreSame(second, w.Grove);
            // an order for later is not forgotten
            var home = Me.Home.Doorstep; v.Give(new Errand { Deed = Deed.Walk, At = home, Text = "walk" }, true); Assert.IsTrue(Run(240, () => v.IsIdle && Game.Flat(v.transform.position, home) < 6), v.Status); Assert.IsNull(v.Grove, "another order ends it");
            // the building is gone, but wood is still needed
            v.Give(Work(lodge), false); Run(15); lodge.Hurt(1e6f, null); Run(8); Assert.IsNull(v.Grove); Assert.AreEqual(ResourceKind.Wood, v.GatheringKind, v.Status); var hunter = Make<Villager>(Me, UnitKind.Hunter, second.Doorstep); Assert.IsFalse(hunter.Tend(second)); Assert.IsFalse(v.Tend(Me.Home));
        }

        /// <summary>A saved game in the middle of planting goes on as if nothing had happened.</summary>
        [UnityTest]
        public IEnumerator AWoodIsSaved()
        {
            yield return Settled(2); var lodge = Lodge(); var v = Make<Villager>(Me, UnitKind.Villager, lodge.Doorstep); v.Give(Work(lodge), false); Assert.IsTrue(Run(200, () => v.Status == "Planting a tree"), v.Status); int id = v.Id, home = lodge.Id, trees = lodge.TreesAround, stumps = Stumps(lodge).Count; var data = game.Save();
            yield return SceneManager.LoadSceneAsync("Game"); game = Object.FindAnyObjectByType<Game>(); game.Resume(data); game.enabled = false; yield return null; v = Me.Villagers.Single(x => x.Id == id); lodge = Me.Buildings.Single(b => b.Id == home); Assert.AreSame(lodge, v.Grove); Assert.AreEqual("Planting a tree", v.Status); Assert.AreEqual(trees, lodge.TreesAround); Assert.AreEqual(stumps, Stumps(lodge).Count); Assert.IsTrue(Run(20, () => lodge.TreesAround > trees), "plants it");
        }
    }
}
