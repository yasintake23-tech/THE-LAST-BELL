using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static class MenuQABuild
    {
        public static void BuildLinux()
        {
            int code = 1;
            try
            {
                var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
                new GameObject("Menu_QA_Only").AddComponent<TheLastBell.QA.MenuQARunner>();
                EditorSceneManager.SaveScene(scene);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore});
                PlayerSettings.runInBackground = true;
                string output = Path.GetFullPath("menu-qa-build/MenuQA.x86_64");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[]{scene.path}, locationPathName = output, target = BuildTarget.StandaloneLinux64,
                    targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.Development
                });
                if (result.summary.result == BuildResult.Succeeded && File.Exists(output))
                {
                    File.WriteAllText("menu-qa-build/build-ok", "Unity build succeeded");
                    code = 0;
                }
            }
            catch (Exception ex) { Debug.LogException(ex); }
            EditorApplication.Exit(code);
        }
    }
}
