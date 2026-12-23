using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HearthAndDominion.Tests
{
    /// <summary>People kneel before a temple, faith comes in, and heaven answers as long as enough of them pray.</summary>
    public sealed class PrayerTests : MatchBase
    {
        Building temple; readonly List<Villager> men = new();
        /// <summary>A town with a temple and that many villagers who all cut wood.</summary>
        IEnumerator Town(int villagers, CivKind civ = CivKind.Germans, int seed = 3)
        {
            yield return Settled(seed, civ, civ == CivKind.Germans ? CivKind.Greeks : CivKind.Germans); Calm(); foreach (var p in game.Players) p.Reach(Age.Stronghold); temple = Put(Me, BuildingKind.Temple, 26, true); men.Clear(); men.AddRange(Me.Villagers.Where(v => !v.IsHunter)); while (men.Count < villagers) men.Add(Make<Villager>(Me, UnitKind.Villager, Me.Home.Doorstep));
            foreach (var v in men) Assert.IsTrue(v.Gather(game.FindNode(Me, ResourceKind.Wood, v.transform.position, 300)), "has work"); Run(3);
        }
        void Kneeling(int count) { Assert.IsTrue(Run(70, () => temple.Congregation.Count(u => u.IsPraying) == count), $"{temple.Congregation.Count(u => u.IsPraying)} of {count} kneel: " + string.Join(", ", temple.Congregation.Select(Doing))); }

        [UnityTest]
        public IEnumerator PatronsComeOneByOneAndLeaveSlowly([Values] CivKind civ)
        {
            yield return Town(16, civ); var work = Me.WorkRate; var before = men.ToDictionary(v => v, v => v.GatheringKind); int one = Balance.PrayersFor(1, Me.People), two = Balance.PrayersFor(2, Me.People), three = Balance.PrayersFor(3, Me.People); Assert.Less(one, two); Assert.Less(two, three); Assert.LessOrEqual(three, Balance.PrayerPlaces);
            Assert.AreEqual(0, Me.Prayers()); Assert.AreEqual(0, Me.FaithRate); float faith = Me.Stock[ResourceKind.Faith]; Run(5); Assert.AreEqual(faith, Me.Stock[ResourceKind.Faith], "no faith from nothing"); var guard = Make<Soldier>(Me, UnitKind.Spearman, Me.Home.Doorstep); var hurt = Make<Soldier>(Me, UnitKind.Spearman, Field(Me, 5, 80)); hurt.Hurt(hurt.MaxHealth * .5f, null); float armor = Me.Of(Stat.Armor), blow = Me.Of(Stat.Attack);
            // the first few kneel, everyone in their own place, and look at the temple
            for (int i = 0; i < one; i++) Assert.IsTrue(men[i].Pray(temple)); Assert.AreEqual(one, Me.Prayers(true)); Assert.AreEqual(0, Me.Prayers(), "still walking"); Assert.AreEqual(0, Me.Patrons); Kneeling(one); Assert.AreEqual(one, Me.Prayers()); Assert.AreEqual(one * Balance.LayFaith * Me.Of(Stat.Faith), Me.FaithRate, .001f); faith = Me.Stock[ResourceKind.Faith]; Assert.Less(Me.Grace, 1);
            Run(Balance.GraceComes + 1); Assert.AreEqual(1, Me.Patrons); Assert.AreEqual(work * 1.12f, Me.WorkRate, .001f); Assert.AreEqual(one * Balance.LayFaith * Me.Of(Stat.Faith) * (Balance.GraceComes + 1), Me.Stock[ResourceKind.Faith] - faith, .3f, "faith comes in"); Assert.AreEqual(.5f, hurt.Life, .02f, "nobody heals yet"); Run(30); Assert.AreEqual(1, Me.Patrons, "no more than they earned");
            for (int i = one; i < three; i++) Assert.IsTrue(men[i].Pray(temple)); Kneeling(three); Run(Balance.GraceComes * 2 + 1); Assert.AreEqual(3, Me.Patrons); Assert.AreEqual(armor + 1, Me.Of(Stat.Armor)); Assert.AreEqual(blow * 1.15f, Me.Of(Stat.Attack), .001f); Run(20); Assert.Greater(hurt.Life, .6f, "wounds heal far away from every temple"); Assert.IsTrue(guard.Alive);
            var places = temple.Congregation.Select(u => u.transform.position).ToList(); for (int i = 0; i < places.Count; i++) { var u = temple.Congregation[i]; Assert.IsTrue(game.Map.Nav.IsWalkable(places[i], Me.Index)); Assert.LessOrEqual(temple.Foot.Distance(places[i]), Balance.PrayerReach); Assert.Greater(Vector3.Dot(u.transform.forward, (temple.transform.position - places[i]).normalized), .5f, "looks at the temple"); for (int k = 0; k < i; k++) Assert.Greater(Game.Flat(places[i], places[k]), 1f, "nobody kneels on somebody else"); }
            // they stand up and do what they did before, and the patrons turn away one after the other
            foreach (var u in temple.Congregation.ToList()) Assert.IsTrue(((Villager)u).Rise()); Assert.AreEqual(0, temple.Praying); Assert.AreEqual(3, Me.Patrons, "not at once"); Run(2); foreach (var v in men) { Assert.AreEqual(VillagerTask.Gathering, v.Task, v.Status); Assert.AreEqual(before[v], v.GatheringKind); } Run(Balance.GraceGoes / 2); Assert.AreEqual(3, Me.Patrons, "a short pause costs nothing"); Assert.AreEqual(blow * 1.15f, Me.Of(Stat.Attack), .001f);
            Run(Balance.GraceGoes / 2); Assert.AreEqual(2, Me.Patrons); Assert.AreEqual(blow, Me.Of(Stat.Attack), .001f); Run(Balance.GraceGoes); Assert.AreEqual(1, Me.Patrons); Assert.AreEqual(work * 1.12f, Me.WorkRate, .001f, "the first helps to the end"); Run(Balance.GraceGoes); Assert.AreEqual(0, Me.Patrons); Assert.AreEqual(work, Me.WorkRate, .001f); Assert.AreEqual(0, Me.Grace); Assert.AreEqual(0, Me.FaithRate);
        }

        [UnityTest]
        public IEnumerator OnlyTenFindAPlaceAndMonksCountThreeTimes([Values] CivKind civ)
        {
            yield return Town(14, civ, 5); var hunter = Make<Villager>(Me, UnitKind.Hunter, Me.Home.Doorstep); Assert.IsFalse(hunter.Pray(temple), "hunters only hunt"); int came = men.Count(v => v.Pray(temple)); Assert.AreEqual(Balance.PrayerPlaces, came); Assert.AreEqual(Balance.PrayerPlaces, temple.Praying); Kneeling(Balance.PrayerPlaces);
            foreach (var v in men.Where(v => v.Church)) Assert.IsTrue(v.Pray(temple), "asked twice changes nothing"); Assert.AreEqual(Balance.PrayerPlaces, temple.Praying); var late = men.First(v => !v.Church); Assert.AreEqual(VillagerTask.Gathering, late.Task, "goes on working"); men.First(v => v.Church).MoveTo(Me.Home.Doorstep); Assert.AreEqual(Balance.PrayerPlaces - 1, temple.Praying); Assert.IsTrue(late.Pray(temple)); men.First(v => v.Church && v != late).MoveTo(Me.Home.Doorstep);
            int now = Me.Prayers(true); var monk = Make<Monk>(Me, UnitKind.Monk, temple.Doorstep); Assert.IsTrue(monk.Pray(temple)); Assert.AreEqual(now + 3, Me.Prayers(true)); Kneeling(Balance.PrayerPlaces); Assert.AreEqual(now + 3, Me.Prayers()); Assert.AreEqual(((Balance.PrayerPlaces - 1) * Balance.LayFaith + Balance.PrayerFaith) * Me.Of(Stat.Faith), Me.FaithRate, .001f);
            // the dead do not pray, and nobody prays in a burning temple
            var gone = temple.Congregation.OfType<Villager>().First(); gone.Hurt(9999, null); Run(.3f); Assert.AreEqual(Balance.PrayerPlaces - 1, temple.Praying); temple.Ignite(-1); Run(.5f); Assert.AreEqual(0, temple.Praying); Assert.AreEqual(0, Me.Prayers()); Assert.IsFalse(late.Pray(temple)); foreach (var v in men.Where(v => v && v.Alive && v.IsIdle == false)) Assert.AreNotEqual(VillagerTask.Praying, v.Task); Assert.Greater(men.Count(v => v && v.Alive && v.Task == VillagerTask.Gathering), 9, "back at work");
        }

        [UnityTest]
        public IEnumerator PrayerWaitsInTheListOfOrders()
        {
            yield return Town(8); var house = Put(Me, BuildingKind.House, 26); var v = men[0]; v.Build(house); Run(1); Assert.AreSame(house, v.Site); Assert.IsTrue(v.Pray(temple)); Kneeling(1); Assert.IsTrue(v.Rise()); Assert.AreSame(house, v.Site, "goes back to the building site"); Assert.IsTrue(Run(120, () => house.Complete));
            // first a walk, then the prayer, then the next order: praying has no end, so it makes room for whatever waits
            var u = men[1]; u.MoveTo(Me.Home.Doorstep); Assert.IsTrue(game.Orders.Give(u, new Errand { Deed = Deed.Pray, Who = temple, At = temple.transform.position, Text = "pray" }, true)); Kneeling(1); Assert.AreEqual("Praying", u.Status); var tree = game.FindNode(Me, ResourceKind.Wood, u.transform.position, 300); Assert.IsTrue(game.Orders.Give(u, new Errand { Deed = Deed.Gather, Node = tree, At = tree.transform.position, Text = "gather wood" }, true)); Run(.5f); Assert.AreEqual(VillagerTask.Gathering, u.Task); Assert.AreEqual(0, temple.Praying);
            // somebody who fights back or flees while praying is not lost
            var w = men[2]; w.Pray(temple); Kneeling(1); temple.Hurt(99999, null); Run(1); Assert.IsFalse(temple.Here()); Assert.AreEqual(VillagerTask.Gathering, w.Task, w.Status);
        }

        [UnityTest]
        public IEnumerator TheRivalPraysToo()
        {
            yield return Settled(3); Calm(); foreach (var p in game.Players) p.Reach(Age.Stronghold); var church = Put(Foe, BuildingKind.Temple, 28, true); while (Foe.VillagerCount < 30) Make<Villager>(Foe, UnitKind.Villager, Foe.Home.Doorstep).Gather(game.FindNode(Foe, ResourceKind.Wood, Foe.Home.Doorstep, 300)); var mind = new ComputerPlayer(game, Foe, Difficulty.Normal); game.Computers.Add(mind);
            Assert.IsTrue(Run(150, () => Foe.Patrons >= 2), $"{Foe.Patrons} patrons, {Foe.Prayers()} prayers of {Foe.People} people, {church.Praying} at the church"); int laymen = Foe.Villagers.Count(v => v.Church); Debug.Log($"PLAYTEST the rival: {Foe.People} people, {laymen} villagers and {church.Congregation.Count(u => u is Monk)} monks pray, {Foe.FaithRate * 60:0} faith a minute"); Assert.LessOrEqual(laymen, Balance.PrayersFor(2, Foe.People) + 1);
            foreach (var k in new[] { ResourceKind.Food, ResourceKind.Water, ResourceKind.Faith }) Foe.Stock.Consume(k, 99999); Assert.IsTrue(Run(12, () => Foe.Villagers.All(v => !v.Church)), "nobody prays on an empty stomach");
        }
    }
}
