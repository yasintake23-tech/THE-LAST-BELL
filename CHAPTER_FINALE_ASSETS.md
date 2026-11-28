# Chapter I finale and Chapter II opening assets

| Asset | Provenance | Changes and destination |
|---|---|---|
| CRT video | User-provided `gemini_generated_video_27727e4a.mp4` in `sesler ve görüntüler.zip`, supplied for this project | Byte-identical copy in `Assets/StreamingAssets/Chapter1_Television.mp4`. H.264/AAC, 1280 × 720, 20.032 s. |
| Four Turkish voice recordings | User-provided MP3s in `sesler ve görüntüler.zip`, supplied for this project | Decoded to PCM WAV using FFmpeg with original timing and level. `Assets/Audio/Chapter1/Dialogue/{TV_Reaction,Corridor_Return,Elevator_Approach,Elevator_Inside}.wav`. |
| Elevator cab and doors | Original Blender model authored for THE LAST BELL | Exported to `Assets/Environment/Original/Elevator/Elevator_{Cab,Leaf}.fbx`. Existing game material library reused. |
| Eyelids, CRT effects, vent gas texture and shader | Original effects authored for THE LAST BELL | `Assets/Environment/Original/Elevator`. |
| Awakening ceiling fixtures, finishes and props | Reused from the existing project. The Poly Haven `mounted_fluorescent_lights` model and ambientCG concrete, plaster and floor materials are CC0. | See [Chapter I asset provenance](CHAPTER1_MILESTONE_ASSETS.md). |
| Collapse and get-up motion | Existing project assets `Fall_Forward_V2.fbx` and `Get_Up_V2.fbx` | Reused through the existing Humanoid avatar during the final sequence. |
| `Original_Descent_Score.wav` | Original score composed for THE LAST BELL, no samples from external music | `Assets/Audio/Chapter1/Finale`. |

New Foley edits use the project's previously documented CC0 recordings. The original sources, authors and licenses are in [AUDIO_PROVENANCE.json](AUDIO_PROVENANCE.json).

| Edit in `Assets/Audio/Chapter1/Finale` | Inputs and processing |
|---|---|
| `Elevator_Slam.wav` | Heavy door close, handle latch and Feştek impact. Varispeed, decay envelopes and layered transients. |
| `Shaft_Descent.wav` | Heavy hinge opening, distant exterior and relay thunks. Varispeed, band limiting, modulation and timed transients. |
| `Vent_Hiss.wav` | Evening wind and original filtered noise. Built as a short vent envelope. |
| `Distressed_Breath_Foley.wav` | Evening-wind recording and original filtered noise shaped into breath pulses. |
| `Dragging_Floor.wav` | Soil footsteps, frame creaks and wind. Varispeed, filters and intermittent friction envelopes. |
| `Collapse_Impact.wav` | Concrete footstep and frame creak, slowed and combined. |

## Elevator and interaction audio revision

These project edits use the existing CC0 recordings documented in [AUDIO_PROVENANCE.json](AUDIO_PROVENANCE.json). The emergency signal also includes an original oscillator tone. No new external recordings or music were imported.

| Runtime asset | Source material and edits |
|---|---|
| `Shaft_Failure_Mix.wav` | Exterior machinery ambience, hinge and frame sounds, relay, metal footsteps and Feştek impact. Filtered rumble, irregular impacts, shaft reflections and an abrupt mechanical stop over 6.65 seconds. |
| `Drag_Long_Corridor.wav` | Existing room tone, soil and tile footstep recordings, frame creaks and wind. Layered floor friction, distant reflections, breath-like envelopes and low-pass fade over 25.25 seconds. |
| `Cab_Emergency_Alarm.wav` | Original industrial alarm tone combined with filtered fluorescent hum and the existing electrical relay click. |
| `Torch_Click_On.wav`, `Torch_Click_Off.wav` | Distinct edits of the existing CC0 latch recording, with separate pitch and tail. |
| `Lock_Rattle.wav` | Existing latch and metal impact recordings cut into a short locked-handle attempt. |

The longer dragging corridor reuses the documented CC0 fluorescent model and building materials. The two permanently locked doors use the project's original classroom door model. The [Blender alignment contact sheet](Docs/FestekSocketAlignmentBlender.jpg) shows the original Feştek and socket meshes used to check the axis and insertion markers.

## Final cinematic audio and smoke revision

The elevator now uses the recorded-source mixes below. These are 32 kHz mono edits from Freesound's HQ previews. The listed sources publish their recordings under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The chapter's supplied dialogue and CRT footage retain their original assets.

