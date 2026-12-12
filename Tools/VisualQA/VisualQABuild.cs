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
        static string Location(Transform node)
        {
            string path = "";
            while (node != null)
            {
                path = "/" + node.name + "[" + node.GetSiblingIndex() + "]" + path;
                node = node.parent;
            }
            return path;
        }

        static string Reference(UnityEngine.Object obj)
        {
            if (!obj) return "(none)";
            if (obj is Component c) return Location(c.transform) + ":" + c.GetType().Name;
            if (obj is GameObject go) return Location(go.transform);
            return AssetDatabase.GetAssetPath(obj) + "#" + obj.name;
        }

        // Snapshot the rebuilt scene, including inactive sectors, before injecting QA.
        static void Inventory(UnityEngine.SceneManagement.Scene scene)
        {
            Directory.CreateDirectory("qa-output");
            using var file = new StreamWriter("qa-output/bindings.tsv");
            file.WriteLine("path\tkind\tdetail");
            void Row(string path, string kind, string value) =>
                file.WriteLine($"{path}\t{kind}\t{value}".Replace('\n',' ').Replace('\r',' '));
            var library = AssetDatabase.LoadAssetAtPath<TheLastBell.Player.AnimationLibraryRegistry>(
                ProtagonistAnimationSetup.REGISTRY_PATH);
            if (!library) Row(scene.path,"missing","AnimationLibraryRegistry");
            else foreach (var entry in library.Entries)
                Row("Registry",entry.id,$"{entry.targetLayer} {entry.approvalStatus} {Reference(entry.clip)}");

            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string path = Location(t);
                foreach (var component in t.GetComponents<Component>())
                {
                    if (!component) { Row(path,"missing","script"); continue; }
                    if (component is Animator animator)
                    {
                        Row(path,"Animator",$"{Reference(animator.runtimeAnimatorController)} avatar={Reference(animator.avatar)} rootMotion={animator.applyRootMotion}");
                        if (animator.runtimeAnimatorController is UnityEditor.Animations.AnimatorController controller)
                        {
                            foreach (var layer in controller.layers)
                                Row(path,"layer",$"{layer.name} IK={layer.iKPass} weight={layer.defaultWeight} mask={Reference(layer.avatarMask)}");
                            foreach (var clip in controller.animationClips)
                                if (clip) Row(path,"clip",$"{Reference(clip)} seconds={clip.length} events={clip.events.Length}");
                        }
                    }
                    if (component is Renderer renderer)
                    {
                        Mesh mesh = null;
                        if (renderer is SkinnedMeshRenderer skin) mesh = skin.sharedMesh;
                        else if (renderer is MeshRenderer && t.TryGetComponent<MeshFilter>(out var filter) && filter)
                            mesh = filter.sharedMesh;
                        // TextMesh, lines and particles can render without a MeshFilter.
                        // Keep them in the inventory without querying a missing component.
                        Row(path,renderer.GetType().Name,$"{Reference(mesh)} bounds={renderer.bounds} active={t.gameObject.activeInHierarchy}");
                        foreach (var mat in renderer.sharedMaterials)
                            Row(path,"material",mat ? Reference(mat)+" "+Reference(mat.shader) : "(none)");
                    }
                    if (component is Light light)
                        Row(path,"Light",$"{light.type} enabled={light.enabled} intensity={light.intensity} range={light.range} shadows={light.shadows} position={t.position}");
                    if (component is AudioSource audio)
                        Row(path,"AudioSource",$"{Reference(audio.clip)} mixer={Reference(audio.outputAudioMixerGroup)} spatial={audio.spatialBlend}");
                    if (component is not MonoBehaviour script || !(script.GetType().Namespace ?? "").StartsWith("TheLastBell",StringComparison.Ordinal)) continue;
                    string type = script.GetType().Name;
                    Row(path,type,Reference(MonoScript.FromMonoBehaviour(script)));
                    using var fields = new SerializedObject(script);
                    var field = fields.GetIterator();
                    while (field.Next(true))
                    {
                        if (field.propertyType != SerializedPropertyType.ObjectReference || field.propertyPath == "m_Script") continue;
                        var target = field.objectReferenceValue;
                        if (target || !field.objectReferenceEntityIdValue.Equals(default(EntityId)))
                            Row(path,type+"."+field.propertyPath,target ? Reference(target) : "BROKEN");
                    }
                }
            }
        }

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
                Inventory(scene);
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
                // Path.GetFileNameWithoutExtension("VisualQA.x86_64") is "VisualQA.x86", so the
                // player data folder has to be derived from the known Linux suffix instead.
                string folder=Path.GetDirectoryName(output);
                string leaf=Path.GetFileName(output);
                const string linuxSuffix=".x86_64";
                if (leaf.EndsWith(linuxSuffix,StringComparison.OrdinalIgnoreCase))
                    leaf=leaf.Substring(0,leaf.Length-linuxSuffix.Length);
                string data=Path.Combine(folder,leaf+"_Data");
                bool complete=result.summary.result==BuildResult.Succeeded && File.Exists(output) && Directory.Exists(data);
                Debug.Log($"Visual QA build: {result.summary.result}; executable={File.Exists(output)}; data={data} present={Directory.Exists(data)}");
                if (complete)
                {
                    File.WriteAllText(Path.Combine(folder,".tlb-qa-build-ok"),Path.GetFileName(output));
                    code=0;
                }
                else Debug.LogError("Visual QA build did not produce a complete player; no certification marker written.");
            }
            catch(Exception ex) { Debug.LogException(ex); }
            EditorApplication.Exit(code);
        }
    }
}
