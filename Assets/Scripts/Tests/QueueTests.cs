using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>Orders given with Shift start one after the other. Also: ways over land between the islands.</summary>
    public sealed class QueueTests : MatchBase
    {
        Controls controls;
        IEnumerator Ready(int seed) { yield return Settled(seed); Calm(); controls = Object.FindAnyObjectByType<Controls>(); }
        void Go(Vector3 p, bool queue) => controls.Command(null, null, game.Map.OnGround(p), false, queue);
        static bool At(Unit u, Vector3 p, float near = 3) => Game.Flat(u.transform.position, p) < near;

        [UnityTest]
        public IEnumerator VillagersWorkThroughTheirOrders()
        {
            yield return Ready(3); var field = Field(Me, 14); var v = Make<Villager>(Me, UnitKind.Villager, field); Vector3 a = field + Vector3.right * 10, b = field - Vector3.right * 10; controls.Select(v);
            Go(a, false); Go(b, true); Assert.AreEqual(1, v.Errands.Count); Assert.IsTrue(Run(30, () => At(v, a)), "first here"); Assert.IsTrue(Run(30, () => At(v, b)), "then there"); Run(1); Assert.IsTrue(v.IsIdle && !v.IsMoving, "and waits: " + v.Status);
            // gather, build, gather again, build again, and stay at the last work
            var tree = game.FindNode(Me, ResourceKind.Wood, field, 300); var berries = game.FindNode(Me, ResourceKind.Food, field, 400); var second = game.FindNode(Me, ResourceKind.Wood, field, 300, tree); tree.Take(tree.Amount - 26); berries.Take(berries.Amount - 18); var house = Put(Me, BuildingKind.House, 26); var well = Put(Me, BuildingKind.Well, 26); float wood = Me.Stock[ResourceKind.Wood], food = Me.Stock[ResourceKind.Food];
            controls.Command(null, tree, tree.transform.position); controls.Command(house, null, house.transform.position, false, true); controls.Command(null, berries, berries.transform.position, false, true); controls.Command(well, null, well.transform.position, false, true); controls.Command(null, second, second.transform.position, false, true); Assert.AreEqual(4, v.Errands.Count);
            Assert.IsTrue(Run(5, () => v.GatheringKind == ResourceKind.Wood), v.Status); Assert.IsTrue(Run(260, () => v.Task == VillagerTask.Building), "wood first, then the house: " + v.Status); Assert.IsTrue(!tree || tree.Amount <= 0, "the tree is used up first"); Assert.Greater(Me.Stock[ResourceKind.Wood], wood + 25, "all of its wood came home"); Assert.IsFalse(house.Complete);
            Assert.IsTrue(Run(90, () => v.GatheringKind == ResourceKind.Food), "then food: " + v.Status); Assert.IsTrue(house.Complete, "the house stands"); Assert.IsTrue(Run(300, () => well.Builders > 0), "then the well: " + v.Status); Assert.IsTrue(!berries || berries.Amount <= 0, "the bush is empty first"); Assert.Greater(Me.Stock[ResourceKind.Food], food - 20, "food came home"); Assert.IsTrue(Run(90, () => v.GatheringKind == ResourceKind.Wood), "then wood again: " + v.Status); Assert.IsTrue(well.Complete); Assert.AreEqual(0, v.Errands.Count);
            Run(120); Assert.AreEqual(ResourceKind.Wood, v.GatheringKind, "the last work goes on");
            // a click without Shift, or Stop, forgets the queue
            Go(a, true); Go(b, true); Assert.AreEqual(2, v.Errands.Count); Go(b, false); Assert.AreEqual(0, v.Errands.Count); Go(a, true); controls.StopSelected(); Assert.AreEqual(0, v.Errands.Count); Run(3); Assert.IsFalse(v.IsMoving);
            // orders that make no sense any more are skipped
            var spare = Put(Me, BuildingKind.House, 30); Go(a, false); controls.Command(spare, null, spare.transform.position, false, true); Go(b, true); spare.Work(500); Assert.IsTrue(Run(60, () => At(v, b)), "skips the finished house: " + v.Status);
        }

        [UnityTest]
        public IEnumerator FarmersBuildersAndLoadsKeepTheirQueue()
        {
            yield return Ready(4); Me.Reach(Age.Settlement); var farm = Put(Me, BuildingKind.Farm, 30, true); var site = Put(Me, BuildingKind.Storehouse, 40); var v = Make<Villager>(Me, UnitKind.Villager, farm.Doorstep); controls.Select(v);
            controls.Command(farm, null, farm.transform.position); Assert.IsTrue(Run(30, () => v.GatheringKind == ResourceKind.Food), "farms: " + v.Status); controls.Command(site, null, site.transform.position, false, true); controls.Command(farm, null, farm.transform.position, false, true);
            float had = Me.Stock[ResourceKind.Food]; Assert.IsTrue(Run(400, () => v.Task == VillagerTask.Building), "builds after the harvest: " + v.Status); Assert.Greater(Me.Stock[ResourceKind.Food], had + 22, "after a few loads"); Assert.IsTrue(Run(120, () => v.GatheringKind == ResourceKind.Food), "and farms again: " + v.Status); Assert.IsTrue(site.Complete); Run(60); Assert.AreEqual(ResourceKind.Food, v.GatheringKind);
        }

        [UnityTest]
        public IEnumerator TroopsAndShipsFollowWaypoints()
        {
            yield return Ready(5); var field = Field(Me, 16); var troops = Enumerable.Range(0, 5).Select(i => Make<Soldier>(Me, UnitKind.Spearman, field + Vector3.right * i)).ToList(); controls.Select(troops.Cast<Entity>().ToArray()); Vector3 a = field + Vector3.forward * 13, b = field + Vector3.right * 13, c = field - Vector3.forward * 13;
            Go(a, false); Go(b, true); Go(c, true); foreach (var p in new[] { a, b, c }) Assert.IsTrue(Run(40, () => troops.All(t => At(t, p, 9))), $"all pass {p - field}: {string.Join(", ", troops.Select(t => t.Status))}"); Run(4); Assert.IsTrue(troops.All(t => t.IsIdle));
            var ship = Me.Ship; controls.Select(ship); var from = ship.transform.position; var way = new System.Collections.Generic.List<Vector3>(); for (int i = 0; i < 40 && way.Count < 2; i++) if (game.Map.Nav.Nearest(from + Quaternion.Euler(0, i * 47, 0) * Vector3.forward * 70, true, 20, out var w) && game.Map.Nav.SameRegion(w, from) && way.TrueForAll(o => Game.Flat(o, w) > 40)) way.Add(w);
            controls.Command(null, null, way[0]); controls.Command(null, null, way[1], false, true); foreach (var p in way) Assert.IsTrue(Run(120, () => At(ship, p, 8)), "sails there: " + ship.Status);
        }

        [UnityTest]
        public IEnumerator PeopleWalkOverTheLandBridge()
        {
            yield return Ready(1); var bridge = game.Map.Bridges.First(); var mid = new Vector3(bridge.Middle.x, 0, bridge.Middle.y); Vector2 first = bridge.Line[0], last = bridge.Line[^1]; Assert.IsTrue(game.Map.Nav.Nearest(new Vector3(first.x, 0, first.y), false, 15, out var a)); Assert.IsTrue(game.Map.Nav.Nearest(new Vector3(last.x, 0, last.y), false, 15, out var b));
            var s = (Soldier)game.SpawnUnit(Me, UnitKind.Spearman, game.Map.OnGround(a)); s.MoveTo(b); bool wet = false; Assert.IsTrue(Run(120, () => { wet |= game.Map.HeightAt(s.transform.position) < 0; return At(s, b); }), "crosses: " + s.Status); Assert.IsFalse(wet, "with dry feet");
            Me.Stock.Add(ResourceKind.Wood, 100); Assert.IsFalse(game.CanPlace(Me, BuildingKind.Lookout, game.Map.OnGround(mid), out var why)); Debug.Log("PLAYTEST bridge: " + why);
        }

        /// <summary>A landmark must be easy to place, or people get stuck in their age.</summary>
        [UnityTest]
        public IEnumerator EveryHomeHasRoomForLandmarks([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            yield return Settled(seed); foreach (var p in game.Players)
            {
                p.Reach(Age.Landfall); var mark = p.LandmarksFor(Age.Settlement).First(); while (p.VillagerCount < 11) Make<Villager>(p, UnitKind.Villager, p.Home.Doorstep); int land = 0, ok = 0, free = 0, house = 0; var why = new System.Collections.Generic.Dictionary<string, int>();
                for (int x = -70; x <= 70; x += 5) for (int z = -70; z <= 70; z += 5) { var q = game.Map.OnGround(p.Home.transform.position + new Vector3(x, 0, z)); if (q.y < 1 || !game.Map.Nav.SameRegion(q, p.Home.Doorstep)) continue; land++; var look = Toward(q, p.Home.transform.position + Vector3.forward * .01f); if (game.CanPlace(p, mark, q, look, out _, true)) free++; if (game.CanPlace(p, mark, q, look, out var reason)) ok++; else why[reason] = (why.TryGetValue(reason, out var n) ? n : 0) + 1; if (game.CanPlace(p, BuildingKind.House, q, out _)) house++; }
                Debug.Log($"PLAYTEST room seed {seed} {p.Name}: landmark {100 * ok / land}%, {100 * free / land}% with clearing, house {100 * house / land}% of {land} | {string.Join(", ", why.OrderByDescending(w => w.Value).Select(w => $"{w.Key} {100 * w.Value / land}%"))}"); Assert.Greater(ok, 3, "free places for a landmark"); Assert.Greater(free, 40, "places for a landmark");
            }
        }
    }
}
