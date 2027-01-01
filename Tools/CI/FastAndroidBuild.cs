// CI-only entry point. Copied into Assets/Editor after the repository integrity check.
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;
using TheLastBell.Cinematics;

namespace TheLastBell.Editor
{
    public static class FastAndroidBuild
    {
        private static string Arg(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return "";
        }

        private static void ApplyGameCiVersionAndSigning()
        {
            // Keep the normal GameCI APK version and signing inputs in the custom entry point.
            // Never print keystore secrets or substitute a debug signature for configured credentials.
            string version = Arg("-buildVersion");
            if (!string.IsNullOrEmpty(version) && version != "none") PlayerSettings.bundleVersion = version;
            string versionCode = Arg("-androidVersionCode");
            if (!string.IsNullOrEmpty(versionCode) && versionCode != "0")
            {
                if (!int.TryParse(versionCode, out int code) || code < 1)
                    throw new InvalidOperationException("Invalid Android version code");
                PlayerSettings.Android.bundleVersionCode = code;
            }
            string key = Arg("-androidKeystoreName");
            string password = Arg("-androidKeystorePass");
            string alias = Arg("-androidKeyaliasName");
            string aliasPassword = Arg("-androidKeyaliasPass");
            if (!string.IsNullOrEmpty(key))
            {
                if (!File.Exists(Path.GetFullPath(key)) || string.IsNullOrEmpty(password) ||
                    string.IsNullOrEmpty(alias) || string.IsNullOrEmpty(aliasPassword))
                    throw new InvalidOperationException("Configured Android signing inputs are incomplete");
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(key);
                PlayerSettings.Android.keystorePass = password;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = aliasPassword;
            }
            else if (!string.IsNullOrEmpty(password) || !string.IsNullOrEmpty(alias) || !string.IsNullOrEmpty(aliasPassword))
                throw new InvalidOperationException("Android signing inputs supplied without a keystore");
        }

        private static void Phase(string phase)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/ci-fast-phase.txt", phase);
            Debug.Log("TLB FAST PHASE: " + phase);
        }

        public static void Run()
        {
            int exit = 1;
            var report = new StringBuilder();
            try
            {
                Phase("Entry point");
                string token = Arg("-tlbFastToken");
                if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(Arg("-customBuildPath")))
                    throw new InvalidOperationException("Missing CI build path or current-run token");
                // Identical production scene generation and Android settings to the release flow.
                Phase("Android settings");
                AndroidBuildHelper.ConfigureAndroidSettings();
                string setupKey=File.ReadAllText(".tlb-fast-inputs/setup.key").Trim();
                if(string.IsNullOrEmpty(setupKey))throw new InvalidOperationException("Missing setup checkpoint key");
                bool reused=File.Exists(".tlb-fast-inputs/setup-restored") &&
                    File.ReadAllText(".tlb-fast-inputs/setup-restored").Trim()==setupKey;
                if(reused){
                    Phase("Mobile/animation/chapter checkpoint hit");
                }else{
                    Phase("Mobile setup");
                    MobileSetupHelper.ApplyMobileFixes();
                    Phase("Character animation setup");
                    ProtagonistAnimationSetup.SetupAll();
                    Phase("Chapter environment generation");
                    Chapter1EnvironmentBuilder.SetupChapter1();
                }
                EditorSceneManager.SaveOpenScenes();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                File.WriteAllText("Logs/ci-fast-setup-complete.txt",token+"|"+setupKey);
                // Chapter authoring can retain several gigabytes of imported
                // texture/mesh objects. Release editor-only unused objects before
                // opening imports, without changing the shipped assets or settings.
                AssetDatabase.SaveAssets();
                EditorUtility.UnloadUnusedAssetsImmediate(true);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                Phase("Realtime opening generation");
                RealtimeOpeningBuilder.EnsureGenerated();
                Phase("Save and refresh");
                EditorSceneManager.SaveOpenScenes();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                Phase("Project validation");
                bool valid = AndroidBuildHelper.ValidateProject(false, out string basic);
                report.AppendLine(basic);
                if (!valid) throw new InvalidOperationException("Fast APK integrity validation failed");
                // Structural opening checks (geometry, motion, materials and windshield) must still pass.
                // EnsureGenerated already validates both opening shots, including cache hits.
                Phase("Shader and scene checks");
                string shaderReport = OpeningGrade.ShaderReport();
                if (!string.IsNullOrEmpty(shaderReport)) throw new InvalidOperationException(shaderReport);
                foreach (string scenePath in AndroidBuildHelper.BUILD_SCENES)
                {
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    int missing = 0;
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                            missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                    if (missing != 0) throw new InvalidOperationException("Missing scene scripts: " + scenePath);
                    if (scenePath.EndsWith("OpeningCinematic.unity", StringComparison.Ordinal))
                    {
                        if (!UnityEngine.Object.FindAnyObjectByType<OpeningCinematicManager>(FindObjectsInactive.Include)
                            || !UnityEngine.Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include))
                            throw new InvalidOperationException("Opening camera or manager missing");
                        var legacy = UnityEngine.Object.FindAnyObjectByType<VideoPlayer>(FindObjectsInactive.Include);
                        if (legacy && (legacy.clip != null || legacy.playOnAwake))
                            throw new InvalidOperationException("Legacy opening video is active");
                    }
                    report.AppendLine("Scene structural checks passed: " + scenePath);
                }
                report.AppendLine("Fast Build: visual captures and full VerificationSuite reserved for Release Build.");
                AndroidBuildHelper.WriteReportFile("Logs/ci-validation-report.txt", report.ToString());
                Phase("Version and signing");
                ApplyGameCiVersionAndSigning();
                // Keep public Gradle dependency/transform cache under Library,
                // which is persisted by CI; never cache APK/signing credentials.
                string gradleHome=Path.GetFullPath("Library/TLBFastGradle");
                Directory.CreateDirectory(gradleHome);
                Environment.SetEnvironmentVariable("GRADLE_USER_HOME",gradleHome);
                Phase("BuildPlayer");
                if (!AndroidBuildHelper.BuildAndroidAPK(false))
                    throw new InvalidOperationException("Android BuildPlayer failed");
                string apk=Path.GetFullPath(Arg("-customBuildPath"));
                if(!apk.EndsWith(".apk",StringComparison.OrdinalIgnoreCase))
                    apk=Path.Combine(apk,"TheLastBell.apk");
                var file=new FileInfo(apk);
                if(!file.Exists||file.Length<=0)
                    throw new InvalidOperationException("BuildPlayer reported success but APK file is missing");
                // GameCI can fail during post-build/license cleanup after Unity
                // successfully builds. Keep an independent workspace copy before
                // that wrapper runs, and only then attest this exact invocation.
                Directory.CreateDirectory("CIOutput");
                File.Copy(apk,"CIOutput/TheLastBell.apk",true);
                if(new FileInfo("CIOutput/TheLastBell.apk").Length!=file.Length)
                    throw new InvalidOperationException("Independent APK staging size mismatch");
                File.WriteAllText("Logs/ci-fast-success.txt", token);
                Phase("APK complete");
                exit = 0;
            }
            catch (Exception e)
            {
                report.AppendLine("FAST BUILD FAILED: " + e);
                Debug.LogException(e);
                AndroidBuildHelper.WriteReportFile("Logs/ci-validation-report.txt", report.ToString());
            }
            finally { EditorApplication.Exit(exit); }
        }
    }
}