| Runtime asset under `Assets/Audio/Chapter1/Finale` | Recorded source and edit |
|---|---|
| `Cab_Door_Shut.wav` | [Elevator door closing by LukaCafuka](https://freesound.org/s/843022/), [door ground floor by mariiao2](https://freesound.org/s/232804/), and [Metal door in MU 1 by bsumusictech](https://freesound.org/s/83507/). Laid out as travel, strike and cab resonance. |
| `Cab_Lock_Bolt.wav` and `Cab_Motor_Fault.wav` | [Lift-door hardware by LukaCafuka](https://freesound.org/s/843022/), [workshop steel by CHallSmith](https://freesound.org/s/870791/), [moving lift scrape by vestibule-door](https://freesound.org/s/669706/), and [steel door impact by bsumusictech](https://freesound.org/s/83507/). Short mechanical transients placed after the doors meet. |
| `Cab_Recorded_Warning.wav` | [Factory Warning Buzzer by qubodup](https://freesound.org/s/832414/). Recorded bridge-crane warning cut into pulses with a short room response. |
| `Cab_Vent_Discharge.wav` | [Pressure valve by Sadiquecat](https://freesound.org/s/879471/). Two filtered pressure-release excerpts with separate onset and decay. |
| `Cab_Distress_Breath.wav` | [Man holds breath, gasp by morganveilleux](https://freesound.org/s/389996/) and [Breathless Panting by Drkvixn91](https://freesound.org/s/317477/). Crossfaded breath with escalating dynamics. |
| `Cab_Torch_Impact.wav` and `Cab_Body_Landing.wav` | [Workshop steel by CHallSmith](https://freesound.org/s/870791/), [woven-fabric friction by AlienXXX](https://freesound.org/s/808593/) and [Grab1 by sound_and_fury](https://freesound.org/s/652661/). Separate casing impact and clothed-body landing edits. |
| `Shaft_Recorded_Descent.wav` | [Recorded parking-garage lift by JoanCalsina](https://freesound.org/s/867596/), [moving lift scrape by vestibule-door](https://freesound.org/s/669706/), [steel door impact by bsumusictech](https://freesound.org/s/83507/) and [workshop steel by CHallSmith](https://freesound.org/s/870791/). A 6.65 s mechanical edit with increasing friction and a final stop. |
| `Shaft_Orchestral_Tension.wav` | [Orchestral Suspense Loop 1 by awrmacd](https://freesound.org/s/387223/). 6.65 s cue excerpt with a rise and tail matched to the mechanical edit. |
| `Drag_Textile_Concrete.wav` | [Heavy cloth by CHallSmith](https://freesound.org/s/870604/), [woven friction by AlienXXX](https://freesound.org/s/808593/), [breathing by giddster](https://freesound.org/s/336530/) and [lift room tone by JoanCalsina](https://freesound.org/s/867596/). Non-looping 25.1 s cut with varied contact, breath and a muffled last interval. |
| `Gas_Opacity.png` | Original procedural density texture authored for the project. The Android texture keeps the RGBA channel intact and the Built-in particle shader adds a transparent radial guard and camera fade. |

[Blender contact sheet](Docs/FinalInteractionBlenderReview.jpg) shows the revised grip library and three original locomotion clip frames remapped to the protagonist rig. It is an offline reference for geometry and posing.

## Chapter II security station

| Asset | Source and use |
|---|---|
| Security console and keyboard | Original beveled Blender model for THE LAST BELL, exported as `Assets/Environment/Original/Terminal/Security_Console.fbx`. The screen is a physical world-space display. The enclosure, keys and fasteners use existing project materials. |
| Digital Feştek | Original projection rendered in Blender from the project's existing `Festek_Device.fbx`. The screen uses this projection while the same physical inventory item stays docked. |
| Workbench | [Metal Office Desk by Poly Haven](https://polyhaven.com/a/metal_office_desk), [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Existing model and PBR maps, resized and placed in the awakening room. |
| Dock hardware and Level 1 door | Project-original Feştek socket and elevator steel leaf meshes, with a new frame, cabling, controller and short enclosed threshold. |
| Terminal sound and colored notes | Original additive synthesis for this project. Four distinct harmonic voicings, menu feedback, scanning, authorization and rejection cues. The station and mechanism also reuse the documented CC0 room tone, socket contact, latch and door recordings from Chapter I. |

[Blender workstation previews](Docs/ChapterTwoTerminalBlender.jpg) show the actual console and desk models. The interactive screen, gameplay camera and lighting are evaluated separately in Unity.
