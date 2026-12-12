using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HillRacing.Editor
{
    public static class BuildAutomation
    {
        private static readonly string[] ProductionScenes =
        {
            "Assets/_Game/Scenes/Bootstrap.unity",
            "Assets/_Game/Scenes/MainMenu.unity",
            "Assets/_Game/Scenes/Gameplay.unity"
        };

        [MenuItem("Tools/Hill Racing/Build/Windows Development Build")]
        public static void BuildWindowsDevelopment()
        {
            ExecuteBuild(
                BuildTargetGroup.Standalone,
                BuildTarget.StandaloneWindows64,
                "Builds/Windows/HillClimbRace.exe",
                BuildOptions.Development,
                buildAppBundle: false);
        }

        [MenuItem("Tools/Hill Racing/Build/Android Development APK")]
        public static void BuildAndroidDevelopmentApk()
        {
            ExecuteBuild(
                BuildTargetGroup.Android,
                BuildTarget.Android,
                "Builds/Android/Development/HillClimbRace-dev.apk",
                BuildOptions.Development,
                buildAppBundle: false);
        }

        [MenuItem("Tools/Hill Racing/Build/Android Release AAB")]
        public static void BuildAndroidReleaseAab()
        {
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName))
            {
                Debug.LogWarning("[HillRacing] Release keystore is not configured in PlayerSettings.Android. Building unsigned release bundle for inspection only — configure your private keystore before Play Store upload.");
            }

            ExecuteBuild(
                BuildTargetGroup.Android,
                BuildTarget.Android,
                "Builds/Android/Release/HillClimbRace-release.aab",
                BuildOptions.None,
                buildAppBundle: true);
        }

        private static void ExecuteBuild(
            BuildTargetGroup targetGroup,
            BuildTarget target,
            string outputPath,
            BuildOptions options,
            bool buildAppBundle)
        {
            if (!BuildPipeline.IsBuildTargetSupported(targetGroup, target))
            {
                string msg = $"Build target '{target}' is NOT installed in this Unity Editor. Install the platform playback engine module via Unity Hub before building.";
                Debug.LogError($"[HillRacing] {msg}");
                WriteBuildReport(target.ToString(), outputPath, "BLOCKED", 0L, msg);
                return;
            }

            string outDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            if (target == BuildTarget.Android)
            {
                EditorUserBuildSettings.buildAppBundle = buildAppBundle;
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            }

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = ProductionScenes,
                locationPathName = outputPath,
                target = target,
                targetGroup = targetGroup,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;
            long artifactBytes = File.Exists(outputPath) ? new FileInfo(outputPath).Length : (long)summary.totalSize;

            WriteBuildReport(
                target.ToString(),
                outputPath,
                summary.result.ToString(),
                artifactBytes,
                $"Errors={summary.totalErrors}, Warnings={summary.totalWarnings}, Duration={summary.totalTime.TotalSeconds:0.0}s");

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[HillRacing] Build SUCCEEDED: '{outputPath}' ({artifactBytes} bytes).");
            }
            else
            {
                Debug.LogError($"[HillRacing] Build {summary.result} for '{outputPath}' (Errors={summary.totalErrors}).");
            }
        }

        private static void WriteBuildReport(string targetName, string artifactPath, string status, long bytes, string details)
        {
            string reportDir = "Builds/BuildReports";
            if (!Directory.Exists(reportDir))
            {
                Directory.CreateDirectory(reportDir);
            }

            string stamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            string path = Path.Combine(reportDir, $"BuildReport_{targetName}_{stamp}.md");
            string content =
                $"# Build Report — {targetName}\n\n" +
                $"- **Timestamp (UTC):** {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}\n" +
                $"- **Unity Version:** {Application.unityVersion}\n" +
                $"- **Result:** {status}\n" +
                $"- **Artifact Path:** `{artifactPath}`\n" +
                $"- **Artifact Exists:** {File.Exists(artifactPath)}\n" +
                $"- **Size (bytes):** {bytes}\n" +
                $"- **Details:** {details}\n";

            File.WriteAllText(path, content);
        }
    }
}
