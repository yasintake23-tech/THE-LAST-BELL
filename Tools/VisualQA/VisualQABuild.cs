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
                // Honor GameCI's actual output path, including platform directory and build name.
                string output=null;
                var args=Environment.GetCommandLineArgs();
                for(int i=0;i<args.Length-1;i++)
                    if(args[i]=="-customBuildPath") { output=args[i+1]; break; }
                if(string.IsNullOrWhiteSpace(output)) output="build/StandaloneLinux64/VisualQA.x86_64";
                else if(!output.EndsWith(".x86_64",StringComparison.OrdinalIgnoreCase))
                    output=Directory.Exists(output) || output.EndsWith("/") ? Path.Combine(output,"VisualQA.x86_64") : output+".x86_64";
                output=Path.GetFullPath(output);
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                Debug.Log("Visual QA executable path: "+output);
                var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=new[]{scene.path}, locationPathName=output,
                    target=BuildTarget.StandaloneLinux64, targetGroup=BuildTargetGroup.Standalone,
                    options=BuildOptions.Development
                });
                if (result.summary.result==BuildResult.Succeeded && File.Exists(output) &&
                    Directory.Exists(Path.Combine(Path.GetDirectoryName(output),Path.GetFileNameWithoutExtension(output)+"_Data")))
                {
                    File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),".tlb-qa-build-ok"),Path.GetFileName(output));
                    code=0;
                }
                Debug.Log("Visual QA build: "+result.summary.result);
            }
            catch(Exception ex) { Debug.LogException(ex); }
            EditorApplication.Exit(code);
        }
    }
}
