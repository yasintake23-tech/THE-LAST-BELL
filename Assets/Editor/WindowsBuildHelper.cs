#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    /// <summary>Native StandaloneWindows64 build. Android settings are deliberately untouched.</summary>
    public static class WindowsBuildHelper
    {
        private const string ProductName = "THE LAST BELL";
        private const string OutputName = "THE LAST BELL.exe";
        private static readonly string[] Scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/OpeningCinematic.unity",
            "Assets/Scenes/AbandonedSchool.unity"
        };

        [MenuItem("The Last Bell/Windows PC/Build and Validate")]
        public static void BuildWindowsMenu() => BuildWindowsBatchInternal(false);

        public static void BuildWindowsBatch() => BuildWindowsBatchInternal(true);

        private static void BuildWindowsBatchInternal(bool batch)
        {
            bool success = false;
            try
            {
                ConfigureWindowsSettings();
                PrepareSharedScenes();
                bool valid = AndroidBuildHelper.ValidateProject(true, out string validation);
                bool suite = VerificationSuite.RunAll(out string suiteReport);
                AndroidBuildHelper.WriteReportFile("Logs/windows-validation-report.txt", validation + "\n" + suiteReport);
                if (!valid || !suite)
                {
                    Debug.LogError("[WindowsBuildHelper] Validation failed. The Windows build was not started.");
                    return;
                }

                string outputDir = GetArg("-windowsBuildPath");
                if (string.IsNullOrEmpty(outputDir)) outputDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Windows-x64");
                if (!Path.IsPathRooted(outputDir)) outputDir = Path.GetFullPath(outputDir);
                Directory.CreateDirectory(outputDir);
                string exePath = Path.Combine(outputDir, OutputName);
                if (File.Exists(exePath)) File.Delete(exePath);
                var options = new BuildPlayerOptions
                {
                    scenes = Scenes.Where(File.Exists).ToArray(),
                    locationPathName = exePath,
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    options = BuildOptions.None
                };
                Debug.Log("[WindowsBuildHelper] Building native StandaloneWindows64: " + exePath);
                BuildReport report = BuildPipeline.BuildPlayer(options);
                WriteBuildReport(report, exePath);
                success = report.summary.result == BuildResult.Succeeded && File.Exists(exePath) &&
                          Directory.Exists(Path.Combine(outputDir, "THE LAST BELL_Data")) &&
                          File.Exists(Path.Combine(outputDir, "UnityPlayer.dll"));
                if (!success) Debug.LogError("[WindowsBuildHelper] Windows player output is incomplete.");
                else Debug.Log("[WindowsBuildHelper] Windows player created: " + exePath);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                AndroidBuildHelper.WriteReportFile("Logs/windows-validation-report.txt", "Windows build failed:\n" + ex);
            }
            finally
            {
                if (batch) EditorApplication.Exit(success ? 0 : 1);
            }
        }

        private static void PrepareSharedScenes()
        {
            MobileSetupHelper.ApplyMobileFixes();
            ProtagonistAnimationSetup.SetupAll();
            Chapter1EnvironmentBuilder.SetupChapter1();
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void ConfigureWindowsSettings()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            var standalone = NamedBuildTarget.Standalone;
            PlayerSettings.productName = ProductName;
            PlayerSettings.companyName = "TheLastBellStudio";
            PlayerSettings.SetApplicationIdentifier(standalone, "com.thelastbell.game");
            // The Linux editor image used by CI ships Windows Mono support only; Windows IL2CPP needs a Windows runner.
            PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, true);
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = false;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.resizableWindow = true;
            QualitySettings.vSyncCount = 0;
            Debug.Log("[WindowsBuildHelper] Native Windows settings configured without changing Android settings.");
        }

        private static void WriteBuildReport(BuildReport report, string exePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== THE LAST BELL - Windows Build Report ===");
            sb.AppendLine("Result: " + report.summary.result);
            sb.AppendLine("Output Path: " + exePath);
            sb.AppendLine("Total Size: " + report.summary.totalSize + " bytes");
            sb.AppendLine("Total Time: " + report.summary.totalTime.TotalSeconds.ToString("F1") + "s");
            sb.AppendLine("Total Errors: " + report.summary.totalErrors);
            sb.AppendLine("Total Warnings: " + report.summary.totalWarnings);
            AndroidBuildHelper.WriteReportFile("Logs/windows-build-report.txt", sb.ToString());
        }

        private static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++) if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }
    }

    internal sealed class WindowsCIBuildProcessor : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 10;
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64) return;
            bool valid = AndroidBuildHelper.ValidateProject(false, out string text);
            AndroidBuildHelper.WriteReportFile("Logs/windows-prebuild-report.txt", text);
            if (!valid) throw new BuildFailedException("THE LAST BELL Windows pre-build validation failed.");
        }
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64) return;
            WindowsBuildHelper.ConfigureWindowsSettings();
            var sb = new StringBuilder();
            sb.AppendLine("=== THE LAST BELL - Windows Build Postprocess ===");
            sb.AppendLine("Result: " + report.summary.result);
            sb.AppendLine("Output Path: " + report.summary.outputPath);
            sb.AppendLine("Total Size: " + report.summary.totalSize + " bytes");
            AndroidBuildHelper.WriteReportFile("Logs/windows-build-report.txt", sb.ToString());
        }
    }
}
#endif
