using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Audio;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using TheLastBell.Player;
using TheLastBell.Interaction;
using TheLastBell.Gameplay;
using TheLastBell.Cinematics;

namespace TheLastBell.Editor
{
    /// <summary>
    /// THE LAST BELL - Bölüm I: Varış (Chapter I — The Arrival) Üretim Kurucusu.
    /// Mevcut bina yerleşimini, karakter kontrolcüsünü, 52 kliplik animasyon mimarisini ve mobil HUD'ı
    /// %100 koruyarak AbandonedSchool.unity sahnesini gerçekçi bir psikolojik korku deneyimine dönüştürür:
    /// - Mobil ASTC doku sıkıştırma & NormalMap doğrulaması
    /// - 26 doğrulanmış CC0 (Poly Haven + ambientCG) ve 7 özgün Blender 4.0.2 3B varlığının PBR materyal kurulumu
    /// - Alacakaranlık (Blue Hour) winter_evening 2K HDRI gökyüzü, sis, ReflectionProbe ve LightProbeGroup
    /// - Avlu arabası (GraphiteSedan), yabani otlar, 3B kabartma "HARPUT / ENGLISH COURSE" tabelası ve detaylı çift kanatlı giriş kapısı
    /// - Derslikler, koridor, öğretmenler/personel odası (elektrik panosu -> fiziksel Feştek düşüşü -> Feştek yuvası -> sağ taraftaki CRT televizyon)
    /// - 7 yeni Bölüm I karakter etkileşim animasyonu (.anim, Humanoid uyumlu) ve 15 uzamsal 3B ses klibi
    /// </summary>
    public static partial class Chapter1EnvironmentBuilder
    {
        public const string MAT_DIR = "Assets/Environment/Materials";
        public const string CH1_ANIM_DIR = "Assets/Animations/Chapter1";
        public const string SCENE_PATH = "Assets/Scenes/AbandonedSchool.unity";
        public const string CHAPTER1_ROOT_NAME = "--- CHAPTER 1 PRODUCTION ---";

        [MenuItem("The Last Bell/Bölüm 1/Chapter I - The Arrival Kurulumunu Uygula", false, 30)]
        public static void SetupChapter1Menu()
        {
            SetupChapter1();
            EditorUtility.DisplayDialog("Chapter I — The Arrival Hazır",
                "Çevre, PBR materyaller, 3B HARPUT ENGLISH COURSE tabelası, Feştek bulmaca zinciri, CRT televizyon, uzamsal sesler ve yeni animasyonlar kuruldu.",
                "Tamam");
        }

        private const string MixerPath = "Assets/Audio/Chapter1/Chapter1.mixer";
        private static AudioMixer chapterMixer;

        public static void SetupChapter1()
        {
            Debug.Log("[Chapter1EnvironmentBuilder] Chapter I — The Arrival kurulumu başlatılıyor...");

            Directory.CreateDirectory(MAT_DIR);
            Directory.CreateDirectory(CH1_ANIM_DIR);

            // 1. Doku, HDRI, Ses ve Model Importer Ayarları (Mobil ASTC + NormalMap + Cubemap)
            // Queue dirty importer updates together instead of refreshing the whole asset database for each file.
            AssetDatabase.StartAssetEditing();
            try { ConfigureEnvironmentAssetImporters(); }
            finally { AssetDatabase.StopAssetEditing(); }
            chapterMixer = EnsureChapterMixer();

            // 2. Bölüm I Yeni Karakter Etkileşim Animasyonlarını (.anim) Üret ve Kayıt Defterine Ekle
            CreateAndRegisterChapter1Animations();

            // 3. PBR Materyal Kütüphanesini Oluştur / Güncelle
            Dictionary<string, Material> mats = BuildMaterialLibrary();

            // 4. AbandonedSchool.unity Sahnesini Yıkımsız (In-Place) Güncelle
            UpgradeAbandonedSchoolScene(mats);

            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter1EnvironmentBuilder] Chapter I — The Arrival kurulumu başarıyla tamamlandı.");
        }

        #region 1. Importer Optimization (Mobile ASTC, NormalMaps, Skybox Cubemap, 3D Audio)
        private static void ConfigureEnvironmentAssetImporters()
        {
            string[] searchRoots = { "Assets/Environment", "Assets/Audio/Chapter1", "Assets/Audio/Chapter2" };
            string[] guids = AssetDatabase.FindAssets("", searchRoots);

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || Directory.Exists(path)) continue;

                // The smoke mask keeps its RGBA import settings in its asset metadata.
                if (path == ElevatorGasTexturePath) continue;
                string low = path.ToLowerInvariant();

