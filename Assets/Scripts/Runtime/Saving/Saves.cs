using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace HearthAndDominion
{
    /// <summary>What the list of saved games shows. It stands at the front of the file, so the list does not have to read whole matches.</summary>
    public sealed class SavedGame
    {
        public string Name; public long Ticks; public float Clock; public CivKind Human, Rival; public Difficulty Difficulty; public Age Age; public int People, Peoples; public byte[] Picture;
        [Unsaved] public string Path;
        /// <summary>Why this file cannot be loaded, or null.</summary>
        [Unsaved] public string Problem;
        public DateTime When => new DateTime(Ticks, DateTimeKind.Utc).ToLocalTime();
    }

    /// <summary>The folder with saved games. A file is first written completely under another name, so a crash or a full disk never damages the old one.</summary>
    public static class Saves
    {
        /// <summary>2: everything stands on squares.</summary>
        const int Version = 2; const string Ending = ".save", Quick = "Quick save"; const int Autosaves = 3; static readonly byte[] Mark = { (byte)'H', (byte)'D', (byte)'S', (byte)'A', (byte)'V', (byte)'E', 13, 10 };
        static string folder;
        /// <summary>Tests use a folder of their own.</summary>
        public static string Folder { get => folder ??= Path.Combine(Application.persistentDataPath, "Saves"); set { Finish(); folder = value; } }

        // ---------- names ----------
        /// <summary>Only characters that every file system and the font of the game know.</summary>
        public static string Clean(string name)
        {
            var kept = new string((name ?? "").Where(c => c < 0x100 && char.IsLetterOrDigit(c) || " -_,.'()!+".IndexOf(c) >= 0).ToArray()).Trim(' ', '.'); return kept.Length > 40 ? kept.Substring(0, 40).Trim(' ', '.') : kept;
        }
        static string PathOf(string name) => Path.Combine(Folder, name + Ending);
        public static bool Exists(string name) { Finish(); name = Clean(name); return name != "" && File.Exists(PathOf(name)); }
        public static string QuickName => Quick;
        /// <summary>Takes the free place, or the oldest one.</summary>
        public static string NextAutosave() { Finish(); return Enumerable.Range(1, Autosaves).Select(i => $"Autosave {i}").OrderBy(n => File.Exists(PathOf(n)) ? File.GetLastWriteTimeUtc(PathOf(n)).Ticks : 0).First(); }

        // ---------- writing ----------
        static Task writing = Task.CompletedTask; static readonly Queue<(SavedGame game, string problem)> finished = new();
        [RuntimeInitializeOnLoadMethod] static void WaitBeforeQuitting() { Application.quitting -= Finish; Application.quitting += Finish; }
        /// <summary>Waits until the last file is on the disk.</summary>
        public static void Finish() => writing.Wait();
        /// <summary>Packs and writes in the background. The result comes with Finished.</summary>
        public static void Write(SavedGame game, byte[] match)
        {
            Finish(); game.Name = Clean(game.Name); game.Ticks = DateTime.UtcNow.Ticks; game.Path = PathOf(game.Name);
            writing = Task.Run(() => { string problem = null; try { Store(game, match); } catch (Exception e) { problem = e.Message; } lock (finished) finished.Enqueue((game, problem)); });
        }
        /// <summary>One file that has been written since the last call, or what went wrong.</summary>
        public static bool Finished(out SavedGame game, out string problem) { lock (finished) { bool any = finished.Count > 0; (game, problem) = any ? finished.Dequeue() : default; return any; } }

        static void Store(SavedGame game, byte[] match)
        {
            var head = new SaveWriter(); head.Put(game); var front = head.ToArray(); using var packed = new MemoryStream(); using (var zip = new GZipStream(packed, System.IO.Compression.CompressionLevel.Optimal, true)) zip.Write(match, 0, match.Length); var body = packed.ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(game.Path)); string draft = game.Path + ".new"; using (var file = new FileStream(draft, FileMode.Create, FileAccess.Write)) { using var w = new BinaryWriter(file); w.Write(Mark); w.Write(Version); w.Write(front.Length); w.Write(front); w.Write(match.Length); w.Write(body.Length); w.Write(Checksum(body)); w.Write(body); w.Flush(); file.Flush(true); }
            if (File.Exists(game.Path)) File.Replace(draft, game.Path, null); else File.Move(draft, game.Path);
        }
        static ulong Checksum(byte[] data) { ulong h = 14695981039346656037; foreach (byte b in data) h = unchecked((h ^ b) * 1099511628211); return h; }

        // ---------- reading ----------
        /// <summary>All saved games, the newest first. Damaged files are listed too, with their problem.</summary>
        public static List<SavedGame> All()
        {
            Finish(); if (!Directory.Exists(Folder)) return new(); return Directory.GetFiles(Folder, "*" + Ending).Select(Look).OrderByDescending(s => s.Ticks).ToList();
        }
        static SavedGame Look(string path)
        {
            try { using var r = new BinaryReader(File.OpenRead(path)); return Head(r, path); }
            catch (Exception e) { return new SavedGame { Path = path, Name = Path.GetFileNameWithoutExtension(path), Ticks = File.GetLastWriteTimeUtc(path).Ticks, Problem = e is NotSupportedException ? e.Message : "This file is damaged." }; }
        }
        static SavedGame Head(BinaryReader r, string path)
        {
            if (!r.ReadBytes(Mark.Length).SequenceEqual(Mark)) throw new InvalidDataException("not a saved game"); int version = r.ReadInt32(); if (version > Version) throw new NotSupportedException("This game was saved by a newer version."); if (version < Version) throw new NotSupportedException("Saved before buildings stood on squares. Only the older version of the game can load it.");
            var game = new SaveReader(r.ReadBytes(r.ReadInt32()), null).Get<SavedGame>(); game.Path = path; return game;
        }

        /// <summary>The match inside of a file, checked. False with a reason when it cannot be used.</summary>
        public static bool Read(SavedGame game, out byte[] match, out string problem)
        {
            Finish(); match = null; problem = null; try
            {
                using var r = new BinaryReader(File.OpenRead(game.Path)); Head(r, game.Path); var whole = new byte[r.ReadInt32()]; int length = r.ReadInt32(); ulong sum = r.ReadUInt64(); var body = r.ReadBytes(length); if (body.Length != length || Checksum(body) != sum) throw new InvalidDataException("wrong checksum");
                using var zip = new GZipStream(new MemoryStream(body), CompressionMode.Decompress); int at = 0; while (at < whole.Length) { int n = zip.Read(whole, at, whole.Length - at); if (n <= 0) throw new InvalidDataException("too short"); at += n; } match = whole; return true;
            }
            catch (Exception e) { problem = e is NotSupportedException ? e.Message : e is FileNotFoundException or DirectoryNotFoundException ? "This file is gone." : e is UnauthorizedAccessException ? "This file may not be read." : "This file is damaged."; return false; }
        }
        public static bool Delete(SavedGame game) { Finish(); try { File.Delete(game.Path); return true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } }
    }
}
