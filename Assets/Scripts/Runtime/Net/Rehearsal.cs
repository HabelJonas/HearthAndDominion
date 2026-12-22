using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>
    /// Two real games on one computer play with each other and write down what they see. Started with "-rehearse host -note FILE" and "-rehearse guest -note FILE"; the file carries the invite code.
    /// Silent, and the settings of the player stay as they are. "-way near" goes through the list of games in the network, "-way far" only over the internet.
    /// </summary>
    public sealed class Rehearsal : MonoBehaviour
    {
        static string role; string way, note; float loss, frames, worst, since; int seen = -1, jumps; bool stop, heard, outside; int boards; readonly Dictionary<int, Vector3> last = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Look()
        {
            role = Option("-rehearse"); if (Application.isEditor || role == null) return; Benchmark.Quiet(); Settings.Prefix = "rehearsal."; Settings.EdgeScroll = Settings.LockPointer = false; Saves.Folder = Path.Combine(Application.temporaryCachePath, "rehearsal-saves"); var go = new GameObject("Rehearsal"); DontDestroyOnLoad(go); go.AddComponent<Rehearsal>();
        }
        static string Option(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        static void Say(string text) => Debug.Log($"REHEARSAL {role,-5} {Time.realtimeSinceStartup,6:0.0} {text}");
        Session S => Session.Current; Game G => Game.Current;

        IEnumerator Start()
        {
            way = Option("-way") ?? "both"; note = Option("-note"); float.TryParse(Option("-loss") ?? "0", out loss); Session.Online = way != "near"; Session.Near = way is not ("far" or "alone"); if (way == "alone") Meeting.Boards = Array.Empty<string>(); Settings.PlayerName = role == "host" ? "Anna" : "Ben"; yield return null; yield return null; StartCoroutine(role == "host" ? Host() : Guest());
        }
        IEnumerator Until(Func<bool> done, string what, float patience = 60)
        {
            float from = Time.unscaledTime; while (!done()) { if (Time.unscaledTime - from > patience) { Say($"FAILED: waited for {what}; {(S ? $"{S.Stage}, {S.Hint}, {S.Problem}, {Way}, {S.Meeting?.Trouble}" : "no session")}"); stop = true; Application.Quit(); yield break; } yield return null; } Say($"{what} after {Time.unscaledTime - from:0.0} s");
        }
        IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime; Time.unscaledTime - t < seconds && !stop;) yield return null; }
        void Rain() { if (loss <= 0 || S?.Port == null) return; var dice = new System.Random(5); S.Port.Weather = (_, _, _) => { lock (dice) return dice.NextDouble() * 100 >= loss; }; }

        string Way => $"boards reached: {boards}, letters from the other side: {heard}, own address seen from outside: {outside}";

        IEnumerator Host()
        {
            G.Begin(new MatchSetup { Seed = 5, Human = CivKind.Greeks, Rival = CivKind.Germans, ComputerControlsHuman = true }); G.enabled = false; while (G.Clock < 60 * 14) { for (int i = 0; i < 200; i++) G.Tick(.1f); yield return null; } G.enabled = true; G.Players[0].KnowsMap = false; Say($"a town of {G.Human.People} people is ready");
            var s = Session.Host(out var problem); if (!s) { Say("FAILED: " + problem); Application.Quit(); yield break; } Rain(); File.WriteAllText(note + ".new", s.Code); File.Move(note + ".new", note); StartCoroutine(Welcome()); yield return Until(() => S.Stage == Stage.Playing, "the friend plays along", 90); Say($"connected: {(S.Link.IsLocal ? "private" : "public")} address, {S.Ping} ms, {Way}"); yield return Wait(50);
            Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene("Game"); yield return Until(() => !G.Running && S.FriendHere, "both are in the lobby"); yield return Wait(1); S.Choose(versus: true); yield return Wait(1); var setup = S.Setup(); setup.Seed = 3; G.Begin(setup); yield return Until(() => S.Stage == Stage.Playing, "the second match, against each other"); yield return Wait(35); Say($"the friend has {G.Players[1].People} people and {G.Players[1].Buildings.Count()} buildings"); Session.End(); yield return Wait(1); Application.Quit();
        }
        IEnumerator Welcome() { while (!stop) { if (S && S.Stranger != null) { Say($"{S.Stranger} asks to come in"); S.Answer(true); } yield return null; } }

        IEnumerator Guest()
        {
            yield return Until(() => File.Exists(note), "the code", 90); yield return Wait(way == "far" ? 6 : .3f); var s = Session.Browse(out var problem); if (!s) { Say("FAILED: " + problem); Application.Quit(); yield break; } Rain();
            if (way == "near") { yield return Until(() => S.Nearby.Any(g => g.Fits), "the game of a neighbour"); S.Join(S.Nearby.First(g => g.Fits)); } else S.Join(File.ReadAllText(note)); yield return Until(() => S.Stage is Stage.Lobby or Stage.Loading or Stage.Playing, "connected"); yield return Until(() => S.Stage == Stage.Playing, "the match is here"); Say($"{(S.Link.IsLocal ? "private" : "public")} address, {S.Ping} ms, {Way}");
            FindAnyObjectByType<RtsCamera>().Focus(G.Human.Home.transform.position, true); yield return Wait(4); var delays = new List<float>(); foreach (var v in G.Human.Villagers.Take(8).ToList())
            {
                if (!v.Here() || v.Aboard) continue; var to = G.Map.OnGround(v.transform.position + v.transform.forward * 9); if (!G.Map.Nav.IsWalkable(to)) continue; float at = Time.unscaledTime; G.Orders.Give(v, new Errand { Deed = Deed.Walk, At = to, Text = "walk" }, false); while (v.Here() && Time.unscaledTime - at < 2 && !(v.IsMoving && Game.Flat(v.Destination, to) < 2)) yield return null; delays.Add(Time.unscaledTime - at); yield return Wait(.2f);
            }
            Say($"{delays.Count} orders, seen here after {string.Join(" ", delays.Select(d => $"{d * 1000:0}"))} ms"); yield return Wait(4); yield return Photo("guest-town"); Say("the line breaks"); var weather = S.Port.Weather; S.Port.Weather = (_, _, _) => false; yield return Until(() => S.Stage == Stage.Broken, "noticed", 20); yield return Wait(3); S.Port.Weather = weather; yield return Until(() => S.Stage == Stage.Playing, "back in the match", 40);
            yield return Until(() => !G.IsReplica && S.Stage == Stage.Lobby, "the host is back in the lobby", 90); yield return Until(() => S.Stage == Stage.Playing && G.IsReplica, "the second match"); var ship = G.Human.Ship; var site = G.Map.Islands.SelectMany(i => G.Map.HearthSites(i)).Where(x => G.Map.Nav.SameRegion(ship.transform.position, x.Anchorage)).OrderBy(x => Game.Flat(x.Anchorage, ship.transform.position)).First(); bool sent = G.Orders.Found(ship, site); FindAnyObjectByType<RtsCamera>().Focus(ship.transform.position, true); Say($"sets out to found a Hearth: {sent}, as {G.Human.Civ.Name}");
            yield return Wait(26); Say($"ship {(ship ? ship.Status : "gone")}, Hearth {(G.Human.Hearth ? $"{G.Human.Hearth.Progress:P0}" : "none")}"); yield return Photo("guest-sea"); yield return Until(() => S.Stage == Stage.Failed, "the host has left"); Say(S.Problem); Application.Quit();
        }
        static IEnumerator Photo(string name) { ScreenCapture.CaptureScreenshot(Path.Combine(Application.persistentDataPath, "rehearsal-" + name + ".png")); yield return null; yield return null; }

        /// <summary>Every five seconds of the match, on both sides: who is where, and how smoothly it runs.</summary>
        void LateUpdate()
        {
            frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (S && S.Meeting is { } m) { boards = Mathf.Max(boards, m.Reached); heard |= m.Answered; } outside |= S && S.Port is { SeenOutside: true }; if (!G || !G.Running || !S || S.Stage != Stage.Playing) return; var g = G; var units = g.Players.SelectMany(p => p.Entities).OfType<Unit>().Where(u => u.Present).ToList(); foreach (var u in units) { if (last.TryGetValue(u.Id, out var was) && Game.Flat(was, u.transform.position) > 3 * Mathf.Max(3, u.Info.Speed) * Mathf.Max(Time.unscaledDeltaTime, .008f) + .05f) jumps++; last[u.Id] = u.transform.position; }
            int now = Mathf.FloorToInt(g.Clock / 5); if (now == seen) return; seen = now; float time = Time.unscaledTime - since; Vector3 middle = units.Aggregate(Vector3.zero, (a, u) => a + u.transform.position) / Mathf.Max(1, units.Count);
            Debug.Log($"REHEARSAL at {now * 5,5} s: {string.Join(" | ", g.Players.Select(p => $"{p.Age} {p.People} people {p.Buildings.Count()} buildings {p.Soldiers.Count()} troops, {string.Join(" ", Balance.Resources.Select(k => p.Stock[k].ToString("0")))}"))} | middle {middle.x:0.0} {middle.z:0.0} | {g.Sum():x8}");
            Say($"{frames / Mathf.Max(.01f, time):0} FPS, longest {worst * 1000:0} ms, {jumps} jumps, {S.Ping} ms ping, {(S.Link == null ? "" : $"in {S.Link.BytesIn / 1024} KB, out {S.Link.BytesOut / 1024} KB, {S.Link.Resent} again, backlog {S.Link.Backlog}")}{(g.Replica is { } r ? $", {r.Late * 1000:0} ms late, {r.Gaps} gaps, trouble: {r.Trouble ?? "none"}" : "")}"); frames = worst = jumps = 0; since = Time.unscaledTime;
        }
    }
}
