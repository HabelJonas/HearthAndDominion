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
            var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/Linux/HearthAndDominion.x86_64", BuildTarget.StandaloneLinux64, BuildOptions.None);
            Debug.Log($"BUILD {report.summary.result}, {report.summary.totalSize / 1000000} MB, {report.summary.totalErrors} errors");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
