using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HearthAndDominion
{
    public enum Stage { Browsing, Calling, Asking, Lobby, Loading, Playing, Broken, Failed }

    /// <summary>A line for the person at the screen, with at most two answers.</summary>
    public sealed class Notice { public string Text; public (string label, Action run)[] Answers = Array.Empty<(string, Action)>(); }

    /// <summary>
    /// Playing with a friend, from the first knock to the goodbye. It lives longer than a match: the host may start, load and end as many as they like, and the friend comes along.
    /// The host sends the whole match once, and from then on only what happens. The same way serves a new match, a saved one, joining in the middle and coming back after a lost connection.
    /// </summary>
    public sealed partial class Session : MonoBehaviour
    {
        const int MostMatch = 48 << 20; const float LoadPatience = 60;
        public static Session Current { get; private set; }
        /// <summary>Both sides must run a build of the same files, on Windows or Linux. In the editor all are the same.</summary>
        public static int Build { get; } = Sign(Stamp() + Application.version);
        /// <summary>GameBuild leaves this file beside the data of the game. It says what the build was made from, while the engine's own number is another one for every build.</summary>
        public const string StampFile = "stamp.txt";
        static string Stamp() { try { return File.ReadAllText(Path.Combine(Application.dataPath, StampFile)).Trim(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return Application.buildGUID; } }
        static int Sign(string s) { int h = 5381; foreach (char c in s ?? "") h = unchecked(h * 33 + c); return h; }

        public bool IsHost { get; private set; }
        public Stage Stage { get; private set; } = Stage.Browsing;
        /// <summary>Why it did not work, in words for the player.</summary>
        public string Problem { get; private set; }
        public string FriendName { get; private set; } = "";
        public string MyName => Clean(Settings.PlayerName, IsHost ? "Host" : "Friend");
        public static string Clean(string name, string otherwise) { name = Shared.Plain(name, 20); return name == "" ? otherwise : name; }
        NetPort port; NetLink link; Meeting meeting; RouterDoor router; readonly Queue<byte[]> later = new(); Task<byte[]> packing; Game game; byte[] token = Array.Empty<byte>(); int match;

        // ---------- what both have agreed on ----------
        public MatchSetup Plan { get; private set; } = MatchSetup.Usual;
        /// <summary>The friend leads a people of their own, on the same side or on another one. Otherwise both lead the first people together.</summary>
        public bool Versus { get => Plan.Versus; private set => Plan.Versus = value; }
        public CivKind HostCiv => Plan.Human; public CivKind FriendCiv => Plan.Rival; public Difficulty Difficulty => Plan.Difficulty; public bool Winters => Plan.Winters;
        /// <summary>Is a match running at the host?</summary>
        public bool Running { get; private set; }

        public int Ping => link?.Ping ?? 0;
        public bool FriendHere => link is { State: LinkState.Open } && Stage is Stage.Lobby or Stage.Loading or Stage.Playing;
        /// <summary>This match is shared: pausing concerns both, and time belongs to the session.</summary>
        public bool Shares => game && game.Running && (game.IsReplica || game.Echo != null || missing);
        public NetLink Link => link; public NetPort Port => port; public Meeting Meeting => meeting;

        static Session Make(bool host) { End(); var s = new GameObject("Session").AddComponent<Session>(); DontDestroyOnLoad(s.gameObject); s.IsHost = host; Current = s; return s; }
        /// <summary>Says goodbye and closes every door.</summary>
        public static void End() { if (!Current) return; var s = Current; s.Close(); Current = null; Destroy(s.gameObject); }
        void OnApplicationQuit() => Close();
        void OnDestroy() { Close(); if (Current == this) Current = null; }
        void Close()
        {
            SeeAgain(); if (game) { game.Echo = null; if (Shares || missing) Time.timeScale = 1; } missing = false; var p = port; var m = meeting; var r = router; port = null; meeting = null; router = null; link = null; if (p == null) return; m?.Dispose();
            if (r != null) Task.Run(r.Dispose).Wait(1600); p.Dispose();
        }

        // ---------- every picture ----------
        int vsync = -1;
        void Update()
        {
            if (port == null) return; try { if (IsHost) TickHost(); else TickGuest(); }
            catch (Exception e) when (e is InvalidDataException or EndOfStreamException) { Debug.LogWarning("Network: " + e.Message); }
            if (this && port != null) { Flow(); KeepAwake(); }
        }
        /// <summary>A window nobody sees may not hold up the match: without this, the screen decides when the next picture is due.</summary>
        void KeepAwake()
        {
            bool blind = !Application.isFocused && Shares && !Application.isBatchMode; if (blind && vsync < 0) { vsync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; } else if (!blind) SeeAgain();
        }

        void SeeAgain() { if (vsync < 0) return; QualitySettings.vSyncCount = vsync; Application.targetFrameRate = -1; vsync = -1; }

        // ---------- sending ----------
        static Wire Say(char what, int room = 64) { var w = new Wire(room); w.Byte(what); return w; }
        /// <summary>Everything waits behind the match while that is being packed, so the order stays right.</summary>
        void Send(Wire w) { if (link == null) return; if (packing != null) later.Enqueue(w.ToArray()); else link.Send(w); }
        void Flow()
        {
            if (packing is not { IsCompleted: true } done) return; packing = null; if (done.IsFaulted) { Debug.LogError(done.Exception); return; } link?.Send(done.Result, done.Result.Length); while (later.Count > 0) { var m = later.Dequeue(); link?.Send(m, m.Length); }
        }

        // ---------- time ----------
        int paused; bool held, missing; float heldSince;
        /// <summary>Who has stopped the clock: nobody, the host or the friend.</summary>
        public string PausedBy => paused == 0 ? null : (paused == 1) == IsHost ? "You" : FriendName;
        public void TogglePause() { if (!Shares) return; int now = paused != 0 ? 0 : IsHost ? 1 : 2; if (IsHost) { paused = now; Tell(); } else { var w = Say('P'); w.Bool(now != 0); Send(w); } }
        void Tell() { var w = Say('Z'); w.Byte(paused); w.Bool(held); Send(w); }

        // ---------- names ----------
        /// <summary>Called when a match stands but does not run yet: from the start everybody has the right name.</summary>
        public void Introduce(Game g) { foreach (var p in g.Players) { p.Person = !g.Setup.Versus || p.Index > 1 ? null : (p.Index == 0) == IsHost ? MyName : FriendName == "" ? "Your friend" : FriendName; p.Name = p.Index == g.Seat ? "You" : p.Person ?? g.NameFor(p.Index); } }

        /// <summary>What the person at this screen should know or decide right now, over the running match. Null when all is well.</summary>
        public Notice Notice { get; private set; }
        void Note(string text, params (string, Action)[] answers) { if (text == null) Notice = null; else if (Notice == null || Notice.Text != text || Notice.Answers.Length != answers.Length) Notice = new Notice { Text = text, Answers = answers }; }

        internal static byte[] Pack(byte[] head, byte[] match) { var ms = new MemoryStream(); ms.Write(head, 0, head.Length); using (var zip = new GZipStream(ms, System.IO.Compression.CompressionLevel.Fastest, true)) zip.Write(match, 0, match.Length); return ms.ToArray(); }
        internal static byte[] Unpack(byte[] data, int from, int size)
        {
            if (size is < 1 or > MostMatch) throw new InvalidDataException("match too large"); var whole = new byte[size]; using var zip = new GZipStream(new MemoryStream(data, from, data.Length - from), CompressionMode.Decompress); int at = 0; while (at < size) { int n = zip.Read(whole, at, size - at); if (n <= 0) throw new InvalidDataException("match too short"); at += n; } return whole;
        }
        static void Menu() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    }
}
