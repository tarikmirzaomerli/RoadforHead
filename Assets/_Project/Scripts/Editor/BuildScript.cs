using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RoadforHead.Editor
{
    public static class BuildScript
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainScene.unity";
        private const string OutputDir = "Builds/Windows";
        private const string OutputExe = "Builds/Windows/RoadforHead.exe";

        [MenuItem("RoadforHead/Build Windows (.exe)")]
        public static void BuildWindows()
        {
            string fullDir = Path.GetFullPath(OutputDir);
            Directory.CreateDirectory(fullDir);

            string[] scenes = { MainScenePath };
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[BuildScript] Starting Windows 64-bit build -> {Path.GetFullPath(OutputExe)}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildScript] BUILD SUCCEEDED! Output: {summary.outputPath} | Size: {summary.totalSize / (1024f * 1024f):F2} MB | Time: {summary.totalTime.TotalSeconds:F1}s");
            }
            else
            {
                Debug.LogError($"[BuildScript] BUILD FAILED: {summary.result} (Errors: {summary.totalErrors}, Warnings: {summary.totalWarnings})");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }
    }
}