                if (low.EndsWith(".hdr"))
                {
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti != null)
                    {
                        bool dirty = false;
                        if (ti.textureShape != TextureImporterShape.TextureCube) { ti.textureShape = TextureImporterShape.TextureCube; dirty = true; }
                        if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; dirty = true; }
                        var androidSettings = ti.GetPlatformTextureSettings("Android");
                        if (!androidSettings.overridden || androidSettings.format != TextureImporterFormat.ASTC_6x6)
                        {
                            androidSettings.overridden = true;
                            androidSettings.maxTextureSize = 2048;
                            androidSettings.format = TextureImporterFormat.ASTC_6x6;
                            ti.SetPlatformTextureSettings(androidSettings);
                            dirty = true;
                        }
                        if (dirty) ti.SaveAndReimport();
                    }
                }
                else if (low.EndsWith(".jpg") || low.EndsWith(".png"))
                {
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti != null)
                    {
                        bool isNormal = low.Contains("_nor_gl") || low.Contains("normalgl") || low.Contains("_normal");
                        bool isLinearMask = low.Contains("_metalsmooth") || low.Contains("_ao") || low.Contains("ambientocclusion") || low.Contains("_arm_") || low.Contains("roughness") || low.Contains("metalness") || low.Contains("metallicsmoothness") || (low.Contains("/metro/surfaces/") && low.EndsWith("/height.jpg"));
                        bool isHero2K = low.Contains("plaster007") || low.Contains("television_02") || low.Contains("festek_albedo") || low.Contains("harputsign") || low.Contains("mascot_") || low.Contains("/metro/metrocab/") || low.Contains("/metro/metromiddle/");

                        bool dirty = false;
                        var expectedType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                        if (ti.textureType != expectedType) { ti.textureType = expectedType; dirty = true; }
                        if (ti.textureShape != TextureImporterShape.Texture2D) { ti.textureShape = TextureImporterShape.Texture2D; dirty = true; }
                        if (ti.vtOnly) { ti.vtOnly = false; dirty = true; }
                        if (!isNormal && ti.sRGBTexture == isLinearMask) { ti.sRGBTexture = !isLinearMask; dirty = true; }

                        int targetMax = isHero2K ? 2048 : 1024;
                        if (ti.maxTextureSize != targetMax) { ti.maxTextureSize = targetMax; dirty = true; }

                        var android = ti.GetPlatformTextureSettings("Android");
                        var targetFmt = (isHero2K || isNormal) ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8;
                        if (!android.overridden || android.format != targetFmt || android.maxTextureSize != targetMax)
                        {
                            android.overridden = true;
                            android.maxTextureSize = targetMax;
                            android.format = targetFmt;
                            ti.SetPlatformTextureSettings(android);
                            dirty = true;
                        }
                        if (dirty) ti.SaveAndReimport();
                    }
                }
                else if (low.EndsWith(".fbx"))
                {
                    var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (mi != null)
                    {
                        bool dirty = false;
                        var rig = path == MascotAssets + "Tifas_Mascot.fbx"
                            ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
                        if (mi.animationType != rig || mi.importAnimation)
                        {
                            mi.animationType = rig;
                            mi.importAnimation = false;
                            dirty = true;
                        }
                        if (mi.meshCompression != (path == MascotAssets + "Tifas_Mascot.fbx" ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Low))
                        {
                            mi.meshCompression = path == MascotAssets + "Tifas_Mascot.fbx" ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Low;
                            dirty = true;
                        }
                        if (dirty) mi.SaveAndReimport();
                    }
                }
                else if (low.EndsWith(".wav") || (low.StartsWith("assets/audio/chapter2/atmosphere/") && low.EndsWith(".ogg")))
                {
                    var ai = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (ai != null)
                    {
                        bool dirty = false;
                        if (!ai.forceToMono) { ai.forceToMono = true; dirty = true; }
                        var def = ai.defaultSampleSettings;
                        bool isAmbLoop = low.EndsWith(".ogg") || low.Contains("amb_") || low.Contains("loop") || low.Contains("drag_textile_concrete");
                        var expectedLoad = isAmbLoop ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                        if (def.loadType != expectedLoad || def.compressionFormat != AudioCompressionFormat.Vorbis)
                        {
                            def.loadType = expectedLoad;
                            def.compressionFormat = AudioCompressionFormat.Vorbis;
                            def.quality = 0.7f;
                            ai.defaultSampleSettings = def;
                            dirty = true;
                        }
                        if (dirty) ai.SaveAndReimport();
                    }
                }
            }
        }
        #endregion

        #region 2. Chapter I Custom Humanoid Interaction Animations (.anim)
        private static void CreateAndRegisterChapter1Animations()
        {
            var registry = AssetDatabase.LoadAssetAtPath<AnimationLibraryRegistry>(ProtagonistAnimationSetup.REGISTRY_PATH);
            if (registry == null) return;

            AnimationClip baseIdle = registry.FindClip("Idle_Natural_V2");
            AnimationClip baseWalk = registry.FindClip("Walk_Grounded_V2");
            if (baseIdle == null || baseWalk == null) return;

            var specs = new (string id, AnimationClip seed, float dur, bool loop, AnimationClipCategory cat, string layer, Action<AnimationClip, float> sculpt, string notes)[]
            {
                ("Panel_Lever_Pull_Ch1", baseIdle, 1.10f, false, AnimationClipCategory.Interaction, ProtagonistAnimationController.LAYER_RIGHT_ARM,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, -0.15f), (0.35f, 0.58f), (0.80f, -0.35f), (d, -0.15f));
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.10f), (0.35f, 0.65f), (0.80f, 0.35f), (d, 0.10f));
                        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, -0.25f), (0.35f, 0.15f), (0.80f, -0.55f), (d, -0.25f));
                        SetMuscleCurve(clip, "Spine Front-Back", (0f, 0.0f), (0.45f, -0.14f), (0.85f, -0.22f), (d, 0.0f));
                    }, "Chapter I electrical panel lever reach & downward pull"),

                ("Festek_Pickup_Ch1", baseIdle, 1.05f, false, AnimationClipCategory.Interaction, ProtagonistAnimationController.LAYER_RIGHT_ARM,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Spine Front-Back", (0f, 0f), (0.45f, -0.45f), (d, 0f));
                        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, -0.15f), (0.45f, -0.55f), (d, 0.05f));
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.10f), (0.45f, 0.58f), (d, 0.32f));
                        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, -0.20f), (0.45f, 0.25f), (d, -0.42f));
                    }, "Chapter I physical Feştek floor pickup reach"),

                ("Festek_Hold_Idle_Ch1", baseIdle, 2.00f, true, AnimationClipCategory.Interaction, ProtagonistAnimationController.LAYER_RIGHT_ARM,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, 0.02f), (d * 0.5f, 0.05f), (d, 0.02f));
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.36f), (d * 0.5f, 0.38f), (d, 0.36f));
                        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, -0.45f), (d * 0.5f, -0.42f), (d, -0.45f));
                        SetMuscleCurve(clip, "Left Arm Down-Up", (0f, 0.06f), (d * 0.5f, 0.08f), (d, 0.06f));
                        SetMuscleCurve(clip, "Left Arm Front-Back", (0f, 0.40f), (d * 0.5f, 0.42f), (d, 0.40f));
                        SetMuscleCurve(clip, "Left Forearm Stretch", (0f, -0.38f), (d * 0.5f, -0.36f), (d, -0.38f));
                    }, "Chapter I dual-hand idle: Feştek in right hand + flashlight in left hand"),

                ("Festek_Hold_Walk_Ch1", baseWalk, baseWalk.length, true, AnimationClipCategory.Locomotion, ProtagonistAnimationController.LAYER_BASE,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, 0.02f), (d * 0.5f, 0.06f), (d, 0.02f));
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.35f), (d * 0.5f, 0.39f), (d, 0.35f));
                        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, -0.44f), (d * 0.5f, -0.40f), (d, -0.44f));
                        SetMuscleCurve(clip, "Left Arm Front-Back", (0f, 0.38f), (d * 0.5f, 0.42f), (d, 0.38f));
                    }, "Chapter I grounded walk holding Feştek in right hand + off-hand flashlight"),

                ("Festek_Insert_Socket_Ch1", baseIdle, 0.95f, false, AnimationClipCategory.Interaction, ProtagonistAnimationController.LAYER_RIGHT_ARM,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, 0.04f), (0.35f, 0.28f), (0.75f, 0.30f), (d, 0.12f));
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.36f), (0.35f, 0.52f), (0.75f, 0.74f), (d, 0.42f));
                        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, -0.45f), (0.35f, -0.22f), (0.75f, 0.18f), (d, -0.25f));
                    }, "Chapter I Feştek alignment & firm seating into receiving socket"),

                ("Festek_Press_Button_Ch1", baseIdle, 0.65f, false, AnimationClipCategory.Interaction, ProtagonistAnimationController.LAYER_RIGHT_ARM,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Right Arm Down-Up", (0f, 0.15f), (0.30f, 0.22f), (d, 0.02f));
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.45f), (0.30f, 0.68f), (d, 0.28f));
                        SetMuscleCurve(clip, "Right Forearm Stretch", (0f, -0.25f), (0.30f, 0.10f), (d, -0.35f));
                        SetMuscleCurve(clip, "Right Index 1 Stretched", (0f, 0.15f), (0.30f, 0.65f), (d, 0.10f));
                    }, "Chapter I finger button press activating seated Feştek"),

                ("Flashlight_OffHand_Transfer_Ch1", baseIdle, 0.70f, false, AnimationClipCategory.Flashlight, ProtagonistAnimationController.LAYER_UPPER_BODY,
                    (clip, d) => {
                        SetMuscleCurve(clip, "Right Arm Front-Back", (0f, 0.42f), (0.35f, 0.52f), (d, 0.34f));
                        SetMuscleCurve(clip, "Right Arm In-Out", (0f, 0.0f), (0.35f, -0.38f), (d, 0.05f));
                        SetMuscleCurve(clip, "Left Arm Front-Back", (0f, 0.05f), (0.35f, 0.50f), (d, 0.40f));
                        SetMuscleCurve(clip, "Left Arm In-Out", (0f, 0.0f), (0.35f, -0.35f), (d, 0.05f));
                    }, "Chapter I clean right-to-left hand flashlight transfer")
            };

            var entries = new List<RegisteredAnimationEntry>(registry.Entries);
            foreach (var sp in specs)
            {
                string animPath = $"{CH1_ANIM_DIR}/{sp.id}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
                bool isNew = (clip == null);
                if (isNew) clip = new AnimationClip { name = sp.id };
                else clip.ClearCurves();

                // Grounded Root & lower-body Humanoid eğrilerini doğrulanmış V2 klibinden kopyala (humanMotion=true garantisi!)
                foreach (var bind in AnimationUtility.GetCurveBindings(sp.seed))
                {
                    AnimationCurve srcCurve = AnimationUtility.GetEditorCurve(sp.seed, bind);
                    if (srcCurve == null) continue;
                    var trimmed = TrimOrScaleCurve(srcCurve, sp.dur);
                    AnimationUtility.SetEditorCurve(clip, bind, trimmed);
                }

                sp.sculpt(clip, sp.dur);

                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = sp.loop;
                settings.loopBlend = sp.loop;
                settings.keepOriginalPositionY = false;
                settings.heightFromFeet = true;
                settings.loopBlendPositionY = true;
                settings.loopBlendOrientation = true;
                settings.keepOriginalOrientation = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                if (isNew) AssetDatabase.CreateAsset(clip, animPath);
                else EditorUtility.SetDirty(clip);

                entries.RemoveAll(e => e != null && string.Equals(e.id, sp.id, StringComparison.OrdinalIgnoreCase));
                entries.Add(new RegisteredAnimationEntry
                {
                    id = sp.id,
                    displayName = sp.id.Replace("_", " "),
                    clip = clip,
                    versionTag = "Ch1",
                    category = sp.cat,
                    approvalStatus = AnimationApprovalStatus.ApprovedWithProceduralCorrection,
                    targetLayer = sp.layer,
                    defaultLoop = sp.loop,
                    usesRootHeightBakeFromFeet = true,
                    recommendedSpeedMps = sp.id.Contains("Walk") ? 0.69f : 0f,
                    notes = sp.notes
                });
            }

            registry.SetEntries(entries);
            EditorUtility.SetDirty(registry);
        }

        private static AnimationCurve TrimOrScaleCurve(AnimationCurve src, float targetDur)
        {
            if (src.length == 0) return new AnimationCurve();
            float srcEnd = Mathf.Max(0.01f, src.keys[src.length - 1].time);
            float scale = targetDur / srcEnd;
            var keys = new Keyframe[src.length];
            for (int i = 0; i < src.length; i++)
            {
                var k = src.keys[i];
                keys[i] = new Keyframe(k.time * scale, k.value, k.inTangent / scale, k.outTangent / scale);
            }
            return new AnimationCurve(keys);
        }

        private static void SetMuscleCurve(AnimationClip clip, string muscleProp, params (float t, float v)[] pts)
        {
            var keys = new Keyframe[pts.Length];
            for (int i = 0; i < pts.Length; i++) keys[i] = new Keyframe(pts[i].t, pts[i].v);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Auto);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), muscleProp), curve);
        }
        #endregion

        #region 3. Shared PBR Material Library
        private static Dictionary<string, Material> BuildMaterialLibrary()
        {
            var dict = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

            // Outdoor Blue-Hour Dusk Pure-Sky Cubemap Material (qwantani_dusk_2_puresky 2K CC0)
            var hdrCube = AssetDatabase.LoadAssetAtPath<Cubemap>("Assets/Environment/External/HDRI/qwantani_dusk_2_puresky_2k.hdr");
            Shader skyShader = Shader.Find("Skybox/Cubemap");
            if (skyShader != null && hdrCube != null)
            {
                string skyPath = $"{MAT_DIR}/Mat_Skybox_BlueHour_DuskSky.mat";
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
                if (skyMat == null) { skyMat = new Material(skyShader); AssetDatabase.CreateAsset(skyMat, skyPath); }
                skyMat.shader = skyShader;
                skyMat.SetTexture("_Tex", hdrCube);
                skyMat.SetColor("_Tint", new Color(0.44f, 0.43f, 0.39f, 1f));
                skyMat.SetFloat("_Exposure", 0.44f);
                skyMat.SetFloat("_Rotation", 165f);
                EditorUtility.SetDirty(skyMat);
                dict["Skybox"] = skyMat;
            }

            // 9 ambientCG Architectural Surface Materials
            dict["Asphalt"] = CreateAcgMaterial("Road012B", new Vector2(8f, 7f), new Color(0.62f, 0.64f, 0.68f), 0.35f);
            dict["Cobble"] = CreateAcgMaterial("PavingStones141", new Vector2(1.8f, 1.8f), new Color(0.72f, 0.72f, 0.74f), 0.30f);
            dict["Plaster"] = CreateAcgMaterial("Plaster007", new Vector2(3.2f, 1.8f), new Color(0.80f, 0.79f, 0.75f), 0.22f);
            dict["FacadePlaster"] = CreateAcgMaterial("Plaster007", new Vector2(5.0f, 2.2f), new Color(0.68f, 0.69f, 0.67f), 0.25f, "Mat_Acg_FacadePlaster");
            dict["Concrete"] = CreateAcgMaterial("Concrete034", new Vector2(3.5f, 3.5f), new Color(0.66f, 0.67f, 0.68f), 0.24f);
            dict["Brick"] = CreateAcgMaterial("Bricks097", new Vector2(6f, 1.8f), new Color(0.68f, 0.64f, 0.62f), 0.20f);
            dict["FloorTiles"] = CreateAcgMaterial("Tiles141", new Vector2(4.5f, 6.0f), new Color(0.74f, 0.74f, 0.72f), 0.38f);
            dict["PaintedWood"] = CreateAcgMaterial("PaintedWood009C", new Vector2(1.5f, 1.5f), new Color(0.76f, 0.74f, 0.70f), 0.28f);
            dict["DarkWood"] = CreateAcgMaterial("Wood035", new Vector2(1.5f, 1.5f), new Color(0.66f, 0.60f, 0.54f), 0.30f);
            dict["RustedMetal"] = CreateAcgMaterial("Metal064", new Vector2(1.6f, 1.6f), new Color(0.74f, 0.70f, 0.68f), 0.42f);

            // 16 Poly Haven Prop Materials
            string[] phIds = {
                "SchoolDesk_01", "SchoolChair_01", "WoodenTable_01", "metal_office_desk",
                "painted_wooden_cabinet", "wooden_bookshelf_worn", "Sofa_01", "wall_clock",
                "mounted_fluorescent_lights", "industrial_wall_lamp", "television_02",
                "binder_notebook", "clipboard", "cardboard_box_01", "fern_02", "weed_plant_02",
                "office_notepads", "desk_lamp_arm_01", "metal_trash_can"
            };
            foreach (string pid in phIds)
            {
                bool cutout = pid.Contains("fern") || pid.Contains("weed");
                dict[pid] = CreatePolyHavenMaterial(pid, cutout);
            }

            // Glass / Emissive Tube Material for Lamps & Fluorescents
            dict["FluorescentTubeGlass"] = CreateSimpleStandardMat("Mat_Fluorescent_TubeGlass", new Color(0.55f, 0.58f, 0.58f, 1f), 0.1f, 0.75f);
            dict["ExteriorLampGlass"] = CreateSimpleStandardMat("Mat_ExteriorLamp_WarmGlass", new Color(0.85f, 0.72f, 0.48f, 1f), 0.05f, 0.80f, new Color(0.72f, 0.52f, 0.25f) * 0.85f);

            // Original Asset Materials (Feştek, Car, Sign, Door, Panel, Socket, Whiteboard, Poster, CRT Screen)
            dict["Festek"] = CreateCustomPbrMat("Mat_Original_Festek",
                "Assets/Environment/Original/Festek/Festek_Albedo.png",
                "Assets/Environment/Original/Festek/Festek_MetalSmooth.png", null, Color.white, 0.65f);
            dict["Festek"].EnableKeyword("_EMISSION");
            dict["Festek"].SetColor("_EmissionColor", Color.black);
            dict["FestekButton"] = CreateSimpleStandardMat("Mat_Original_FestekButton", new Color(0.56f, 0.15f, 0.13f, 1f), 0.25f, 0.52f);

            dict["SignBoard"] = CreateCustomPbrMat("Mat_Original_HarputSignBoard",
                "Assets/Environment/Original/Signage/HarputSign_Backing_Albedo.jpg",
                "Assets/Environment/Original/Signage/HarputSign_Backing_MetalSmooth.png", null, Color.white, 0.42f);
            dict["SignLetters"] = CreateSimpleStandardMat("Mat_Original_HarputSignLetters", new Color(0.14f, 0.19f, 0.28f, 1f), 0.68f, 0.54f);

            dict["CarPaint"] = CreateSimpleStandardMat("Mat_Car_SlatePaint", new Color(0.23f, 0.29f, 0.31f, 1f), 0.30f, 0.46f);
            dict["CarTrim"] = CreateSimpleStandardMat("Mat_Car_TrimRubber", new Color(0.09f, 0.09f, 0.10f, 1f), 0.05f, 0.28f);
            dict["ClassroomGlass"] = CreateTransparentStandardMat("Mat_Classroom_BrokenGlass", new Color(0.36f, 0.43f, 0.52f, 0.24f), 0f, 0.58f);
            dict["CarGlass"] = CreateTransparentStandardMat("Mat_Car_TintedGlass", new Color(0.15f, 0.18f, 0.20f, 0.40f), 0.06f, 0.63f);
            dict["CarInterior"] = CreateSimpleStandardMat("Mat_Car_InteriorDark", new Color(0.12f, 0.12f, 0.14f, 1f), 0.0f, 0.20f);
            dict["Tire"] = CreateSimpleStandardMat("Mat_Car_TireSidewall", new Color(0.115f, 0.105f, 0.096f), 0f, 0.19f);
            dict["VehicleLower"] = CreateSimpleStandardMat("Mat_Car_DirtySill", new Color(0.15f, 0.17f, 0.16f), 0.15f, 0.28f);
            dict["WindowBoard"] = CreateSimpleStandardMat("Mat_Facade_WindowInterior", new Color(0.11f, 0.13f, 0.14f), 0f, 0.12f);
            dict["ParkingLine"] = CreateSimpleStandardMat("Mat_Parking_WornPaint", new Color(0.29f, 0.28f, 0.22f), 0f, 0.1f);
            dict["CoursePaper"] = CreateSimpleStandardMat("Mat_Course_Paper", new Color(0.57f, 0.54f, 0.43f), 0f, 0.08f);
            dict["Soil"] = CreateAcgMaterial("Road012B", new Vector2(1.5f, 1f), new Color(0.61f, 0.48f, 0.33f), 0.16f, "Mat_Courtyard_CompactSoil");
            dict["Grass"] = CreateAcgMaterial("Road012B", new Vector2(1.3f, 1f), new Color(0.43f, 0.53f, 0.33f), 0.12f, "Mat_Courtyard_GrassVerge");
            dict["Leaves"] = CreateSimpleStandardMat("Mat_Courtyard_DryLeaf", new Color(0.23f, 0.14f, 0.073f), 0f, 0.18f);
            dict["Runoff"] = CreateTransparentStandardMat("Mat_Facade_Runoff", new Color(0.26f, 0.31f, 0.29f, 0.55f), 0f, 0.08f);
            dict["Runoff"].mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/Original/Props/Facade_Runoff.png");
            EditorUtility.SetDirty(dict["Runoff"]);

            dict["CarRim"] = CreateSimpleStandardMat("Mat_Car_AlloyRim", new Color(0.58f, 0.60f, 0.64f, 1f), 0.82f, 0.68f);
            dict["CarHeadlight"] = CreateSimpleStandardMat("Mat_Car_HeadlightWarm", new Color(0.88f, 0.86f, 0.78f, 1f), 0.20f, 0.85f, new Color(0.42f, 0.36f, 0.22f) * 0.45f);
            dict["CarTaillight"] = CreateSimpleStandardMat("Mat_Car_TaillightRed", new Color(0.55f, 0.08f, 0.08f, 1f), 0.15f, 0.82f, new Color(0.38f, 0.04f, 0.04f) * 0.40f);
            dict["CarPlate"] = CreateSimpleStandardMat("Mat_Car_WeatheredPlate", new Color(0.72f, 0.73f, 0.70f, 1f), 0.25f, 0.42f);

            dict["PanelSteel"] = CreateSimpleStandardMat("Mat_Panel_IndustrialSteel", new Color(0.30f, 0.33f, 0.32f, 1f), 0.72f, 0.44f);
            dict["PanelDark"] = CreateSimpleStandardMat("Mat_Panel_BreakerDark", new Color(0.11f, 0.12f, 0.13f, 1f), 0.25f, 0.32f);
            dict["PanelCopper"] = CreateSimpleStandardMat("Mat_Panel_CopperBus", new Color(0.70f, 0.40f, 0.22f, 1f), 0.88f, 0.62f);
            dict["PanelRed"] = CreateSimpleStandardMat("Mat_Panel_InsulatedRed", new Color(0.62f, 0.14f, 0.12f, 1f), 0.15f, 0.52f);
            dict["PanelHazard"] = CreateCustomPbrMat("Mat_Panel_HazardDecal",
                "Assets/Environment/Original/Electrical/Panel_HazardDecal.jpg", null, null, Color.white, 0.40f);

            dict["WhiteboardLesson"] = CreateCustomPbrMat("Mat_Whiteboard_B1Lesson",
                "Assets/Environment/Original/Props/Whiteboard_Lesson_Albedo.jpg", null, null, Color.white, 0.65f);
            dict["CoursePoster"] = CreateCustomPbrMat("Mat_Poster_IrregularVerbs",
                "Assets/Environment/Original/Props/CoursePoster_Verbs_Albedo.jpg", null, null, Color.white, 0.25f);

            // CRT Television Off & Powered Static Materials
            dict["TVScreenOff"] = CreateSimpleStandardMat("Mat_TV_Screen_Unpowered", new Color(0.04f, 0.05f, 0.055f, 1f), 0.08f, 0.82f);
            Material tvOn = CreateCustomPbrMat("Mat_TV_Screen_PoweredStatic",
                "Assets/Environment/Original/Props/CRT_Static_Scanlines.png", null, null, new Color(0.75f, 0.84f, 0.92f, 1f), 0.78f);
            tvOn.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Environment/Original/Props/CRT_Static_Scanlines.png"));
            tvOn.SetColor("_EmissionColor", new Color(0.58f, 0.68f, 0.78f) * 1.15f);
            tvOn.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(tvOn);
            dict["TVScreenOn"] = tvOn;

            return dict;
        }

        private static Material CreateAcgMaterial(string matId, Vector2 tiling, Color tint, float smoothnessFallback, string customName = null)
        {
            string dir = $"Assets/Environment/External/Textures/{matId}";
            string mName = customName ?? $"Mat_Acg_{matId}";
            string mPath = $"{MAT_DIR}/{mName}.mat";
            Material mat = LoadOrCreateStandardMat(mPath);

            Texture2D col = FindFirstTex(dir, "_Color");
            Texture2D nrm = FindFirstTex(dir, "_NormalGL");
            Texture2D ao = FindFirstTex(dir, "_AmbientOcclusion");
            Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{matId}_MetalSmooth.png");

            mat.color = tint;
            if (col != null) mat.SetTexture("_MainTex", col);
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_GlossMapScale", 1.0f);
                mat.EnableKeyword("_METALLICGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Glossiness", smoothnessFallback);
            }
            if (nrm != null)
            {
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", 1.0f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 0.85f);
            }
            mat.mainTextureScale = tiling;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreatePolyHavenMaterial(string modelId, bool cutout)
        {
            string dir = $"Assets/Environment/External/Models/{modelId}";
            string mPath = $"{MAT_DIR}/Mat_PH_{modelId}.mat";
            Material mat = LoadOrCreateStandardMat(mPath);

            Texture2D diff = FindFirstTex(dir, "_diff_");
            Texture2D nrm = FindFirstTex(dir, "_nor_gl_");
            Texture2D ms = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{modelId}_MetalSmooth.png");
            Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{modelId}_AO.jpg");

            mat.color = Color.white;
            if (diff != null) mat.SetTexture("_MainTex", diff);
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.SetFloat("_GlossMapScale", 1.0f);
                mat.EnableKeyword("_METALLICGLOSSMAP");
            }
            if (nrm != null)
            {
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", 1.0f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 0.85f);
            }
            if (cutout)
            {
                mat.SetFloat("_Mode", 1f); // Cutout
                mat.SetInt("_SrcBlend", (int)BlendMode.One);
                mat.SetInt("_DstBlend", (int)BlendMode.Zero);
                mat.SetInt("_ZWrite", 1);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHABLEND_ON");
                mat.renderQueue = 2450;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Preserve original artwork and linear data if a legacy importer produces no Texture2D.
        private static Texture2D LoadEnvironmentTexture(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            path = path.Replace('\\', '/');
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null || !File.Exists(path)) return texture;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null) return texture;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") return null;
            string low = path.ToLowerInvariant();
            bool normal = low.Contains("_nor_gl") || low.Contains("normalgl") || low.Contains("_normal");
            bool linear = normal || low.Contains("_metalsmooth") || low.Contains("_ao") ||
                low.Contains("ambientocclusion") || low.Contains("_arm_") || low.Contains("roughness") ||
                low.Contains("metalness") || low.Contains("metallicsmoothness");
            string folder = MAT_DIR + "/RecoveredTextures";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Texture GUID missing: " + path);
            string recovered = folder + "/" + guid + ".asset";
            texture = AssetDatabase.LoadAssetAtPath<Texture2D>(recovered);
            if (texture != null) return texture;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidOperationException("Invalid source texture: " + path);
            }
            // Standard shader expects packed normal-map channels on mobile.
            if (normal)
            {
                var pixels = texture.GetPixels32();
                for (int p = 0; p < pixels.Length; p++)
                {
                    var px = pixels[p];
                    pixels[p] = new Color32(255, px.g, 255, px.r);
                }
                texture.SetPixels32(pixels);
            }
            texture.name = Path.GetFileNameWithoutExtension(path);
            texture.Apply(true, false);
            AssetDatabase.CreateAsset(texture, recovered);
            EditorUtility.SetDirty(texture);
            Debug.LogWarning("Recovered environment texture: " + path);
            return texture;
        }

        private static Material CreateCustomPbrMat(string mName, string albedoPath, string metalSmoothPath, string normalPath, Color tint, float fallbackSmooth)
        {
            Material mat = LoadOrCreateStandardMat($"{MAT_DIR}/{mName}.mat");
            mat.color = tint;
            if (!string.IsNullOrEmpty(albedoPath))
            {
                var tex = LoadEnvironmentTexture(albedoPath);
                if (tex != null) mat.SetTexture("_MainTex", tex);
            }
            if (!string.IsNullOrEmpty(metalSmoothPath))
            {
                var ms = LoadEnvironmentTexture(metalSmoothPath);
                if (ms != null)
                {
                    mat.SetTexture("_MetallicGlossMap", ms);
                    mat.SetFloat("_GlossMapScale", 1.0f);
                    mat.EnableKeyword("_METALLICGLOSSMAP");
                }
            }
            else
            {
                mat.SetFloat("_Glossiness", fallbackSmooth);
            }
            if (!string.IsNullOrEmpty(normalPath))
            {
                var nrm = LoadEnvironmentTexture(normalPath);
                if (nrm != null)
                {
                    mat.SetTexture("_BumpMap", nrm);
                    mat.EnableKeyword("_NORMALMAP");
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateSimpleStandardMat(string mName, Color albedo, float metallic, float smoothness, Color emission = default)
        {
            Material mat = LoadOrCreateStandardMat($"{MAT_DIR}/{mName}.mat");
            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            if (emission.maxColorComponent > 0.005f)
            {
                mat.SetColor("_EmissionColor", emission);
                mat.EnableKeyword("_EMISSION");
            }
            else
            {
                mat.SetColor("_EmissionColor", Color.black);
                mat.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTransparentStandardMat(string mName, Color albedo, float metallic, float smoothness)
        {
            Material mat = LoadOrCreateStandardMat($"{MAT_DIR}/{mName}.mat");
            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            mat.SetFloat("_Mode", 3f); // Transparent
            mat.SetInt("_SrcBlend", (int)BlendMode.One);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateStandardMat(string path)
        {
            Shader std = Shader.Find("Standard");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(std);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (std != null)
            {
                m.shader = std;
            }
            return m;
        }

        private static Texture2D FindFirstTex(string folder, string substring)
        {
            if (!Directory.Exists(folder)) return null;
            foreach (string f in Directory.GetFiles(folder))
            {
                if (f.EndsWith(".meta")) continue;
                if (Path.GetFileName(f).IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace("\\", "/"));
                }
            }
            return null;
        }
        #endregion

        #region 4. Scene Upgrade & Narrative Puzzle Wiring (AbandonedSchool.unity)
        private static void UpgradeAbandonedSchoolScene(Dictionary<string, Material> mats)
        {
            var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);

            // Idempotent temizlik: daha önce oluşturulmuş üretim kökünü yenile
            GameObject oldProd = GameObject.Find(CHAPTER1_ROOT_NAME);
            if (oldProd != null) UnityEngine.Object.DestroyImmediate(oldProd);

            GameObject prodRoot = new GameObject(CHAPTER1_ROOT_NAME);
            GameObject extGroup = CreateGroup("Exterior_Courtyard_Props", prodRoot.transform);
            GameObject intGroup = CreateGroup("Interior_Course_Props", prodRoot.transform);
            GameObject puzzleGroup = CreateGroup("Puzzle_Electrical_Festek_TV", prodRoot.transform);
            GameObject audioGroup = CreateGroup("Spatial_Audio_Zones", prodRoot.transform);
            GameObject sysGroup = CreateGroup("Chapter1_Gameplay_Systems", prodRoot.transform);

            // 4A. Gökyüzü, Sis, Işıklandırma & Problar (Alacakaranlık Mavi Saat)
            ConfigureBlueHourAtmosphere(mats, prodRoot.transform);

            // 4B. Mevcut Mimari Yüzeylerin PBR Materyal Yükseltmesi (Yerleşim %100 korunur!)
            ApplyArchitecturalSurfaceMaterials(mats);

            // 4C. Dış Avlu: Gerçekçi Araba + Yabani Otlar + 3B HARPUT ENGLISH COURSE Tabelası
            BuildCourtyardAndFacadeSign(mats, extGroup.transform);
            DressCourtyard(mats, extGroup.transform);
            BuildClosedCourtyardGate(mats, extGroup.transform);
            BuildLightCourtyardRain(extGroup.transform);

            // 4D. Ana Giriş Kapısı: Detaylı Çift Kanatlı Kapı, Menteşeler, Kollar ve Sol El IK + Ses
            DoorInteractable mainEntranceDoor = UpgradeMainEntranceDoor(mats);

            // 4E. İç Mekan Derslikler & Koridor Donanımı + Tavan Floresanları (Başlangıçta elektriksiz)
            var poweredFixtures = new List<FacilityLightFixture>();
            PopulateClassroomsAndCorridor(mats, intGroup.transform, poweredFixtures);
            DressCourseInterior(mats, intGroup.transform);
            AddArchitecturalRepairs(mats, intGroup.transform);
            PlaceCourseProps(mats, intGroup.transform, extGroup.transform);
            InstallClassroomDoors(mats, intGroup.transform);
            CompleteDoorwayArchitecture(mats, intGroup.transform);
            GrowBoundaryVerge(mats, extGroup.transform);

            // 4F. Personel & Arşiv Odası (Teachers_Lounge): Pano -> Feştek Fiziksel Düşüş -> Yuva -> Sağdaki CRT TV
            BuildPuzzleRoomAndPowerChain(mats, puzzleGroup.transform, sysGroup.transform, mainEntranceDoor, poweredFixtures);

            // 4G. Dış Rüzgar ve İç Mekan Oda Sesi (Spatial 3D Ambience)
            BuildSpatialAudioZones(audioGroup.transform);
            DressSchoolAtmosphere(intGroup.transform, puzzleGroup.transform, extGroup.transform);
            WireRoomAtmosphere(prodRoot.transform);
            sysGroup.GetComponent<ChapterFinale>().ConfigurePreviousArea(new[]
            {
                extGroup, intGroup, puzzleGroup, audioGroup, GameObject.Find("--- ENVIRONMENT ---"),
                GameObject.Find("School_Courtyard"), GameObject.Find("RefProbe_Courtyard"), GameObject.Find("RefProbe_Interior")
            });
            var torchBody = GameObject.Find("Flashlight_Mesh")?.GetComponent<Renderer>();
            if (torchBody != null)
            {
                var alloy = CreateSimpleStandardMat("Flashlight_Anodized_Graphite", new Color(.13f, .145f, .15f), .32f, .37f);
                torchBody.sharedMaterial = alloy;
            }
            WireFootstepAudio();
            var flashlight = UnityEngine.Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include);
            if (flashlight != null)
            {
                ReplaceFlashlightVisual(flashlight);
                var clicks = flashlight.GetComponent<AudioSource>() ?? flashlight.gameObject.AddComponent<AudioSource>();
                ConfigureSpatialAudioSource(clicks, 0.45f, 6f, "Interactions");
                flashlight.ConfigureToggleAudio(clicks, FinaleAudio("Finale/Torch_Click_On"), FinaleAudio("Finale/Torch_Click_Off"));
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void ConfigureBlueHourAtmosphere(Dictionary<string, Material> mats, Transform root)
        {
            if (mats.TryGetValue("Skybox", out Material skyMat) && skyMat != null)
            {
                RenderSettings.skybox = skyMat;
                var mainCam = Camera.main;
                if (mainCam != null) mainCam.clearFlags = CameraClearFlags.Skybox;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.085f, .100f, .125f);
            RenderSettings.ambientEquatorColor = new Color(.049f, .060f, .080f);
            RenderSettings.ambientGroundColor = new Color(.025f, .030f, .042f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.075f, .096f, .101f);
            RenderSettings.fogDensity = 0.022f;

            // Alacakaranlık ay/ufuk yönlü ışığı (yumuşak gölgeli tek dış ana ışık)
            GameObject moonGo = GameObject.Find("Moonlight_Directional");
            if (moonGo != null)
            {
                moonGo.transform.rotation = Quaternion.Euler(28f, -34f, 0f);
                var dirLight = moonGo.GetComponent<Light>();
                if (dirLight != null)
                {
                    dirLight.color = new Color(0.72f, 0.75f, 0.81f);
                    dirLight.intensity = .43f * GeneralLightingGain;
                    dirLight.shadows = LightShadows.Soft;
                    dirLight.shadowStrength = 0.78f;
                }
            }

            // Giriş tabelasını ve kapıyı hafifçe okutan dış cephe lambası
            GameObject extLampGo = GameObject.Find("Light_Courtyard_EntranceLamp");
            if (extLampGo != null)
            {
                extLampGo.transform.position = new Vector3(0f, 4.15f, -1.55f);
                var l = extLampGo.GetComponent<Light>();
                if (l != null)
                {
                    l.color = new Color(0.92f, 0.72f, 0.46f);
                    l.intensity = 0f;
                    l.range = 8.5f;
                    l.enabled = false;
                }
            }

            // Doğaüstü / aşırı renkli prototip ışıklarını kapat, iç mekan ışıklarını elektrik gelene kadar kapalı tut
            DisableOrMuteLight("Light_C103_OccultGlow", false, 0f);
            DisableOrMuteLight("Light_Elevator_EerieRed", false, 0f); // The modeled cabin emergency lamp replaces this bare placeholder.
            DisableOrMuteLight("Light_Entrance_Hallway", false, 0f);
            DisableOrMuteLight("Light_Mid_Corridor", false, 0f);
            DisableOrMuteLight("Light_Staircase_Dim", false, 0f); // Merdiven penceresinden sızan loş mavi alacakaranlık

            var stairL = GameObject.Find("Light_Staircase_Dim")?.GetComponent<Light>();
            if (stairL != null) stairL.color = new Color(0.38f, 0.48f, 0.68f);

            CreateSubtleWindowFill("Courtyard_DuskFill", root, new Vector3(-3f, 5.5f, -14f), 24f, 1.85f);

            // Reflection Probes & LightProbeGroup
            CreateReflectionProbe("RefProbe_Courtyard", root, new Vector3(0f, 2.2f, -10f), new Vector3(32f, 10f, 26f), 0.55f);
            CreateReflectionProbe("RefProbe_Interior", root, new Vector3(2f, 2.0f, 8f), new Vector3(24f, 6f, 28f), 0.35f);

            var lpgGo = new GameObject("LightProbeGroup_Chapter1");
            lpgGo.transform.SetParent(root, false);
            var lpg = lpgGo.AddComponent<LightProbeGroup>();
            lpg.probePositions = new Vector3[]
            {
                new Vector3(0f, 1.5f, -15f), new Vector3(2.5f, 1.5f, -16f),
                new Vector3(0f, 1.5f, -6f),  new Vector3(0f, 1.5f, -1.2f),
                new Vector3(0f, 1.5f, 3.0f), new Vector3(0f, 1.5f, 7.0f),
                new Vector3(4.2f, 1.5f, 7.8f), new Vector3(6.8f, 1.5f, 7.8f),
                new Vector3(-5.5f, 1.5f, 6.0f), new Vector3(0f, 1.5f, 15.0f)
            };
        }

        private static void ApplyArchitecturalSurfaceMaterials(Dictionary<string, Material> mats)
        {
            var allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            foreach (var mr in allRenderers)
            {
                if (mr == null || mr.transform.IsChildOf(GameObject.Find("Player_Protagonist")?.transform ?? mr.transform))
                    continue;
                if (mr.gameObject.name.Contains("Player")) continue;

                string n = mr.gameObject.name;
                if (n == "Courtyard_AsphaltGround") mr.sharedMaterial = mats["Asphalt"];
                else if (n.StartsWith("Path_Cobble")) mr.sharedMaterial = mats["Cobble"];
                else if (n.StartsWith("Courtyard_Wall")) mr.sharedMaterial = mats["Brick"];
                else if (n.StartsWith("School_FrontFacade")) mr.sharedMaterial = mats["FacadePlaster"];
                else if (n.EndsWith("_Floor") || n == "Corridor_Floor") mr.sharedMaterial = mats["FloorTiles"];
                else if (n.EndsWith("_Ceiling") || n.Contains("Pillar") || n.Contains("Stair")) mr.sharedMaterial = mats["Concrete"];
                else if (n.Contains("Wall") || n.Contains("Lintel")) mr.sharedMaterial = mats["Plaster"];
                else if (n.StartsWith("Elevator_Door") || n.Contains("IronGate") || n.Contains("Locker")) mr.sharedMaterial = mats["RustedMetal"];
                else if (n.Contains("Door") && !n.StartsWith("Door_Visual_")) mr.sharedMaterial = mats["PaintedWood"];
                else if (n.Contains("Barricade") || n.Contains("Podium")) mr.sharedMaterial = mats["DarkWood"];
                else if (n == "C101_Window_Glass_Frag" || n == "Corridor_Window_BrokenGlass")
                {
                    mr.sharedMaterial = mats["ClassroomGlass"];
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // C103 doğaüstü sembol çıkartmasını gizle (Bölüm I tamamen gerçekçi psikolojik ton)
            var occultDecal = GameObject.Find("C103_CenterSymbol_Decal");
            if (occultDecal != null) occultDecal.SetActive(false);
        }

        private static void BuildCourtyardAndFacadeSign(Dictionary<string, Material> mats, Transform parent)
        {
            var obsoleteCar = GameObject.Find("Courtyard_ArrivedCar");
            if (obsoleteCar != null) UnityEngine.Object.DestroyImmediate(obsoleteCar);

            const string sedanPath = "Assets/Environment/External/Models/graphite_sedan/";
            var sedan = InstantiateFbx(sedanPath + "GraphiteSedan.fbx", "Protagonist_ArrivedSedan",
                parent, new Vector3(2.85f, 0f, -17.6f), Quaternion.Euler(0f, -18f, 0f), Vector3.one, true);
            RepairSedanMaterials(sedan, sedanPath, mats);
            var carBounds = BoundsIn(sedan.transform);
            var sedanModel = sedan.transform.GetChild(0);
            sedanModel.localPosition -= new Vector3(carBounds.center.x, carBounds.min.y, carBounds.center.z);
            carBounds = BoundsIn(sedan.transform);
            var carCollider = sedan.AddComponent<BoxCollider>();
            carCollider.center = carBounds.center;
            carCollider.size = new Vector3(Mathf.Min(carBounds.size.x, 1.91f), carBounds.size.y, carBounds.size.z);

            // 2. Bina Ana Girişi Üzerine 3B Kabartma "HARPUT / ENGLISH COURSE" Metal Tabela
            GameObject signInst = InstantiateFbx("Assets/Environment/Original/Signage/HarputCourse_Sign.fbx",
                "HarputEnglishCourse_3DSign", parent, new Vector3(0f, 3.68f, -0.28f), Quaternion.Euler(0f, 180f, -0.5f), Vector3.one, isStatic: true);
            if (signInst != null)
            {
                foreach (var r in signInst.GetComponentsInChildren<Renderer>(true))
                {
                    string rn = r.gameObject.name;
                    if (rn.Contains("BackingPlate")) r.sharedMaterial = mats["SignBoard"];
                    else if (rn.Contains("3DText")) r.sharedMaterial = mats["SignLetters"];
                    else r.sharedMaterial = mats["RustedMetal"];
                }
            }

            // Girişin iki yanına endüstriyel duvar aplikleri
            foreach (float lx in new[] { -1.45f, 1.45f })
            {
                var wlamp = InstantiateFbx("Assets/Environment/External/Models/industrial_wall_lamp/industrial_wall_lamp.fbx",
                    $"Exterior_WallLamp_{(lx < 0 ? "L" : "R")}", parent, new Vector3(lx, 2.55f, -0.16f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, isStatic: true);
                AssignPolyHavenMats(wlamp, mats["industrial_wall_lamp"], mats["ExteriorLampGlass"]);
            }

            // 3. Avlu çatlakları ve duvar diplerinde yabani otlar & eğrelti otları (bakımsızlık hissi)
            (Vector3 pos, float yaw, float sc, bool isFern)[] weeds = {
                (new Vector3(-1.35f, 0.0f, -0.45f), 25f, 0.85f, false),
                (new Vector3( 1.55f, 0.0f, -0.42f), -40f, 0.90f, true),
                (new Vector3(-1.15f, 0.0f, -5.8f),  72f, 0.80f, false),
                (new Vector3( 1.20f, 0.0f, -9.2f),  145f, 0.75f, false),
                (new Vector3(-3.8f,  0.0f, -14.5f), 12f, 1.05f, true),
                (new Vector3( 4.6f,  0.0f, -12.8f), -85f, 0.95f, true),
                (new Vector3(-6.2f,  0.0f, -1.1f),  35f, 1.10f, true),
                (new Vector3( 5.8f,  0.0f, -1.0f),  160f, 1.00f, false)
            };
            for (int i = 0; i < weeds.Length; i++)
            {
                var w = weeds[i];
                string fbx = w.isFern
                    ? "Assets/Environment/External/Models/fern_02/fern_02.fbx"
                    : "Assets/Environment/External/Models/weed_plant_02/weed_plant_02.fbx";
                var wgo = InstantiateFbx(fbx, $"Courtyard_Overgrowth_{i}", parent, w.pos, Quaternion.Euler(0f, w.yaw, 0f), Vector3.one * w.sc, isStatic: true);
                AssignPolyHavenMats(wgo, w.isFern ? mats["fern_02"] : mats["weed_plant_02"], null);
            }
        }

        // Original, opaque sliding steel gate fitted to the existing 6 m rear opening.
        private static void BuildClosedCourtyardGate(Dictionary<string, Material> mats, Transform parent)
        {
            var gate = CreateGroup("Courtyard_Closed_Sliding_Gate", parent).transform;
            gate.localPosition = new Vector3(0f, 0f, -25f);
            var steel = mats["RustedMetal"];
            var sheet = mats["PanelSteel"];
            BuildDetail("Opaque_Weathered_Leaf", gate, new Vector3(0f, 1.48f, 0.04f),
                new Vector3(5.94f, 2.94f, 0.15f), sheet, true);
            for (int i = 0; i < 26; i++)
                BuildDetail("Pressed_Steel_Rib", gate, new Vector3(-2.80f + i * 0.224f, 1.48f, 0.132f),
                    new Vector3(0.045f, 2.74f, 0.048f), steel);
            foreach (float y in new[] { 0.12f, 1.48f, 2.86f })
                BuildDetail("Sliding_Leaf_Brace", gate, new Vector3(0f, y, 0.16f), new Vector3(5.94f, 0.085f, 0.09f), steel);
            foreach (float x in new[] { -2.93f, 2.93f })
                BuildDetail("Gate_Edge_Channel", gate, new Vector3(x, 1.48f, 0.16f), new Vector3(0.10f, 2.96f, 0.11f), steel);
            BuildDetail("Sliding_Ground_Track", gate, new Vector3(0f, 0.025f, 0.12f), new Vector3(6.2f, 0.05f, 0.15f), steel);
            BuildDetail("Gate_Lock_Housing", gate, new Vector3(2.66f, 1.14f, 0.20f), new Vector3(0.25f, 0.18f, 0.12f), steel);
        }

        private static void BuildLightCourtyardRain(Transform parent)
        {
            var root = CreateGroup("Courtyard_Light_Rain", parent);
            root.transform.localPosition = new Vector3(0f, 5.1f, -12.5f);
            root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader != null)
            {
                var rain = root.AddComponent<ParticleSystem>();
                rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = rain.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = 0.74f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(6.6f, 7.8f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.023f);
                main.startColor = new Color(0.68f, 0.76f, 0.86f, 0.24f);
                main.maxParticles = 430;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var shape = rain.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(28.8f, 23.8f, 0.08f);
                var emission = rain.emission;
                emission.rateOverTime = 420f;
                var renderer = rain.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 4.0f;
                renderer.velocityScale = 0.032f;
                renderer.cameraVelocityScale = 0f;
                const string path = MAT_DIR + "/Courtyard_Light_Rain.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }
                material.shader = shader;
                material.mainTexture = Texture2D.whiteTexture;
                material.color = Color.white;
                EditorUtility.SetDirty(material);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            // Original deterministic rain ambience generated as PCM, no downloaded audio or license dependency.
            const string audioPath = "Assets/Audio/Chapter1/Amb_LightRain_Original.wav";
            if (!File.Exists(audioPath))
            {
                const int rate = 22050;
                const int count = rate * 12;
                var random = new System.Random(5813);
                using (var writer = new BinaryWriter(File.Create(audioPath)))
                {
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                    writer.Write(36 + count * 2);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    writer.Write(16);
                    writer.Write((short)1);
                    writer.Write((short)1);
                    writer.Write(rate);
                    writer.Write(rate * 2);
                    writer.Write((short)2);
                    writer.Write((short)16);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                    writer.Write(count * 2);
                    float slow = 0f, fast = 0f, drop = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                        slow += (noise - slow) * 0.018f;
                        fast += (noise - fast) * 0.22f;
                        if (random.NextDouble() < 0.0019) drop = 0.09f + (float)random.NextDouble() * 0.11f;
                        drop *= 0.992f;
                        float fade = Mathf.Min(1f, Mathf.Min(i, count - 1 - i) / 1600f);
                        float sample = ((fast - slow) * 0.37f + noise * (0.018f + drop)) * fade;
                        writer.Write((short)(Mathf.Clamp(sample, -1f, 1f) * 32767f));
                    }
                }
            }
            AssetDatabase.ImportAsset(audioPath, ImportAssetOptions.ForceSynchronousImport);
            var speaker = CreateAudioEmitter(parent, "Ambience_Light_Rain", new Vector3(0f, 1.2f, -10.5f), 5f, 23f, "Ambience");
            speaker.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath);
            speaker.loop = true;
            speaker.playOnAwake = true;
            speaker.volume = 0.25f;
        }

        private static void DressCourtyard(Dictionary<string, Material> mats, Transform parent)
        {
            var trim = mats["Concrete"];
            var steel = mats["RustedMetal"];
            BuildDetail("Roof_Parapet", parent, new Vector3(0, 4.91f, -0.31f), new Vector3(30.2f, 0.24f, 0.36f), trim);
            BuildDetail("Roof_DripEdge", parent, new Vector3(0, 5.06f, -0.35f), new Vector3(30.3f, 0.08f, 0.48f), steel);
            BuildDetail("Entrance_Canopy", parent, new Vector3(0, 2.97f, -0.59f), new Vector3(3.03f, 0.17f, 0.92f), trim);
            BuildDetail("Entrance_StoneLanding", parent, new Vector3(0, 0.018f, -0.38f), new Vector3(2.56f, 0.055f, 0.85f), trim, true);

            foreach (float side in new[] { -1f, 1f })
            {
                BuildDetail("Entrance_Pilaster", parent, new Vector3(side * 1.62f, 1.57f, -0.23f), new Vector3(0.31f, 3.14f, 0.32f), trim);
                BuildDetail("Facade_Base", parent, new Vector3(side * 8.6f, 0.31f, -0.26f), new Vector3(12.8f, 0.62f, 0.09f), trim);
                BuildDetail("Gutter_Downpipe", parent, new Vector3(side * 13.5f, 2.62f, -0.37f), new Vector3(0.09f, 4.65f, 0.10f), steel);
                for (int i = 0; i < 3; i++)
                {
                    float x = side * (3.63f + 3.59f * i);
                    BuildDetail("Facade_Window_Reveal", parent, new Vector3(x, 2.55f, -0.253f), new Vector3(2.0f, 1.69f, 0.075f), mats["WindowBoard"]);
                    BuildDetail("Facade_Window_Sill", parent, new Vector3(x, 1.66f, -0.36f), new Vector3(2.17f, 0.12f, 0.32f), trim);
                    BuildDetail("Facade_Window_Lintel", parent, new Vector3(x, 3.43f, -0.31f), new Vector3(2.15f, 0.15f, 0.25f), trim);
                    foreach (float offset in new[] { -0.99f, 0f, 0.99f })
                        BuildDetail("Facade_Window_Frame", parent, new Vector3(x + offset, 2.55f, -0.31f), new Vector3(0.085f, 1.72f, 0.13f), steel);
                    BuildDetail("Facade_Window_Crossbar", parent, new Vector3(x, 2.73f, -0.32f), new Vector3(2f, 0.075f, 0.10f), steel);
                    PlaceWallPoster("Sill_Runoff", parent, new Vector3(x + side * 0.23f, 1.16f, -0.306f),
                        180f, mats["Runoff"], new Vector2(1.7f, 1.03f));
                }
            }

            for (int i = 0; i < 8; i++)
            {
                float z = -19.6f + i * 0.57f;
                BuildDetail("Parking_Paint_Segment", parent, new Vector3(1.48f, 0.001f, z),
                    new Vector3(0.07f, 0.004f, 0.36f + (i % 2) * 0.19f), mats["ParkingLine"]);
            }

            var random = new System.Random(117);
            for (int i = 0; i < 20; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (i < 12 ? 2.35f + (float)random.NextDouble() * 9.2f : 1.07f);
                float z = i < 12 ? -0.52f - (float)random.NextDouble() * 0.92f : -2f - (float)random.NextDouble() * 9.7f;
                float scale = 0.32f + (float)random.NextDouble() * 0.52f;
                var plant = InstantiateFbx("Assets/Environment/External/Models/weed_plant_02/weed_plant_02.fbx",
                    "Courtyard_Seam_Weed", parent, new Vector3(x, 0.01f, z),
                    Quaternion.Euler(0f, random.Next(360), 0f), Vector3.one * scale, true);
                AssignPolyHavenMats(plant, mats["weed_plant_02"], null);
                if (plant != null && plant.GetComponentInChildren<LODGroup>() == null)
                {
                    var lod = plant.AddComponent<LODGroup>();
                    lod.SetLODs(new[] { new LOD(0.018f, plant.GetComponentsInChildren<Renderer>()) });
                    lod.RecalculateBounds();
                }

                var rubble = BuildDetail("Loose_Masonry", parent, new Vector3(x + 0.14f, 0.013f, z - 0.17f),
                    new Vector3(0.038f + scale * 0.1f, 0.026f, 0.06f), trim);
                rubble.transform.localRotation = Quaternion.Euler(5f, random.Next(360), 3f);
                var leaf = BuildDetail("Dry_Leaf", parent, new Vector3(x - 0.15f, 0.008f, z - 0.31f),
                    new Vector3(0.042f, 0.007f, 0.075f), mats["Leaves"]);
                leaf.transform.localRotation = Quaternion.Euler(0f, random.Next(360), 0f);
            }

            foreach (float x in new[] { -5.3f, 5.5f })
                BuildDetail("Courtyard_Gravel_Drainage", parent, new Vector3(x, 0.002f, -1.07f),
                    new Vector3(4.2f, 0.016f, 0.65f), mats["Cobble"], true);
            BuildDetail("Courtyard_Grass_Verge", parent, new Vector3(-13.1f, 0.001f, -8.1f),
                new Vector3(2.9f, 0.015f, 9.4f), mats["Grass"], true);
            BuildDetail("Courtyard_Soil_ParkingEdge", parent, new Vector3(7.8f, 0.001f, -18.6f),
                new Vector3(2.7f, 0.014f, 3.2f), mats["Soil"], true);
        }

        private static void DressCourseInterior(Dictionary<string, Material> mats, Transform parent)
        {
            var wood = mats["DarkWood"];
            var steel = mats["RustedMetal"];
            var paper = mats["CoursePaper"];
            BuildDetail("Corridor_Noticeboard", parent, new Vector3(-1.80f, 1.72f, 3.65f), new Vector3(0.07f, 1.02f, 1.52f), wood);
            PlaceWallPoster("Noticeboard_Course_Notice", parent, new Vector3(-1.75f, 1.76f, 3.55f), 90f,
                mats["CoursePoster"], new Vector2(0.60f, 0.80f));
            // The corridor-side face of the wall is x=1.85. Keep cable trunking on
            // solid spans so neither a strip nor an outlet remains in a doorway.
            foreach (float z in new[] { 2.50f, 10.70f, 17.00f })
            {
                BuildDetail("Corridor_Wall_CableTrunk", parent, new Vector3(1.835f, 0.17f, z),
                    new Vector3(0.05f, 0.07f, 1.55f), steel);
                BuildDetail("Corridor_Wall_Outlet", parent, new Vector3(1.832f, 0.33f, z + 0.36f),
                    new Vector3(0.045f, 0.095f, 0.15f), mats["CarInterior"]);
            }

            for (int i = 0; i < 7; i++)
            {
                var sheet = BuildDetail("Discarded_Handout", parent, new Vector3(-1.29f + (i % 3) * 0.18f, 0.012f, 4.84f + i * 1.57f),
                    new Vector3(0.20f, 0.007f, 0.27f), paper);
                sheet.transform.localRotation = Quaternion.Euler(0f, 31f * i, 0f);
            }

            PlaceWallPoster("C102_Revision_Poster", parent, new Vector3(-7.9f, 1.65f, 10.68f), 0f,
                mats["CoursePoster"], new Vector2(0.68f, 0.92f));
            BuildDetail("C102_Vent_Grille", parent, new Vector3(-4.3f, 2.95f, 10.68f), new Vector3(0.56f, 0.23f, 0.044f), steel);
            for (int i = 0; i < 5; i++)
                BuildDetail("C102_Vent_Louvre", parent, new Vector3(-4.3f, 2.87f + 0.037f * i, 10.65f),
                    new Vector3(0.49f, 0.018f, 0.032f), mats["CarInterior"]);
        }

        private static void AddArchitecturalRepairs(Dictionary<string, Material> mats, Transform parent)
        {
            foreach (string name in new[] { "C101_Window_Glass_Frag", "Corridor_Window_BrokenGlass" })
            {
                var fragment = GameObject.Find(name);
                if (fragment != null) fragment.SetActive(false);
            }

            BoardWindow(parent, mats, "C101", -10f, 6f, 7f, -1f);
            BoardWindow(parent, mats, "C102", -10f, 14f, 7f, -1f);
            BoardWindow(parent, mats, "Corridor", 2f, 21f, 4f, 1f);
            // Close the wall breaks between the two separate classroom shells.
            BuildDetail("C101_C102_Exterior_Infill", parent, new Vector3(-10f, 1.75f, 10f),
                new Vector3(0.30f, 3.5f, 1.05f), mats["Plaster"], true);
            BuildDetail("C102_EndWall_Return", parent, new Vector3(-9.95f, 1.75f, 18f),
                new Vector3(0.32f, 3.5f, 1.05f), mats["Plaster"], true);

            // Replace exposed under-step voids with a supported stair flight.
            for (int i = 0; i < 8; i++)
            {
                float height = 0.22f * (i + 1);
                BuildDetail($"Stairs_Solid_Riser_{i}", parent, new Vector3(-6.5f, height * 0.5f, 19.5f + i * 0.45f),
                    new Vector3(2.35f, height - 0.015f, 0.45f), mats["Concrete"], true);
            }
            BuildDetail("Stairs_Landing_Support", parent, new Vector3(-6.5f, 0.82f, 23.44f),
                new Vector3(2.38f, 1.64f, 0.48f), mats["Concrete"], true);
            var oldRail = GameObject.Find("Stairs_Handrail");
            if (oldRail != null) oldRail.SetActive(false);
            var rail = BuildDetail("Stairs_Sloping_Handrail", parent, new Vector3(-5.2f, 1.68f, 21.05f),
                new Vector3(0.095f, 0.085f, 3.60f), mats["DarkWood"], true);
            rail.transform.localRotation = Quaternion.Euler(-26f, 0f, 0f);
            BuildDetail("Stairs_Landing_Handrail", parent, new Vector3(-5.2f, 2.54f, 23.63f),
                new Vector3(0.095f, 0.085f, 1.55f), mats["DarkWood"], true);
            foreach (float z in new[] { 20.1f, 21.4f, 22.8f, 24.55f })
                BuildDetail("Stairs_Rail_Post", parent, new Vector3(-5.2f, z < 22.8f ? 0.85f : 2.05f, z),
                    new Vector3(0.065f, z < 22.8f ? 1.7f : 0.84f, 0.065f), mats["RustedMetal"]);
            BuildDetail("Stairs_Upper_Ceiling_Seal", parent, new Vector3(-2.07f, 4.48f, 22f),
                new Vector3(0.24f, 2.05f, 7.05f), mats["Plaster"], true);
            CreateSubtleWindowFill("Stairs_Residual_Twilight", parent, new Vector3(-4.1f, 2.6f, 21f), 5.5f, 0.36f);
            CreateSubtleWindowFill("C102_Residual_Twilight", parent, new Vector3(-8.25f, 1.8f, 14.2f), 6f, 0.30f);
        }

        private static void BoardWindow(Transform parent, Dictionary<string, Material> mats, string label,
            float x, float z, float width, float exteriorSide)
        {
            BuildDetail(label + "_WindowGlass", parent, new Vector3(x, 1.9f, z),
                new Vector3(0.025f, 1.80f, width), mats["ClassroomGlass"], true)
                .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 5; i++)
            {
                float y = 1.18f + 0.355f * i;
                float length = width + 0.10f - (i % 3) * 0.075f;
                var board = BuildDetail(label + "_Weathered_Window_Board", parent,
                    new Vector3(x + exteriorSide * (0.19f + i % 2 * 0.025f), y, z + (i % 2 == 0 ? -0.025f : 0.025f)),
                    new Vector3(0.07f, i == 2 ? 0.315f : 0.343f, length),
                    mats[i % 2 == 0 ? "DarkWood" : "PaintedWood"]);
                board.transform.localRotation = Quaternion.Euler(i % 2 == 0 ? 0.55f : -0.55f, 0f, 0f);
                foreach (float end in new[] { -1f, 1f })
                    BuildDetail("Window_Board_Fastener", parent,
                        new Vector3(x + exteriorSide * (0.231f + i % 2 * 0.025f), y + 0.03f, z + end * (width * 0.5f - 0.15f)),
                        new Vector3(0.035f, 0.019f, 0.019f), mats["RustedMetal"]);
            }
            BuildDetail(label + "_Window_Sill", parent, new Vector3(x, 1.01f, z),
                new Vector3(0.46f, 0.10f, width + 0.14f), mats["Concrete"]);
        }

        private static void PlaceCourseProps(Dictionary<string, Material> mats, Transform parent, Transform courtyard)
        {
            var notebooks = InstantiateFbx("Assets/Environment/External/Models/office_notepads/office_notepads.fbx",
                "C101_Marked_Assignments", parent, new Vector3(-5.92f, 0.731f, 3.79f),
                Quaternion.Euler(0f, 8f, 0f), Vector3.one * 0.66f, true);
            AssignPolyHavenMats(notebooks, mats["office_notepads"], null);
            var lamp = InstantiateFbx("Assets/Environment/External/Models/desk_lamp_arm_01/desk_lamp_arm_01.fbx",
                "C101_Unplugged_Desk_Lamp", parent, new Vector3(-6.79f, 0.726f, 3.98f),
                Quaternion.Euler(0f, 17f, 0f), Vector3.one * 0.72f, true);
            AssignPolyHavenMats(lamp, mats["desk_lamp_arm_01"], null);
            var teacherDesk = GameObject.Find("C101_TeacherOfficeDesk")?.transform;
            if (teacherDesk != null)
            {
                SetPropOnFurniture(notebooks.transform, teacherDesk);
                SetPropOnFurniture(lamp.transform, teacherDesk);
            }

            var bins = InstantiateFbx("Assets/Environment/External/Models/metal_trash_can/metal_trash_can.fbx",
                "C102_Rusted_Wastebin", parent, new Vector3(-8.98f, 0f, 15.76f), Quaternion.identity, Vector3.one * 0.66f, true);
            if (bins != null)
            {
                var rust = CreateCustomPbrMat("Mat_Course_Rusted_Bin",
                    "Assets/Environment/External/Models/metal_trash_can/metal_trash_can_rust_diff_1k.png", null,
                    "Assets/Environment/External/Models/metal_trash_can/metal_trash_can_rust_nor_gl_1k.png",
                    Color.white, 0.20f);
                foreach (var renderer in bins.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = renderer.name.Contains("_rust");
                    renderer.sharedMaterial = rust;
                }
            }

            const string modelDir = "Assets/Environment/External/Models/";
            var cabinet = InstantiateFbx(modelDir + "vintage_cabinet_01/vintage_cabinet_01.fbx",
                "C103_Records_Cabinet", parent, new Vector3(9.24f, 0f, 15.50f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.82f, true);
            AssignCourseMaterialSlots(cabinet, "vintage_cabinet_01", "_a", "_b");
            var cabinetVolume = BoundsIn(cabinet.transform);
            var recordsCollider = cabinet.AddComponent<BoxCollider>();
            recordsCollider.center = cabinetVolume.center;
            recordsCollider.size = cabinetVolume.size;
            var books = InstantiateFbx(modelDir + "book_encyclopedia_set_01/book_encyclopedia_set_01.fbx",
                "C101_Reference_Books", parent, new Vector3(-6.05f, 0.725f, 3.50f), Quaternion.Euler(0f, 174f, 0f),
                Vector3.one * 0.68f, true);
            AssignCourseMaterialSlots(books, "book_encyclopedia_set_01", "_cover", "_paper");
            if (teacherDesk != null) SetPropOnFurniture(books.transform, teacherDesk);
            foreach (var placement in new[] { new Vector3(-8.7f, 0.002f, 12.05f), new Vector3(8.32f, 0.002f, 16.7f) })
            {
                var chair = InstantiateFbx(modelDir + "painted_wooden_chair_01/painted_wooden_chair_01.fbx",
                    "Retired_Teacher_Chair", parent, placement, Quaternion.Euler(0f, placement.x < 0 ? 40f : -32f, 0f),
                    Vector3.one, true);
                AssignPolyHavenMats(chair, CreatePolyHavenMaterial("painted_wooden_chair_01", false), null);
            }

            BuildNeighborhood(mats, courtyard);
            BuildCourtyardGrowth(courtyard);
            foreach (Vector3 pos in new[]
            {
                new Vector3(-13.1f, 0.015f, -19.4f), new Vector3(12.9f, 0.015f, -20.9f),
                new Vector3(-12.4f, 0.015f, -3.28f), new Vector3(10.6f, 0.015f, -2.14f)
            })
            {
                var verge = InstantiateFbx(modelDir + "fern_02/fern_02.fbx", "Boundary_Brush", courtyard, pos,
                    Quaternion.Euler(0f, pos.z * 19f, 0f), Vector3.one * (pos.x < 0f ? 0.86f : 0.64f), true);
                AssignPolyHavenMats(verge, mats["fern_02"], null);
            }
        }

        private static void AssignCourseMaterialSlots(GameObject model, string id, string first, string second)
        {
            string directory = $"Assets/Environment/External/Models/{id}/{id}";
            Material a = CreateCustomPbrMat($"Mat_PH_{id}{first}", directory + first + "_diff_1k.png", null,
                directory + first + "_nor_gl_1k.png", Color.white, 0.22f);
            Material b = CreateCustomPbrMat($"Mat_PH_{id}{second}", directory + second + "_diff_1k.png", null,
                directory + second + "_nor_gl_1k.png", Color.white, 0.23f);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    slots[i] = slots[i] != null && slots[i].name.Contains(second, StringComparison.OrdinalIgnoreCase) ? b : a;
                renderer.sharedMaterials = slots;
            }
        }

        private static void BuildNeighborhood(Dictionary<string, Material> mats, Transform courtyard)
        {
            var slate = CreateSimpleStandardMat("Mat_Neighborhood_RoofTile", new Color(0.23f, 0.147f, 0.125f), 0f, 0.15f);
            var recess = mats["WindowBoard"];
            for (int i = 0; i < 6; i++)
            {
                float x = -23f + i * 9.1f;
                float z = -34f - (i % 3) * 5f;
                float width = 5.8f + (i % 2) * 1.4f;
                float height = 4.5f + (i % 3) * 0.65f;
                Material wall = i % 2 == 0 ? mats["FacadePlaster"] : mats["Brick"];
                BuildDetail("Street_House", courtyard, new Vector3(x, height * 0.5f, z),
                    new Vector3(width, height, 5.1f), wall);
                foreach (float side in new[] { -1f, 1f })
                {
                    var roof = BuildDetail("Street_House_Pitched_Roof", courtyard,
                        new Vector3(x + side * width * 0.26f, height + 0.37f, z),
                        new Vector3(width * 0.58f, 0.14f, 5.55f), slate);
                    roof.transform.localRotation = Quaternion.Euler(0f, 0f, -14f * side);
                }

                for (int story = 0; story < 2; story++)
                {
                    float y = 1.28f + story * (height - 2.2f);
                    for (int column = -1; column <= 1; column++)
                    {
                        float windowX = x + width * 0.27f * column;
                        BuildDetail("Street_Window_Frame", courtyard, new Vector3(windowX, y, z + 2.57f),
                            new Vector3(1.22f, 1.38f, 0.11f), mats["DarkWood"]);
                        BuildDetail("Street_Window_Glass", courtyard, new Vector3(windowX, y, z + 2.64f),
                            new Vector3(1.04f, 1.17f, 0.05f), recess);
                        BuildDetail("Street_Window_Sill", courtyard, new Vector3(windowX, y - 0.67f, z + 2.65f),
                            new Vector3(1.39f, 0.13f, 0.27f), mats["Concrete"]);
                    }
                }
            }
            BuildDetail("Courtyard_Distant_Road", courtyard, new Vector3(0f, -0.06f, -34f),
                new Vector3(62f, 0.11f, 19f), mats["Asphalt"]);
        }

        private static void BuildCourtyardGrowth(Transform parent)
        {
            var random = new System.Random(1743);
            var points = new List<Vector3>();
            for (int i = 0; i < 170; i++)
            {
                float spread = (float)random.NextDouble();
                float side = i % 2 == 0 ? -1f : 1f;
                float x;
                float z;
                if (i < 78)
                {
                    x = side * (13.1f + 1.45f * Mathf.Sqrt(spread));
                    z = -1.2f - 22f * (float)random.NextDouble();
                }
                else if (i < 130)
                {
                    x = side * (2.15f + 11.3f * (float)random.NextDouble());
                    z = -0.36f - Mathf.Pow(spread, 2.4f) * 1.7f;
                }
                else
                {
                    x = side * (1.13f + spread * 0.26f);
                    z = -2.4f - 10.8f * (float)random.NextDouble();
                }
                points.Add(new Vector3(x, 0.012f, z));
            }
            for (int tone = 0; tone < 2; tone++)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                for (int i = tone; i < points.Count; i += 2)
                {
                    Vector3 point = points[i];
                    int blades = random.Next(8, 24);
                    for (int j = 0; j < blades; j++)
                    {
                        float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                        float radius = (float)random.NextDouble() * 0.27f;
                        Vector3 tangent = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                        Vector3 root = point + tangent * radius;
                        float height = 0.065f + (float)random.NextDouble() * (i < 130 ? 0.32f : 0.16f);
                        int index = vertices.Count;
                        vertices.Add(root - tangent * 0.013f);
                        vertices.Add(root + tangent * 0.013f);
                        vertices.Add(root + Vector3.up * height + tangent * 0.067f);
                        triangles.AddRange(new[] { index, index + 1, index + 2, index + 1, index, index + 2 });
                    }
                }

                var generated = new Mesh { name = $"Courtyard_Grass_{tone}" };
                generated.SetVertices(vertices);
                generated.SetTriangles(triangles, 0);
                var normals = new Vector3[vertices.Count];
                for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
                generated.normals = normals;
                generated.RecalculateBounds();
                string meshPath = $"{MAT_DIR}/Courtyard_Grass_{tone}.asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (saved == null)
                {
                    AssetDatabase.CreateAsset(generated, meshPath);
                    saved = generated;
                }
                else
                {
                    EditorUtility.CopySerialized(generated, saved);
                    UnityEngine.Object.DestroyImmediate(generated);
                }
                var patch = new GameObject(saved.name, typeof(MeshFilter), typeof(MeshRenderer));
                patch.transform.SetParent(parent, false);
                patch.GetComponent<MeshFilter>().sharedMesh = saved;
                var renderer = patch.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = CreateSimpleStandardMat($"Mat_Courtyard_Grass_Blade_{tone}",
                    tone == 0 ? new Color(0.18f, 0.22f, 0.10f) : new Color(0.25f, 0.25f, 0.13f), 0f, 0.15f);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(patch, StaticEditorFlags.BatchingStatic);
            }
        }

        private static GameObject BuildDetail(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool solid = false)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            if (!solid) UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (size.sqrMagnitude < 0.6f) renderer.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(part, StaticEditorFlags.BatchingStatic);
            return part;
        }

        private static DoorInteractable UpgradeMainEntranceDoor(Dictionary<string, Material> mats)
        {
            GameObject doorway = GameObject.Find("SchoolEntrance_Doorway");
            if (doorway == null) return null;

            foreach (string oldNode in new[] { "Detailed_Entrance_DoorSet", "Hinge_Unity_L", "Hinge_Unity_R" })
            {
                Transform existingNode = doorway.transform.Find(oldNode);
                if (existingNode != null) UnityEngine.Object.DestroyImmediate(existingNode.gameObject);
            }

            // The original opening is 1.0 m wide between the corridor jamb walls.
            // Clone the FBX so its child leaves can be moved out of its model hierarchy.
            GameObject doorModel = InstantiateFbx("Assets/Environment/Original/Doors/SchoolEntrance_DetailedDoor.fbx",
                "Detailed_Entrance_DoorSet", doorway.transform, Vector3.zero, Quaternion.identity,
                new Vector3(0.46f, 0.90f, 1f), isStatic: false, editableHierarchy: true);
            Transform leftLeaf = doorModel != null ? FindDeep(doorModel.transform, "DoorLeaf_L") : null;
            Transform rightLeaf = doorModel != null ? FindDeep(doorModel.transform, "DoorLeaf_R") : null;

            var doorInteract = doorway.GetComponent<DoorInteractable>();
            if (doorInteract == null) doorInteract = doorway.AddComponent<DoorInteractable>();

            var blocker = doorway.GetComponent<BoxCollider>();
            if (blocker == null) blocker = doorway.AddComponent<BoxCollider>();
            blocker.isTrigger = false;
            blocker.center = new Vector3(0f, 1.01f, 0f);
            blocker.size = new Vector3(1.04f, 2.02f, 0.10f);

            if (leftLeaf != null && rightLeaf != null)
            {
                foreach (var renderer in doorModel.GetComponentsInChildren<Renderer>(true))
                {
                    string node = renderer.name;
                    if (node.Contains("Glass")) renderer.sharedMaterial = mats["ClassroomGlass"];
                    else if (node.Contains("Hinge") || node.Contains("Handle") || node.Contains("Lock") ||
                             node.Contains("Kickplate") || node.Contains("Threshold") || node.Contains("Astragal"))
                        renderer.sharedMaterial = mats["RustedMetal"];
                    else if (node.Contains("Jamb") || node.Contains("Header") || node.Contains("Transom"))
                        renderer.sharedMaterial = mats["DarkWood"];
                    else
                        renderer.sharedMaterial = mats["PaintedWood"];
                }

                var importedHandle = FindDeep(leftLeaf, "Door_Handle_Target") ?? FindDeep(rightLeaf, "Door_Handle_Target");
                if (doorway.transform.InverseTransformPoint(leftLeaf.position).x >
                    doorway.transform.InverseTransformPoint(rightLeaf.position).x)
                    (leftLeaf, rightLeaf) = (rightLeaf, leftLeaf);
                var leftPivot = MountEntranceLeaf(doorway.transform, leftLeaf, true);
                var rightPivot = MountEntranceLeaf(doorway.transform, rightLeaf, false);
                var handTarget = new GameObject("Door_Handle_Target").transform;
                var handlePivot = importedHandle != null && importedHandle.IsChildOf(rightPivot) ? rightPivot : leftPivot;
                handTarget.SetParent(handlePivot, false);
                var handleRenderers = handlePivot.GetComponentsInChildren<Renderer>(true);
                var exteriorGrip = handleRenderers.FirstOrDefault(r => r.name.EndsWith("HandleGrip_Ext", StringComparison.Ordinal));
                var interiorGrip = handleRenderers.FirstOrDefault(r => r.name.EndsWith("HandleGrip_Int", StringComparison.Ordinal));
                handTarget.position = exteriorGrip != null ? exteriorGrip.bounds.center : importedHandle != null ?
                    importedHandle.position : handlePivot.TransformPoint(new Vector3(0.44f, 0.95f, -0.09f));
                handTarget.rotation = EntranceGripFrame(doorway.transform, exteriorGrip, -doorway.transform.forward);
                if (interiorGrip != null)
                {
                    var insideTarget = new GameObject("Door_Handle_Opposite").transform;
                    insideTarget.SetParent(handlePivot, false);
                    insideTarget.SetPositionAndRotation(interiorGrip.bounds.center,
                        EntranceGripFrame(doorway.transform, interiorGrip, doorway.transform.forward));
                }

                foreach (string oldVisual in new[] { "Door_Visual_L", "Door_Visual_R" })
                {
                    var visual = FindDeep(doorway.transform, oldVisual);
                    if (visual != null) visual.gameObject.SetActive(false);
                }
                doorInteract.Configure(leftPivot, rightPivot, blocker);
            }
            else
            {
                if (doorModel != null) UnityEngine.Object.DestroyImmediate(doorModel);
                var legacyLeft = doorway.transform.Find("Pivot_DoorLeaf_L");
                var legacyRight = doorway.transform.Find("Pivot_DoorLeaf_R");
                var leftVisual = legacyLeft != null ? legacyLeft.Find("Door_Visual_L") : null;
                var rightVisual = legacyRight != null ? legacyRight.Find("Door_Visual_R") : null;
                if (leftVisual != null) leftVisual.gameObject.SetActive(true);
                if (rightVisual != null) rightVisual.gameObject.SetActive(true);
                doorInteract.Configure(legacyLeft, legacyRight, blocker);
            }
            doorInteract.ConfigureSchoolEntrance();
            doorInteract.SetLockState(false, "", "Kilitli");

            AudioSource doorAudio = doorway.GetComponent<AudioSource>();
            if (doorAudio == null) doorAudio = doorway.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(doorAudio, 1.0f, 14f);

            var latchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Door_HandleLatch.wav");
            var openClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Door_HeavyHingeOpen.wav");
            var closeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Door_HeavyHingeClose.wav");
            doorInteract.ConfigureAudio(doorAudio, latchClip, openClip, closeClip);

            return doorInteract;
        }

        private static Quaternion EntranceGripFrame(Transform doorway, Renderer hardware, Vector3 normal)
        {
            Vector3 arm = hardware != null ? ElectricalPanelInteractable.GripAxis(hardware.localBounds.size, hardware.transform) : doorway.right;
            Vector3 axis = Vector3.ProjectOnPlane(arm, normal);
            if (axis.sqrMagnitude < .03f) axis = doorway.right;
            if (Vector3.Dot(axis, doorway.right) < 0f) axis = -axis;
            return Quaternion.LookRotation(normal, Vector3.Cross(normal, axis));
        }

        private static Transform MountEntranceLeaf(Transform doorway, Transform leaf, bool left)
        {
            var hinge = new GameObject(left ? "Hinge_Unity_L" : "Hinge_Unity_R").transform;
            hinge.SetParent(doorway, false);
            hinge.position = leaf.position;
            leaf.SetParent(hinge, true);

            var collider = hinge.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(left ? 0.25f : -0.25f, 1.01f, 0f);
            collider.size = new Vector3(0.50f, 1.99f, 0.08f);
            return hinge;
        }

        private static void PopulateClassroomsAndCorridor(
            Dictionary<string, Material> mats,
            Transform parent,
            List<FacilityLightFixture> poweredFixtures)
        {
            // --- A. ANA KORİDOR (Corridor_Main: x in [-2, 2], z in [0, 26]) ---
            float[] corridorLightZ = { 3.5f, 8.8f, 15.2f, 21.8f };
            for (int i = 0; i < corridorLightZ.Length; i++)
            {
                bool broken = (i == 2); // 3. koridor floresanı arızalı/loş kalarak korku kontrastını korur!
                AddCeilingFluorescent($"Corridor_Fluorescent_{i}", parent, new Vector3(0f, 3.46f, corridorLightZ[i]), 0f, mats, poweredFixtures, broken, 0.90f);
            }

            // Koridor radyatörleri, ders posterleri ve durmuş duvar saati
            PlaceRadiator("Corridor_Radiator_1", parent, new Vector3(-1.82f, 0f, 3.8f), 90f, mats["RustedMetal"]);
            PlaceRadiator("Corridor_Radiator_2", parent, new Vector3( 1.82f, 0f, 18.2f), -90f, mats["RustedMetal"]);
            PlaceWallPoster("Corridor_Poster_1", parent, new Vector3(1.83f, 1.62f, 4.4f), -90f, mats["CoursePoster"]);
            PlaceWallPoster("Corridor_Poster_2", parent, new Vector3(-1.83f, 1.62f, 10.0f), 90f, mats["CoursePoster"]);

            var corrClock = InstantiateFbx("Assets/Environment/External/Models/wall_clock/wall_clock.fbx",
                "Corridor_WallClock", parent, new Vector3(0f, 2.85f, 25.82f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 1.15f, isStatic: true);
            AssignPolyHavenMats(corrClock, mats["wall_clock"], mats["CarGlass"]);

            // Girişten personel odasına (z=6.8) uzanan görünür tavan elektrik boru hattı (oyuncuyu doğal olarak yönlendirir!)
            CreateConduitSegment("Conduit_Corridor_To_Lounge_1", parent, new Vector3(1.55f, 3.35f, 3.4f), new Vector3(0.04f, 0.04f, 6.8f), mats["RustedMetal"]);
            CreateConduitSegment("Conduit_Corridor_To_Lounge_Turn", parent, new Vector3(2.85f, 3.35f, 6.8f), new Vector3(2.6f, 0.04f, 0.04f), mats["RustedMetal"]);

            // --- B. DERSLİK 101 (Classroom_101: Akşam B1 İngilizce Sınıfı) ---
            HidePrimitiveRenderers("C101_Blackboard", "C101_Desk_1", "C101_Desk_1_Chair", "C101_Desk_2", "C101_Desk_2_Chair", "C101_Desk_3", "C101_Desk_3_Chair", "C101_TeacherDesk");

            var wb101 = InstantiateFbx("Assets/Environment/Original/Props/Whiteboard_Classroom.fbx",
                "C101_Whiteboard_B1", parent, new Vector3(-6.0f, 1.68f, 2.70f), Quaternion.identity, Vector3.one, isStatic: true);
            AssignWhiteboardMats(wb101, mats["WhiteboardLesson"], mats["CarRim"]);

            var tDesk101 = InstantiateFbx("Assets/Environment/External/Models/metal_office_desk/metal_office_desk.fbx",
                "C101_TeacherOfficeDesk", parent, new Vector3(-6.0f, 0f, 3.75f), Quaternion.Euler(0f, 180f, 0f), Vector3.one * 0.92f, isStatic: true);
            AssignPolyHavenMats(tDesk101, mats["metal_office_desk"], null);

            var shelf101 = InstantiateFbx("Assets/Environment/External/Models/wooden_bookshelf_worn/wooden_bookshelf_worn.fbx",
                "C101_Bookshelf", parent, new Vector3(-8.8f, 0f, 2.95f), Quaternion.identity, Vector3.one * 0.95f, isStatic: true);
            AssignPolyHavenMats(shelf101, mats["wooden_bookshelf_worn"], null);

            Vector3[] c101Desks = {
                new Vector3(-4.5f, 0f, 5.5f), new Vector3(-7.5f, 0f, 5.5f),
                new Vector3(-4.5f, 0f, 7.5f), new Vector3(-7.5f, 0f, 7.5f)
            };
            Transform firstStudentDesk = null;
            for (int i = 0; i < c101Desks.Length; i++)
            {
                Vector3 dp = c101Desks[i];
                var d = InstantiateFbx("Assets/Environment/External/Models/SchoolDesk_01/SchoolDesk_01.fbx",
                    $"C101_RealDesk_{i}", parent, dp, Quaternion.Euler(0f, 180f, 0f), Vector3.one, isStatic: true);
                AssignPolyHavenMats(d, mats["SchoolDesk_01"], null);
                if (i == 0) firstStudentDesk = d.transform;

                float chairYaw = (i == 1) ? 162f : 180f;
                Vector3 chairOff = (i == 1) ? new Vector3(0.14f, 0f, 0.78f) : new Vector3(0f, 0f, 0.70f);
                var ch = InstantiateFbx("Assets/Environment/External/Models/SchoolChair_01/SchoolChair_01.fbx",
                    $"C101_RealChair_{i}", parent, dp + chairOff, Quaternion.Euler(0f, chairYaw, 0f), Vector3.one, isStatic: true);
                AssignPolyHavenMats(ch, mats["SchoolChair_01"], null);
            }

            // Masa üstü defter & yoklama panosu (yaşanmışlık detayı)
            var binder1 = InstantiateFbx("Assets/Environment/External/Models/binder_notebook/binder_notebook.fbx",
                "C101_StudentNotebook", parent, new Vector3(-4.45f, 0.76f, 5.48f), Quaternion.Euler(0f, 24f, 0f), Vector3.one, isStatic: true);
            AssignPolyHavenMats(binder1, mats["binder_notebook"], null);
            if (firstStudentDesk != null) SetPropOnFurniture(binder1.transform, firstStudentDesk);

            var clip1 = InstantiateFbx("Assets/Environment/External/Models/clipboard/clipboard.fbx",
                "C101_AttendanceClipboard", parent, new Vector3(-5.75f, 0.79f, 3.72f), Quaternion.Euler(0f, -32f, 0f), Vector3.one, isStatic: true);
            AssignPolyHavenMats(clip1, mats["clipboard"], null);
            SetPropOnFurniture(clip1.transform, tDesk101.transform);

            PlaceRadiator("C101_WindowRadiator", parent, new Vector3(-9.72f, 0f, 6.2f), 90f, mats["RustedMetal"]);
            AddCeilingFluorescent("C101_Fluorescent", parent, new Vector3(-6.0f, 3.46f, 6.0f), 90f, mats, poweredFixtures, false, 0.85f);

            // C101 penceresinden sızan çok hafif alacakaranlık dolgu ışığı (elektrik yokken bile silüet okunurluğu)
            CreateSubtleWindowFill("C101_TwilightWindowFill", parent, new Vector3(-9.2f, 2.1f, 6.0f), 6.5f, 0.26f);

            // --- C. DERSLİK 102 & 103 ---
            HidePrimitiveRenderers("C102_Blackboard", "C102_Desk_A", "C102_Desk_A_Chair", "C102_Desk_B", "C102_Desk_B_Chair", "C103_Blackboard");
            var wb102 = InstantiateFbx("Assets/Environment/Original/Props/Whiteboard_Classroom.fbx",
                "C102_Whiteboard", parent, new Vector3(-6.0f, 1.68f, 10.70f), Quaternion.identity, Vector3.one, isStatic: true);
            AssignWhiteboardMats(wb102, mats["WhiteboardLesson"], mats["CarRim"]);

            foreach (var pos in new[] { new Vector3(-4.8f, 0f, 13.5f), new Vector3(-7.4f, 0f, 14.2f) })
            {
                var d = InstantiateFbx("Assets/Environment/External/Models/SchoolDesk_01/SchoolDesk_01.fbx",
                    "C102_RealDesk", parent, pos, Quaternion.Euler(0f, 172f, 0f), Vector3.one, isStatic: true);
                AssignPolyHavenMats(d, mats["SchoolDesk_01"], null);
            }
            var box103 = InstantiateFbx("Assets/Environment/External/Models/cardboard_box_01/cardboard_box_01.fbx",
                "C103_ArchiveBox", parent, new Vector3(5.4f, 0f, 13.2f), Quaternion.Euler(0f, 38f, 0f), Vector3.one * 1.15f, isStatic: true);
            AssignPolyHavenMats(box103, mats["cardboard_box_01"], null);
        }

        private static void SetPropOnFurniture(Transform prop, Transform furniture)
        {
            var bounds = BoundsIn(furniture);
            float surface = furniture.TransformPoint(new Vector3(0f, bounds.max.y, 0f)).y;
            float bottom = prop.TransformPoint(new Vector3(0f, BoundsIn(prop).min.y, 0f)).y;
            prop.position += Vector3.up * (surface - bottom + 0.002f);
        }

        private static void BuildPuzzleRoomAndPowerChain(
            Dictionary<string, Material> mats,
            Transform puzzleParent,
            Transform sysParent,
            DoorInteractable mainEntranceDoor,
            List<FacilityLightFixture> poweredFixtures)
        {
            // 1. Teachers_Lounge (x in [2, 10], z in [2.5, 9.5]) eski küp mobilyalarını gerçek CC0 modellerle değiştir
            // Kuzey duvarı önünde (x in [2.8, 8.0], z in [7.15, 9.25]) geniş, engelsiz bulmaca koridoru bırak!
            DisableObjectCompletely("Lounge_Sofa");
            DisableObjectCompletely("Lounge_Chair_2");
            HidePrimitiveRenderers("Lounge_MeetingTable", "Lounge_Chair_1", "Lounge_FilingCabinet1", "Lounge_FilingCabinet2");

            // Toplantı masasını hafif güneye (z=5.4) çek ki kuzey pano-soket-TV alanında 2.8m ferah boşluk kalsın
            var oldTable = GameObject.Find("Lounge_MeetingTable");
            if (oldTable != null) oldTable.transform.position = new Vector3(6.0f, 0.38f, 5.2f);
            var oldChair1 = GameObject.Find("Lounge_Chair_1");
            if (oldChair1 != null) oldChair1.transform.position = new Vector3(6.0f, 0.35f, 4.2f);

            var realTable = InstantiateFbx("Assets/Environment/External/Models/WoodenTable_01/WoodenTable_01.fbx",
                "Lounge_RealWoodenTable", puzzleParent, new Vector3(6.0f, 0f, 5.2f), Quaternion.identity, new Vector3(1.45f, 1.35f, 1.45f), isStatic: true);
            AssignPolyHavenMats(realTable, mats["WoodenTable_01"], null);

            var realSofa = InstantiateFbx("Assets/Environment/External/Models/Sofa_01/Sofa_01.fbx",
                "Lounge_RealSofa", puzzleParent, new Vector3(4.2f, 0f, 3.15f), Quaternion.identity, Vector3.one * 1.05f, isStatic: true);
            AssignPolyHavenMats(realSofa, mats["Sofa_01"], null);

            var realChair = InstantiateFbx("Assets/Environment/External/Models/SchoolChair_01/SchoolChair_01.fbx",
                "Lounge_RealChair", puzzleParent, new Vector3(6.0f, 0f, 4.35f), Quaternion.identity, Vector3.one, isStatic: true);
            AssignPolyHavenMats(realChair, mats["SchoolChair_01"], null);

            var bookshelf = InstantiateFbx("Assets/Environment/External/Models/wooden_bookshelf_worn/wooden_bookshelf_worn.fbx",
                "Lounge_ArchiveBookshelf", puzzleParent, new Vector3(9.45f, 0f, 4.6f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 0.95f, isStatic: true);
            AssignPolyHavenMats(bookshelf, mats["wooden_bookshelf_worn"], null);

            var boxLounge = InstantiateFbx("Assets/Environment/External/Models/cardboard_box_01/cardboard_box_01.fbx",
                "Lounge_StorageBox", puzzleParent, new Vector3(8.55f, 0f, 3.25f), Quaternion.Euler(0f, -24f, 0f), Vector3.one, isStatic: true);
            AssignPolyHavenMats(boxLounge, mats["cardboard_box_01"], null);

            var clipTable = InstantiateFbx("Assets/Environment/External/Models/clipboard/clipboard.fbx",
                "Lounge_MaintenanceClipboard", puzzleParent, new Vector3(5.55f, 0.75f, 5.35f), Quaternion.Euler(0f, 18f, 0f), Vector3.one, isStatic: true);
            AssignPolyHavenMats(clipTable, mats["clipboard"], null);

            PlaceRadiator("Lounge_WindowRadiator", puzzleParent, new Vector3(9.72f, 0f, 6.8f), -90f, mats["RustedMetal"]);
            CreateSubtleWindowFill("Lounge_TwilightWindowFill", puzzleParent, new Vector3(9.1f, 2.1f, 6.8f), 6.2f, 0.25f);

            // Oda tavan floresanları (elektrik gelince titreşerek yanacak)
            AddCeilingFluorescent("Lounge_Fluorescent_West", puzzleParent, new Vector3(4.5f, 3.46f, 6.4f), 0f, mats, poweredFixtures, false, 1.05f);
            AddCeilingFluorescent("Lounge_Fluorescent_East", puzzleParent, new Vector3(7.6f, 3.46f, 6.4f), 0f, mats, poweredFixtures, true, 0.75f);

            // =========================================================================
            // 2. ANA ELEKTRİK PANOSU (Sol-Kuzey: x=3.85, y=1.48, z=9.24, -Z yönüne bakar)
            // =========================================================================
            Vector3 panelPos = new Vector3(3.85f, 1.48f, 9.24f);
            Vector3 safeDropFloorPos = new Vector3(3.85f, 0.05f, 8.52f);

            GameObject panelGo = InstantiateFbx("Assets/Environment/Original/Electrical/ElectricalPanel_Unit.fbx",
                "ElectricalPanel_Station", puzzleParent, panelPos, Quaternion.Euler(0f, 180f, 0f), Vector3.one, isStatic: false);
            foreach (var r in panelGo.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.gameObject.name;
                if (rn.Contains("Hazard")) r.sharedMaterial = mats["PanelHazard"];
                else if (rn.Contains("Copper") || rn.Contains("Busbar") || rn.Contains("DinRail") || rn.Contains("Blade")) r.sharedMaterial = mats["PanelCopper"];
                else if (rn.Contains("GripBar") || rn.Contains("_0")) r.sharedMaterial = mats["PanelRed"];
                else if (rn.Contains("Breaker") || rn.Contains("BaseBlock") || rn.Contains("Latch")) r.sharedMaterial = mats["PanelDark"];
                else r.sharedMaterial = mats["PanelSteel"];
            }
            var panelCol = panelGo.AddComponent<BoxCollider>();
            panelCol.center = new Vector3(0f, 0f, 0.02f);
            panelCol.size = new Vector3(0.72f, 0.94f, 0.26f);

            AudioSource panelAudio = panelGo.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(panelAudio, 1.0f, 12f);

            // =========================================================================
            // 3. ÖZEL FEŞTEK CİHAZI (Başlangıçta panonun iç alt yuvasında durur!)
            // =========================================================================
            Transform festekSpawnAnchor = FindDeep(panelGo.transform, "Festek_Spawn_Anchor");
            GameObject festekGo = InstantiateFbx("Assets/Environment/Original/Festek/Festek_Device.fbx",
                "Festek_CustomDevice", panelGo.transform, new Vector3(-0.11f, -0.25f, 0.08f), Quaternion.identity, Vector3.one, isStatic: false);
            if (festekSpawnAnchor != null)
            {
                festekGo.transform.position = festekSpawnAnchor.position;
            }

            Renderer lod0Rend = null;
            Renderer lod1Rend = null;
            foreach (var r in festekGo.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name.Contains("Button")) r.sharedMaterial = mats["FestekButton"];
                else r.sharedMaterial = mats["Festek"];

                if (r.gameObject.name.Contains("LOD0")) lod0Rend = r;
                else if (r.gameObject.name.Contains("LOD1")) lod1Rend = r;
            }
            if (lod0Rend != null && lod1Rend != null)
            {
                var lodGrp = festekGo.GetComponentInChildren<LODGroup>(true) ?? festekGo.AddComponent<LODGroup>();
                if (lodGrp != null)
                {
                    Renderer btnRend = FindDeep(festekGo.transform, "Festek_Button_Cap")?.GetComponent<Renderer>();
                    var lod0Arr = btnRend != null ? new[] { lod0Rend, btnRend } : new[] { lod0Rend };
                    lodGrp.SetLODs(new[]
                    {
                        new LOD(0.18f, lod0Arr),
                        new LOD(0.015f, new[] { lod1Rend })
                    });
                    lodGrp.RecalculateBounds();
                }
            }

            AudioSource festekAudio = festekGo.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(festekAudio, 0.8f, 12f);

            var festekComp = festekGo.AddComponent<FestekItem>();
            festekComp.Configure(
                festekAudio,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Festek_MetalDropImpact.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Festek_Pickup.wav"),
                safeDropFloorPos);

            var panelInteract = panelGo.AddComponent<ElectricalPanelInteractable>();
            panelInteract.Configure(
                FindDeep(panelGo.transform, "Main_Lever_Pivot"),
                FindDeep(panelGo.transform, "Lever_Hand_Target"),
                festekComp,
                safeDropFloorPos,
                panelAudio,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Panel_LeverPull.wav"));

            // =========================================================================
            // 4. FEŞTEK BAĞLANTI YUVASI & DÜĞMESİ (Orta-Kuzey: x=5.65, y=1.34, z=9.24)
            // =========================================================================
            GameObject socketGo = InstantiateFbx("Assets/Environment/Original/Electrical/FestekSocket_Unit.fbx",
                "FestekSocket_Station", puzzleParent, new Vector3(5.65f, 1.34f, 9.24f), Quaternion.Euler(0f, 180f, 0f), Vector3.one, isStatic: false);
            foreach (var r in socketGo.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.gameObject.name;
                if (rn.Contains("Collar") || rn.Contains("Bolt") || rn.Contains("Bezel") || rn.Contains("Guard"))
                    r.sharedMaterial = mats["PanelCopper"];
                else if (rn.Contains("Activation_Button"))
                    r.sharedMaterial = mats["PanelRed"];
                else if (rn.Contains("StatusLens"))
                    r.sharedMaterial = mats["FluorescentTubeGlass"];
                else if (rn.Contains("Bore"))
                    r.sharedMaterial = mats["PanelDark"];
                else
                    r.sharedMaterial = mats["PanelSteel"];
            }
            var socketCol = socketGo.AddComponent<BoxCollider>();
            socketCol.center = new Vector3(0f, 0.02f, 0.04f);
            socketCol.size = new Vector3(0.44f, 0.54f, 0.26f);

            AudioSource socketAudio = socketGo.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(socketAudio, 0.9f, 12f);

            // =========================================================================
            // 5. BULMACA ALANININ SAĞ TARAFINDAKİ TERK EDİLMİŞ CRT TELEVİZYON (x=7.55, z=8.78)
            // =========================================================================
            var tvCabinet = InstantiateFbx("Assets/Environment/External/Models/painted_wooden_cabinet/painted_wooden_cabinet.fbx",
                "PuzzleRight_TVCabinet", puzzleParent, new Vector3(7.55f, 0f, 8.78f), Quaternion.Euler(0f, -152f, 0f), Vector3.one, isStatic: true);
            AssignPolyHavenMats(tvCabinet, mats["painted_wooden_cabinet"], null);
            var cabCol = tvCabinet.AddComponent<BoxCollider>();
            Bounds cabinetBounds = BoundsIn(tvCabinet.transform);
            cabCol.center = cabinetBounds.center;
            cabCol.size = cabinetBounds.size;

            GameObject tvGo = InstantiateFbx("Assets/Environment/External/Models/television_02/television_02_chapter1.fbx",
                "Abandoned_CRT_Television", puzzleParent, new Vector3(7.55f, cabinetBounds.max.y, 8.78f), Quaternion.Euler(0f, -152f, 0f), Vector3.one * 1.18f, isStatic: false);
            AssignPolyHavenMats(tvGo, mats["television_02"], null);

            var screenRend = FindDeep(tvGo.transform, "CRT_Display_Glass")?.GetComponent<Renderer>();
            if (screenRend == null)
                throw new InvalidOperationException("Television FBX is missing the isolated CRT display mesh.");
            screenRend.shadowCastingMode = ShadowCastingMode.Off;
            screenRend.sharedMaterial = mats["TVScreenOff"];

            // TV ekranından odaya yayılan kontrollü soğuk fosfor ışıması (başlangıçta kapalı!)
            GameObject tvLightGo = new GameObject("TV_Screen_LocalGlow");
            tvLightGo.transform.SetParent(tvGo.transform, false);
            tvLightGo.transform.position = screenRend.bounds.center + tvGo.transform.forward * 0.055f;
            tvLightGo.transform.localRotation = Quaternion.identity;
            Light tvGlow = tvLightGo.AddComponent<Light>();
            tvGlow.type = LightType.Point;
            tvGlow.color = new Color(0.66f, 0.78f, 0.92f);
            tvGlow.range = 4.5f;
            tvGlow.intensity = 0f;
            tvGlow.shadows = LightShadows.None;
            tvGlow.enabled = false;

            AudioSource tvAudio = tvGo.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(tvAudio, 1.1f, 14f);

            var tvCtrl = tvGo.AddComponent<AbandonedTelevisionController>();
            tvCtrl.Configure(
                screenRend, tvGlow,
                mats["TVScreenOff"], mats["TVScreenOn"],
                tvAudio,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_TV_CRTStartup.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_TV_StaticLoop.wav"));

            // Görsel Hikaye Anlatımı: Panodan -> Feştek Yuvasına -> Sağdaki Televizyona uzanan çelik kablo boruları!
            CreateConduitSegment("Conduit_Panel_To_Socket", puzzleParent, new Vector3(4.75f, 2.22f, 9.339f), new Vector3(1.85f, 0.038f, 0.038f), mats["RustedMetal"]);
            CreateConduitSegment("Conduit_Socket_Drop", puzzleParent, new Vector3(5.71f, 1.95f, 9.339f), new Vector3(0.038f, 0.58f, 0.038f), mats["RustedMetal"]);
            CreateConduitSegment("Conduit_Socket_To_TV_Horiz", puzzleParent, new Vector3(6.62f, 1.42f, 9.339f), new Vector3(1.90f, 0.035f, 0.035f), mats["RustedMetal"]);
            CreateConduitSegment("Conduit_Socket_To_TV_Drop", puzzleParent, new Vector3(7.55f, 1.32f, 9.12f), new Vector3(0.032f, 0.032f, 0.42f), mats["RustedMetal"]);

            // =========================================================================
            // 6. MERKEZİ GÜÇ YÖNETİCİSİ & BÖLÜM HEDEF YÖNETİCİSİ
            // =========================================================================
            GameObject powerMgrGo = new GameObject("FacilityPowerManager");
            powerMgrGo.transform.SetParent(sysParent, false);
            powerMgrGo.transform.position = socketGo.transform.position;
            AudioSource relayAudio = powerMgrGo.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(relayAudio, 1.5f, 20f);

            var powerMgr = powerMgrGo.AddComponent<FacilityPowerManager>();
            powerMgr.Configure(
                poweredFixtures,
                tvCtrl,
                relayAudio,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Power_RelayThunk.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Fluorescent_FlickerStart.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Fluorescent_HumLoop.wav"));

            var socketInteract = socketGo.AddComponent<FestekSocketInteractable>();
            Renderer lensRend = FindDeep(socketGo.transform, "Socket_StatusLens")?.GetComponent<Renderer>();
            if (lensRend != null)
            {
                var socketLens = CreateSimpleStandardMat("Mat_Festek_SocketGuide",
                    new Color(0.30f, 0.27f, 0.21f), 0.08f, 0.46f);
                socketLens.EnableKeyword("_EMISSION");
                socketLens.SetColor("_EmissionColor", Color.black);
                EditorUtility.SetDirty(socketLens);
                lensRend.sharedMaterial = socketLens;
            }
            Transform seatAnchor = BuildSocketAnchors(socketGo.transform, out Transform mouthAnchor);
            AddSocketTaskLamp(socketGo.transform, mouthAnchor, GeneralLightingGain);
            socketInteract.ConfigureMouth(mouthAnchor);
            socketInteract.Configure(
                seatAnchor,
                lensRend,
                powerMgr,
                socketAudio,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Festek_SocketInsert.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Festek_ButtonClick.wav"));

            var festekDefinition = CreateFestekInventoryDefinition();
            socketInteract.ConfigureInventoryItem(festekDefinition);
            festekComp.ConfigureInventoryItem(festekDefinition);

            GameObject objMgrGo = new GameObject("ChapterObjectiveManager");
            objMgrGo.transform.SetParent(sysParent, false);
            var objMgr = objMgrGo.AddComponent<ChapterObjectiveManager>();
            Transform playerT = GameObject.Find("Player_Protagonist")?.transform;
            if (playerT != null && playerT.GetComponent<PlayerInventory>() == null)
                playerT.gameObject.AddComponent<PlayerInventory>();
            objMgr.Configure(playerT, mainEntranceDoor, panelGo.transform, socketGo.transform);
            var voice = CreateAudioEmitter(sysParent, "Protagonist_Inner_Voice", Vector3.zero, 1f, 1f, "Dialogue");
            voice.spatialBlend = 0f;
            voice.priority = 35;
            var cue = CreateAudioEmitter(sysParent, "Objective_Cue", Vector3.zero, 1f, 1f, "Music");
            cue.spatialBlend = 0f;
            objMgr.ConfigureCue(cue, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_ObjectiveCue.wav"));
            var intro = UnityEngine.Object.FindAnyObjectByType<SeamlessIntroManager>(FindObjectsInactive.Include);
            var voices = sysParent.gameObject.AddComponent<ChapterDialogue>();
            voices.Configure(
                voice, playerT, mainEntranceDoor != null ? mainEntranceDoor.transform : null, objMgr, intro,
                LoadDialogue("Return", new SubtitleSegment(0.02f, 3.48f, "Tekrardan buradayım, beş yıl sonra.")),
                LoadDialogue("Entrance", new SubtitleSegment(0f, 2.65f, "Burası düşündüğümden daha kötü hâle gelmiş.")),
                LoadDialogue("Inside", new SubtitleSegment(0f, 2.56f, "Hadi ama, elektrik de yokmuş."),
                    new SubtitleSegment(2.74f, 4.30f, "En iyisi panoyu arayayım.")));
            WireChapterFinale(mats, sysParent, tvCtrl, objMgr, voices, playerT);
            BuildDeveloperDestinations(sysParent, playerT);
        }

        private static InventoryItemDefinition CreateFestekInventoryDefinition()
        {
            const string iconPath = "Assets/UI/Inventory_Festek.png";
            if (AssetImporter.GetAtPath(iconPath) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            string path = $"{MAT_DIR}/QuestItem_Festek.asset";
            var definition = AssetDatabase.LoadAssetAtPath<InventoryItemDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<InventoryItemDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }
            definition.Configure("chapter1.festek", "Feştek", "Eski tip devre köprüsü.",
                AssetDatabase.LoadAllAssetsAtPath(iconPath).OfType<Sprite>().FirstOrDefault(),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Environment/Original/Festek/Festek_Device.fbx"),
                HandGripProfile.ForDevice(DeviceGripAction.Carry), true, AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath),
                HandGripProfile.ForDevice(DeviceGripAction.Pocket));
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static DialogueLine LoadDialogue(string id, params SubtitleSegment[] subtitles)
        {
            return new DialogueLine
            {
                id = id,
                clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Chapter1/Dialogue/{id}.wav"),
                subtitles = subtitles
            };
        }

        private static AudioMixer EnsureChapterMixer()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (mixer != null) return mixer;

            // Unity only exposes mixer/group creation through the editor audio controller.
            // Resolve by name because the Unity 6 controller is an internal editor type.
            Type controller = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor.AudioModule");
            if (controller == null)
                controller = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(assembly => assembly.GetType("UnityEditor.Audio.AudioMixerController"))
                    .FirstOrDefault(type => type != null);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                BindingFlags.Instance | BindingFlags.Static;
            var create = controller?.GetMethod("CreateMixerControllerAtPath", flags);
            var createGroup = controller?.GetMethod("CreateNewGroup", flags);
            var attachGroup = controller?.GetMethod("AddChildToParent", flags);
            var masterProperty = controller?.GetProperty("masterGroup", flags);
            if (create == null || createGroup == null || attachGroup == null || masterProperty == null)
            {
                Debug.LogWarning("Chapter I could not create audio mixer groups with this Unity editor version.");
                return null;
            }

            mixer = create.Invoke(null, new object[] { MixerPath }) as AudioMixer;
            if (mixer == null) return null;
            object master = masterProperty.GetValue(mixer);
            foreach (string name in new[] { "Ambience", "Footsteps", "Interactions", "Environment", "Dialogue", "Music" })
            {
                object group = createGroup.Invoke(mixer, new object[] { name, false });
                attachGroup.Invoke(mixer, new[] { group, master });
            }
            EditorUtility.SetDirty((UnityEngine.Object)master);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);
            return AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        }

        private static AudioSource CreateAudioEmitter(Transform parent, string name, Vector3 position,
            float minDistance, float maxDistance, string bus)
        {
            var emitter = new GameObject(name);
            emitter.transform.SetParent(parent, false);
            emitter.transform.localPosition = position;
            var audio = emitter.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(audio, minDistance, maxDistance, bus);
            return audio;
        }

        private static void BuildSpatialAudioZones(Transform audioParent)
        {
            var wind = CreateAudioEmitter(audioParent, "Ambience_Courtyard_Wind", new Vector3(-4f, 2f, -10f), 7f, 34f, "Ambience");
            var distant = CreateAudioEmitter(audioParent, "Ambience_Distant_Street", new Vector3(0f, 1.8f, -23f), 7f, 35f, "Ambience");
            var room = CreateAudioEmitter(audioParent, "Ambience_Course_RoomTone", new Vector3(0f, 1.7f, 9.5f), 8f, 24f, "Ambience");
            var frame = CreateAudioEmitter(audioParent, "Ambience_Window_Frame", new Vector3(-9.8f, 2f, 6.1f), 2f, 20f, "Environment");

            SetAmbienceLoop(wind, "Amb_BlueHour_Wind", 0.55f);
            SetAmbienceLoop(distant, "Amb_Exterior_Distant", 0.32f);
            SetAmbienceLoop(room, "Amb_Interior_RoomTone", 0f);
            var filter = wind.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 16000f;

            audioParent.gameObject.AddComponent<ChapterAmbience>().Configure(
                GameObject.Find("Player_Protagonist")?.transform, wind, distant, room, frame, filter,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Chapter1/SFX_Interior_FrameCreak.wav"));
        }

        private static void SetAmbienceLoop(AudioSource source, string asset, float volume)
        {
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Chapter1/{asset}.wav");
            source.volume = volume;
            source.loop = true;
            source.playOnAwake = true;
        }

        private static void WireFootstepAudio()
        {
            var player = GameObject.Find("Player_Protagonist");
            var controller = player != null ? player.GetComponent<FirstPersonController>() : null;
            if (controller == null) return;

            var existing = player.transform.Find("Player_Footsteps");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var steps = CreateAudioEmitter(player.transform, "Player_Footsteps", new Vector3(0f, 0.16f, 0f), 1f, 7f, "Footsteps");
            steps.spatialBlend = 0.66f;
            var banks = new List<SurfaceFootstepClips>();
            foreach (SurfaceType surface in Enum.GetValues(typeof(SurfaceType)))
            {
                var clips = Directory.GetFiles("Assets/Audio/Chapter1", $"Step_{surface}_*.wav")
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => AssetDatabase.LoadAssetAtPath<AudioClip>(path.Replace('\\', '/')))
                    .Where(clip => clip != null)
                    .ToArray();
                banks.Add(new SurfaceFootstepClips { surface = surface, clips = clips });
            }
            controller.ConfigureSurfaceAudio(steps, banks.ToArray());
        }
        #endregion

        #region Helper Builders
        private static GameObject CreateGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject InstantiateFbx(string assetPath, string instanceName, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, bool isStatic, bool editableHierarchy = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogError($"[Chapter1EnvironmentBuilder] FBX yüklenemedi: {assetPath}");
                return null;
            }
            // Wrapper: placement lives here; the imported FBX root keeps its own
            // importer-baked axis conversion (-90° X) and unit scale (e.g. 100x for cm FBX).
            var wrapper = new GameObject(instanceName);
            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = pos;
            wrapper.transform.localRotation = rot;
            wrapper.transform.localScale = scale;

            var inst = editableHierarchy ? UnityEngine.Object.Instantiate(prefab) : (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (editableHierarchy && PrefabUtility.IsPartOfPrefabInstance(inst))
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = instanceName + "_Model";
            inst.transform.SetParent(wrapper.transform, false);
            // The FBX importer can apply file units on the mesh or the imported root.
            // Compare the assembled model in wrapper space before the scene placement scale.
            var nominal = BoundsIn(wrapper.transform);
            float importedSpan = LongestSide(nominal.size);
            float authoredSpan = AuthoredModelSpan(Path.GetFileNameWithoutExtension(assetPath));
            if (importedSpan <= 0.0001f || authoredSpan <= 0f)
                throw new InvalidOperationException($"Missing metre calibration for {assetPath} ({nominal.size}).");
            float correction = authoredSpan / importedSpan;
            if (Mathf.Abs(correction - 1f) > 0.015f)
            {
                inst.transform.localScale *= correction;
                inst.transform.localPosition *= correction;
                Debug.Log($"[Chapter I geometry] {instanceName}: {importedSpan:F3} m -> {authoredSpan:F3} m");
            }
            float corrected = LongestSide(BoundsIn(wrapper.transform).size);
            if (Mathf.Abs(corrected - authoredSpan) > authoredSpan * 0.025f ||
                BoundsIn(wrapper.transform).center.magnitude > Mathf.Max(1.2f, authoredSpan))
                throw new InvalidOperationException($"Unity geometry bounds failed for {instanceName}: {corrected:F3} m.");


            if (isStatic)
            {
                foreach (var t in wrapper.GetComponentsInChildren<Transform>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
                }
            }
            return wrapper;
        }

        internal static Bounds BoundsIn(Transform root)
        {
            var worldToRoot = root.worldToLocalMatrix;
            var result = new Bounds();
            bool found = false;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var meshBounds = filter.sharedMesh.bounds;
                Matrix4x4 toRoot = worldToRoot * renderer.localToWorldMatrix;
                Vector3 center = toRoot.MultiplyPoint3x4(meshBounds.center);
                Vector3 x = toRoot.MultiplyVector(Vector3.right * meshBounds.extents.x);
                Vector3 y = toRoot.MultiplyVector(Vector3.up * meshBounds.extents.y);
                Vector3 z = toRoot.MultiplyVector(Vector3.forward * meshBounds.extents.z);
                Vector3 extent = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                    Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
                if (!found) result = new Bounds(center, extent * 2f);
                else
                {
                    result.Encapsulate(center - extent);
                    result.Encapsulate(center + extent);
                }
                found = true;
            }
            return result;
        }

        private static float LongestSide(Vector3 size) => Mathf.Max(size.x, Mathf.Max(size.y, size.z));

        // Longest axis in metres, measured from the source meshes in Blender 4.3.
        private static float AuthoredModelSpan(string name) => name switch
        {
            "GraphiteSedan" => 4.8399f,
            "HarputCourse_Sign" => 3.5650f,
            "SchoolEntrance_DetailedDoor" => 2.8400f,
            "Whiteboard_Classroom" => 2.4200f,
            "vintage_cabinet_01" => 2.2351f,
            "weed_plant_02" => 2.1253f,
            "wooden_bookshelf_worn" => 2.0634f,
            "metal_office_desk" => 2.0000f,
            "Security_Console" => 0.922f,
            "fern_02" => 1.9725f,
            "metal_trash_can" => 1.8469f,
            "WoodenTable_01" => 1.7996f,
            "Sofa_01" => 1.5715f,
            "ElectricalPanel_Unit" => 1.5200f,
            "Radiator_CastIron" => 1.2890f,
            "painted_wooden_cabinet" => 1.1947f,
            "office_notepads" => 1.1028f,
            "SchoolChair_01" => 1.0060f,
            "painted_wooden_chair_01" => 0.9565f,
            "mounted_fluorescent_lights" => 0.9122f,
            "SchoolDesk_01" => 0.8826f,
            "desk_lamp_arm_01" => 0.8790f,
            "FestekSocket_Unit" => 0.7800f,
            "Classroom_Service_Door" => 2.190f,
            "Elevator_Cab" => 2.605f,
            "Elevator_Leaf" => 2.370f,
            "binder_notebook" => 0.5840f,
            "book_encyclopedia_set_01" => 0.5513f,
            "cardboard_box_01" => 0.5159f,
            "industrial_wall_lamp" => 0.4299f,
            "television_02_chapter1" => 0.4114f,
            "clipboard" => 0.3366f,
            "wall_clock" => 0.3205f,
            "Festek_Device" => 0.2182f,
            "Service_Flashlight" => .2390f,
            _ => 0f
        };

        private static void AssignPolyHavenMats(GameObject root, Material mainMat, Material glassMat)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    bool isGlassSlot = (shared[i] != null && shared[i].name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0) || (i == 1 && glassMat != null);
                    shared[i] = (isGlassSlot && glassMat != null) ? glassMat : mainMat;
                }
                r.sharedMaterials = shared;
            }
        }

        private static void AssignWhiteboardMats(GameObject root, Material surfaceMat, Material frameMat)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = r.gameObject.name.Contains("Surface") ? surfaceMat : frameMat;
            }
        }

        private static void AddCeilingFluorescent(
            string name, Transform parent, Vector3 pos, float yaw,
            Dictionary<string, Material> mats, List<FacilityLightFixture> list,
            bool brokenDim, float intensity)
        {
            var fixGo = InstantiateFbx("Assets/Environment/External/Models/mounted_fluorescent_lights/mounted_fluorescent_lights.fbx",
                name, parent, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one, isStatic: true);
            if (fixGo == null) return;

            AssignPolyHavenMats(fixGo, mats["mounted_fluorescent_lights"], mats["FluorescentTubeGlass"]);
            Renderer rend = fixGo.GetComponentInChildren<Renderer>();

            var lightGo = new GameObject(name + "_Practical");
            lightGo.transform.SetParent(fixGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            var pt = lightGo.AddComponent<Light>();
            AimPracticalAtFloor(pt, 108f, 57f);
            pt.color = new Color(0.84f, 0.91f, 0.94f);
            pt.range = 6.8f;
            pt.intensity = 0f;
            pt.shadows = LightShadows.None; // Mobil GPU dostu (gölge el fenerinde!)
            pt.enabled = false;

            var humSrc = fixGo.AddComponent<AudioSource>();
            ConfigureSpatialAudioSource(humSrc, 1.2f, 9.5f, "Environment");

            list.Add(new FacilityLightFixture
            {
                fixtureRenderer = rend,
                emissiveMaterialIndex = 1,
                pointOrSpotLight = pt,
                targetIntensity = intensity * 1.04f * GeneralLightingGain,
                emissionColor = new Color(0.80f, 0.90f, 0.94f) * 1.35f,
                brokenStaysDim = brokenDim,
                ballastAudioSource = humSrc
            });
        }

        private static void PlaceRadiator(string name, Transform parent, Vector3 pos, float yaw, Material ironMat)
        {
            var rad = InstantiateFbx("Assets/Environment/Original/Props/Radiator_CastIron.fbx",
                name, parent, pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one, isStatic: true);
            if (rad == null) return;
            foreach (var r in rad.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = ironMat;
        }

        private static void PlaceWallPoster(string name, Transform parent, Vector3 pos, float yaw, Material posterMat, Vector2 size = default)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = Quaternion.Euler(0f, yaw + 180f, 0f);
            q.transform.localScale = size == default ? new Vector3(0.62f, 0.88f, 1f) : new Vector3(size.x, size.y, 1f);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = posterMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(q, StaticEditorFlags.BatchingStatic);
        }

        private static void CreateConduitSegment(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        private static void CreateSubtleWindowFill(string name, Transform parent, Vector3 pos, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.36f, 0.46f, 0.68f);
            l.range = range;
            l.intensity = 0f;
            l.enabled = false;
            l.shadows = LightShadows.None;
        }

        private static void CreateReflectionProbe(string name, Transform parent, Vector3 pos, Vector3 size, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var rp = go.AddComponent<ReflectionProbe>();
            rp.mode = ReflectionProbeMode.Realtime;
            rp.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            rp.resolution = 64;
            rp.size = size;
            rp.intensity = intensity;
            rp.boxProjection = true;
        }

        private static void ConfigureSpatialAudioSource(AudioSource src, float minDist, float maxDist, string bus = "Interactions")
        {
            if (src == null) return;
            src.playOnAwake = false;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDist;
            src.maxDistance = maxDist;
            src.dopplerLevel = 0f;
            if (chapterMixer != null)
                src.outputAudioMixerGroup = chapterMixer.FindMatchingGroups("Master/" + bus).FirstOrDefault();
        }

        private static void DisableOrMuteLight(string objName, bool enabled, float intensity)
        {
            var go = GameObject.Find(objName);
            if (go == null) return;
            var l = go.GetComponent<Light>();
            if (l != null)
            {
                l.enabled = enabled;
                l.intensity = intensity;
                l.shadows = LightShadows.None;
            }
        }

        private static void HidePrimitiveRenderers(params string[] names)
        {
            foreach (string n in names)
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
            }
        }

        private static void DisableObjectCompletely(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) go.SetActive(false);
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (string.Equals(c.name, name, StringComparison.OrdinalIgnoreCase)) return c;
                var sub = FindDeep(c, name);
                if (sub != null) return sub;
            }
            return null;
        }
        #endregion
    }
}
