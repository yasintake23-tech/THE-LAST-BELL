using System;
using System.Collections.Generic;
using System.Linq;
using TheLastBell.Cinematics;
using TheLastBell.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastBell.Editor
{
    public static partial class Chapter1EnvironmentBuilder
    {
        private const string MatenAudioPath = "Assets/Audio/Chapter2/Maten/";
        private static readonly Vector3 MatenScannerFeet = new(0f, .025f, 7.72f);

        private static MatenFirstContact BuildMatenFirstContact(Transform hall, Dictionary<string, Material> mats,
            MatenLighting lighting, ChapterDialogue dialogue, ChapterObjectiveManager objectives)
        {
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(MatenAudioPath + "FirstContact.json");
            var script = data == null ? null : JsonUtility.FromJson<MatenFirstContact.Script>(data.text);
            if (script?.lines?.Length != MatenFirstContact.TotalLines)
                throw new InvalidOperationException("The MATEN First Contact script is missing or incomplete.");
            foreach (var line in script.lines)
            {
                var studio = AssetDatabase.LoadAssetAtPath<AudioClip>(MatenAudioPath + "Professional/" + line.id + ".wav");
                line.temporary = studio == null;
                line.clip = studio ?? AssetDatabase.LoadAssetAtPath<AudioClip>(MatenAudioPath + "Temporary/" + line.id + ".ogg");
                if (line.clip == null) throw new InvalidOperationException("Missing MATEN recording " + line.id);
            }

            Transform actor = GameObject.FindWithTag("Player")?.transform;
            if (actor == null) throw new InvalidOperationException("The MATEN sequence requires the player voice mount.");
            var previousVoice = actor.Find("Maten_Player_Voice");
            if (previousVoice != null) UnityEngine.Object.DestroyImmediate(previousVoice.gameObject);
            var playerVoice = CreateAudioEmitter(actor, "Maten_Player_Voice", new Vector3(0,1.55f,.10f), .9f, 5f, "Dialogue");
            playerVoice.spatialBlend = .12f;
            playerVoice.dopplerLevel = 0f;

            Material steel = mats["PanelSteel"], shadow = mats["PanelDark"], aged = mats["RustedMetal"];
            Vector3 mount = new(MatenScannerFeet.x, 5.22f, MatenScannerFeet.z);
            Transform body = MakeMarker(hall, "MATEN_Scanner_Ceiling_Chassis", mount);
            BuildDetail("Recessed_Equipment_Back", body, new Vector3(0,.13f,0), new Vector3(1.65f,.16f,1.11f), shadow);
            foreach (int side in new[] {-1, 1})
            {
                BuildDetail("Welded_Hatch_Frame", body, new Vector3(side*.79f,.025f,0), new Vector3(.105f,.18f,1.12f), aged);
                BuildDetail("Bearing_Carrier", body, new Vector3(side*.64f,.042f,0), new Vector3(.17f,.11f,1.02f), steel);
                BuildDetail("Ceiling_Anchor_Plate", body, new Vector3(side*.67f,.14f,0), new Vector3(.23f,.044f,1.22f), aged);
                BuildDetail("Inlet_Vent_Grille", body, new Vector3(0,.065f,side*.53f), new Vector3(1.44f,.12f,.09f), shadow);
                Pipe(body, "Shielded_Bearing_Pin", new Vector3(side*.68f,-.025f,-.53f), new Vector3(side*.68f,-.025f,.53f), .044f, aged);
                for (int i = 0; i < 3; i++)
                    Pipe(body, "Chassis_Captive_Bolt", new Vector3(side*.80f,-.077f,(i-1)*.44f),
                        new Vector3(side*.80f,-.038f,(i-1)*.44f), .025f, steel);
            }
            Pipe(hall, "Scanner_Ceiling_Power_Conduit", mount + new Vector3(.78f,.101f,0),
                mount + new Vector3(4.55f,.101f,0), .035f, aged);
            BuildDetail("Scanner_Feeder_Junction", hall, mount + new Vector3(4.52f,.098f,0),
                new Vector3(.33f,.105f,.23f), steel);

            Transform left = Hatch(-1), right = Hatch(1);
            Transform optic = MakeMarker(body, "MATEN_Optical_Carriage", Vector3.up * .065f);
            BuildDetail("Optical_Carriage_Crosshead", optic, new Vector3(0,.107f,0), new Vector3(.73f,.075f,.62f), steel);
            for (int side = -1; side <= 1; side += 2)
            {
                Pipe(body, "Optical_Guide_Rod", new Vector3(side*.39f,.13f,0), new Vector3(side*.39f,-.035f,0), .037f, aged);
                Pipe(optic, "Slide_Sleeve", new Vector3(side*.39f,.064f,0), new Vector3(side*.39f,.144f,0), .059f, shadow);
            }
            Pipe(optic, "Cast_Optical_Head", Vector3.up*.095f, Vector3.down*.026f, .32f, steel);
            Pipe(optic, "Lens_Retaining_Ring", Vector3.down*.017f, Vector3.down*.063f, .278f, aged);
            Pipe(optic, "Polarizer_Mount", Vector3.down*.059f, Vector3.down*.084f, .228f, shadow);
            var glass = CreateSimpleStandardMat("Maten_Scanner_Optical_Glass", new Color(.048f,.28f,.162f),
                .32f, .89f, new Color(.055f,.39f,.172f));
            Pipe(optic, "Emerald_Optical_Lens", Vector3.down*.081f, Vector3.down*.099f, .196f, glass);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                Vector3 arm = new(Mathf.Cos(angle)*.252f, 0, Mathf.Sin(angle)*.252f);
                Pipe(optic,"Lens_Captive_Bolt",arm+Vector3.down*.057f,arm+Vector3.down*.071f,.014f,steel);
            }
            SetMoving(optic);
            var light = CreateFinaleLight(optic, "MATEN_Optical_Beam", Vector3.down*.107f,
                new Color(.15f,1f,.46f), 0f, 7.4f);
            AimPracticalAtFloor(light, 31f, 16f);
            light.shadows = LightShadows.Soft;
            light.shadowResolution = LightShadowResolution.Low;
            light.shadowNearPlane = .06f;
            light.enabled = false;
            var dust = AddScannerDust(light.transform);

            Transform feet = MakeMarker(hall, "MATEN_Scan_Stand", MatenScannerFeet);
            var gaze = MakeMarker(feet, "MATEN_Scan_Eye_Line", new Vector3(0,1.54f,0));
            var ambient = hall.GetComponentsInChildren<AudioSource>(true)
                .Where(source => source.loop && source.transform.parent == hall).ToArray();
            var motor = CreateAudioEmitter(body, "MATEN_Scanner_Motor", Vector3.zero, 1.65f, 12f, "Interactions");
            var speakers = new[] { Speaker(-1), Speaker(1) };
            var contact = hall.gameObject.AddComponent<MatenFirstContact>();
            contact.Configure(script.lines, lighting, dialogue, objectives, actor, playerVoice, speakers, ambient,
                feet, gaze, left, right, optic, light, dust, motor, FinaleAudio("Finale/Cab_Lock_Bolt"),
                AssetDatabase.LoadAssetAtPath<AudioClip>(MatenAudioPath + "Scanner_Tone.ogg"));
            return contact;

            Transform Hatch(int side)
            {
                var hinge = MakeMarker(body, side < 0 ? "Left_Hatch_Hinge" : "Right_Hatch_Hinge", new Vector3(side*.67f,-.052f,0));
                float offset = -side*.335f;
                BuildDetail("Folded_Steel_Hatch_Leaf", hinge, new Vector3(offset,0,0), new Vector3(.658f,.055f,1.03f), steel);
                foreach (float z in new[] {-.39f,0f,.39f})
                    BuildDetail("Pressed_Stiffener", hinge, new Vector3(offset,.039f,z), new Vector3(.60f,.034f,.054f), aged);
                SetMoving(hinge);
                return hinge;
            }

            AudioSource Speaker(int side)
            {
                // Mounted against the inner face of the existing columns.
                var enclosure = MakeMarker(hall, "MATEN_Reception_PA_" + (side < 0 ? "West" : "East"),
                    new Vector3(side*7.34f,3.69f,10.18f), side*90f);
                BuildDetail("Column_Steel_Mount", enclosure, new Vector3(0,0,.035f), new Vector3(.52f,.29f,.09f), aged);
                BuildDetail("Cast_Speaker_Baffle", enclosure, new Vector3(0,0,-.067f), new Vector3(.48f,.275f,.18f), steel);
                BuildDetail("Recessed_Acoustic_Grille", enclosure,new Vector3(0,0,-.167f),new Vector3(.42f,.206f,.017f),shadow);
                for (int i = 0; i < 6; i++)
                    BuildDetail("Stamped_Speaker_Grille_Slat", enclosure, new Vector3(0,-.087f+i*.0348f,-.178f),
                        new Vector3(.398f,.011f,.011f),aged);
                Pipe(enclosure, "PA_Shielded_Conduit", new Vector3(.167f,.133f,.022f), new Vector3(.167f,1.67f,.022f), .021f, aged);
                AudioSource emitter = CreateAudioEmitter(enclosure, "MATEN_PA_Acoustic_Centre", new Vector3(0,0,-.191f), 4.2f, 22f, "Dialogue");
                emitter.dopplerLevel = 0f;
                emitter.rolloffMode = AudioRolloffMode.Linear;
                emitter.minDistance = 4.2f;
                emitter.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 135f;
                emitter.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 5350f;
                var echo = emitter.gameObject.AddComponent<AudioEchoFilter>();
                echo.delay = 58f; echo.decayRatio = .22f; echo.dryMix = .97f; echo.wetMix = .075f;
                return emitter;
            }
        }

        private static ParticleSystem AddScannerDust(Transform lens)
        {
            var go = CreateGroup("MATEN_Scan_Lit_Dust", lens);
            var dust = go.AddComponent<ParticleSystem>();
            var main = dust.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.1f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.06f, .13f);
            main.startSize = new ParticleSystem.MinMaxCurve(.009f, .026f);
            main.maxParticles = 43;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.ConeVolume;
            shape.radius = .08f; shape.angle = 11f; shape.length = 4.2f;
            var emission = dust.emission; emission.rateOverTime = 10f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            const string path = MAT_DIR + "/Maten_Scanner_Dust.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/FacilityLocalizedHaze.shader");
                if (shader == null) throw new InvalidOperationException("Missing scanner dust shader.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Dust", 1f);
            material.SetColor("_Tint", new Color(.12f,.32f,.19f));
            EditorUtility.SetDirty(material);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return dust;
        }
    }
}
