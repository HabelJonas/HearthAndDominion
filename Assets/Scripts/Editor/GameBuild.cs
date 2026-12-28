using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HearthAndDominion.Editor
{
    /// <summary>Builds the game for both systems on this computer. Tools/release.sh uses it for the downloads on GitHub.</summary>
    public static class GameBuild
    {
        [MenuItem("Hearth and Dominion/Build for Linux")]
        public static void Linux() { if (Build(BuildTarget.StandaloneLinux64, "Builds/Linux/HearthAndDominion.x86_64")) OtherStart("Builds/Linux/start-with-opengl.sh"); }

        [MenuItem("Hearth and Dominion/Build for Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/HearthAndDominion.exe");

        static bool Build(BuildTarget target, string file)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target)) { Debug.LogError($"BUILD Failed, this editor has no module for {target}"); if (Application.isBatchMode) EditorApplication.Exit(1); return false; }
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, file, target, BuildOptions.None); bool good = report.summary.result == BuildResult.Succeeded; string data = Path.ChangeExtension(file, null) + "_Data/"; if (good) { File.WriteAllText(data + Session.StampFile, Stamp()); ForgetPlace(data + "Managed"); }
            Debug.Log($"BUILD {report.summary.result}, {target}, {report.summary.totalSize / 1000000} MB, {report.summary.totalErrors} errors"); if (Application.isBatchMode && !good) EditorApplication.Exit(1); return good;
        }

        /// <summary>The compiler writes into every library where the project lies on this computer, and with that the name of whoever built it. Only the name of the file stays.</summary>
        static void ForgetPlace(string libraries)
        {
            var here = System.Text.Encoding.UTF8.GetBytes(Directory.GetCurrentDirectory()); foreach (var library in Directory.GetFiles(libraries, "*.dll"))
            {
                var all = File.ReadAllBytes(library); bool changed = false; for (int at = all.AsSpan().IndexOf(here); at >= 0; at = all.AsSpan().IndexOf(here))
                {
                    int end = Array.IndexOf(all, (byte)0, at), name = Array.LastIndexOf(all, (byte)'/', end - 1, end - at) + 1; if (name <= at) break; int length = end - name;
                    Array.Copy(all, name, all, at, length); Array.Clear(all, at + length, end - at - length); changed = true;
                }
                if (changed) File.WriteAllBytes(library, all);
            }
        }

        /// <summary>The same for every build from the same files, whatever the system, so that a player on Windows and one on Linux can tell that their games fit together.</summary>
        internal static string Stamp()
        {
            using var sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); void Add(string file) { sum.AppendData(System.Text.Encoding.UTF8.GetBytes(file)); sum.AppendData(File.ReadAllBytes(file)); }
            foreach (var file in new[] { "Assets/Art", "Assets/Resources", "Assets/Scenes", "Assets/Scripts/Runtime" }.Where(Directory.Exists).SelectMany(d => Directory.GetFiles(d, "*", SearchOption.AllDirectories)).Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal)) Add(file);
            Add("ProjectSettings/ProjectVersion.txt"); return string.Concat(sum.GetHashAndReset().Take(16).Select(b => b.ToString("x2")));
        }

        /// <summary>The game takes Vulkan, and OpenGL by itself where Vulkan is missing (Player Settings). This file is for a computer that has Vulkan but makes trouble with it.</summary>
        static void OtherStart(string file)
        {
            File.WriteAllText(file, "#!/bin/sh\n# Starts the game with OpenGL instead of Vulkan. Use it if something looks wrong or the game does not start.\ncd \"$(dirname \"$0\")\" && exec ./HearthAndDominion.x86_64 -force-glcore \"$@\"\n");
            using var chmod = System.Diagnostics.Process.Start("chmod", "+x " + file); chmod.WaitForExit();
        }
    }
}
