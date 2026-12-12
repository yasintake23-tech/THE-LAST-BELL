using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastBell.Editor
{
    public static class VisualQABuild
    {
        public static void BuildLinux()
        {
            int code=1;
            try
            {
                // Same authoring pipeline as Android, but never call its APK build/configuration.
                MobileSetupHelper.ApplyMobileFixes();
                ProtagonistAnimationSetup.SetupAll();
                Chapter1EnvironmentBuilder.SetupChapter1();
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/AbandonedSchool.unity");
                new GameObject("Visual_QA_Only").AddComponent<TheLastBell.QA.VisualQARunner>();
                EditorSceneManager.SaveScene(scene);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64,false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,new[]{UnityEngine.Rendering.GraphicsDeviceType.OpenGLCore});
                PlayerSettings.defaultScreenWidth=1920;
                PlayerSettings.defaultScreenHeight=1080;
                PlayerSettings.runInBackground=true;
                Directory.CreateDirectory("build/VisualQA");
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=new[]{scene.path}, locationPathName="build/VisualQA/VisualQA.x86_64",
                    target=BuildTarget.StandaloneLinux64, targetGroup=BuildTargetGroup.Standalone,
                    options=BuildOptions.Development
                });
                code=result.summary.result==BuildResult.Succeeded?0:1;
                Debug.Log("Visual QA build: "+result.summary.result);
            }
            catch(Exception ex) { Debug.LogException(ex); }
            EditorApplication.Exit(code);
        }
    }
}
