using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HearthAndDominion.Editor
{
    public static class GameBuild
    {
        [MenuItem("Hearth and Dominion/Build for Linux")]
        public static void Linux()
        {
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/Linux/HearthAndDominion.x86_64", BuildTarget.StandaloneLinux64, BuildOptions.None); if (report.summary.result == BuildResult.Succeeded) OtherStart("Builds/Linux/start-with-opengl.sh");
            Debug.Log($"BUILD {report.summary.result}, {report.summary.totalSize / 1000000} MB, {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>The game takes Vulkan, and OpenGL by itself where Vulkan is missing (Player Settings). This file is for a computer that has Vulkan but makes trouble with it.</summary>
        static void OtherStart(string file)
        {
            File.WriteAllText(file, "#!/bin/sh\n# Starts the game with OpenGL instead of Vulkan. Use it if something looks wrong or the game does not start.\ncd \"$(dirname \"$0\")\" && exec ./HearthAndDominion.x86_64 -force-glcore \"$@\"\n");
            using var chmod = System.Diagnostics.Process.Start("chmod", "+x " + file); chmod.WaitForExit();
        }
    }
}
