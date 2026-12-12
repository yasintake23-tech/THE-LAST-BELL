# Quality Overhaul V2.1 — baseline and evidence index

Baseline 1bb0aa20cdf6294eb7e297d84a9abc99f960f23b. This is a source map in progress. See QUALITY_OVERHAUL_V2_PROGRESS.md for status. The master scenario (Google Doc 1UzvL_ERAxfyclXYRSIUT-NHOuSum__8TGtOoF6Q8WEg) ends at the window and eye closure. Retain the shipped white card and current route handshake per owner. No continuation.

## Reproduction and binding audit

Unity 6000.6.7f1, ProjectSettings/ProjectVersion.txt. GraphicsSettings.asset m_CustomRenderPipeline is null. Assets/Editor/AndroidBuildHelper.cs:87–88,103–104 runs animation setup then chapter setup for validation and build. Android IL2CPP/ARM64 at 333,339. Independent Tools/VisualQA/VisualQABuild.cs calls Inventory after opening the rebuilt AbandonedSchool scene and before injecting the runner. Inspect qa-output/bindings.tsv in the independent Actions artifact. Match hierarchy by name AND sibling index including inactive sectors. Match script field paths to their targets and mesh paths to materials on the same object. Missing scripts, broken serialized references and unassigned meshes need review. Null optional fields are omitted. Runtime additions and Resources lookups need separate play evidence. No assumption that a generated asset is bound just because it exists.

A01 Assets/Editor/ProtagonistAnimationSetup.cs:118,122,135,143,151,165–177,268–303,496,783–905. Checked-in controller has one layer and disabled IK, no tracked Resources/AnimationLibraryRegistry.asset. Compare emitted Registry, Animator, layer and clip rows against seven generated layers, four masks, right/left arm, head and full override IK, avatar, turn clips and root-motion owner before modifying shared code.
A02 Assets/Scripts/Interaction/FestekSocketInteractable.cs:23,45,345,370–372,629,663. Protected turn 90°, regrasp .24 s, raise .69 s, preseat .28 s, insert .50 s, recovery .34 s. Capture grip and endpoint callbacks separately at each type.
A03–04 Distinguish physical pickup contacts from ordinary doors. Interaction/DoorInteractable.cs:102,170 enters player contact before hinge motion. Inspect PlayerInteractor acquisition, lock checks, leaf colliders and camera, plus InteractionRuntimeChecks and VerificationSuite before changing this path.

## Zone evidence queue

Paths relative to Assets/Scripts. Each row is a capture target, not a test result.

| ID | Entry points | Visual and state comparison |
|---|---|---|
| S01 | UI/MenuVideoBackground.cs:243, Cinematics/OpeningCinematicManager.cs:113,144,454 | First readable frame, skip and handoff, exterior signage and flashlight |
| S02 | Interaction/DoorInteraction.cs:13, Gameplay/FacilityPowerManager.cs:30 | Door hierarchy and socket rejection, lever to power |
| S03 | Cinematics/ChapterFinale.cs:306 | Travel, gas, impact and ground pose continuity |
| S04 | Interaction/FestekSocketInteractable.cs:345,629 | Security clearance and pickup ownership |
| S05 | Interaction/FacilityLift.cs:271, Interaction/FacilityMascot.cs:7 | Singing performance and lift displacement, keep approved light |
| S06 | Interaction/HattesTerminal.cs:10 | Reception power, report, administrator access |
| S07 | Gameplay/ClassroomRoute.cs:121 | Keycard, recovered torch and authorization |
| S08 | Cinematics/ClassroomChase.cs:253,328 | Ambush, kick, pursuit and locker exit |
| S09 | Interaction/HattesTerminal.Maten.cs:8, Gameplay/MatenActivation.cs:3, Cinematics/MatenFirstContact.cs:120,250 | Lock at 70%, restore on exit, scan, conversation |
| S10 | Cinematics/ForgottenTransit.cs:101,309,320 | Lamp crossfade and checkpoint restore |
| S11 | Gameplay/MetroExpansion.cs:602,934, Gameplay/MetroProgress.cs:5,16 | Room gates, fixture persistence and prerequisites |
| S12 | Gameplay/MetroCable.cs:7, Gameplay/MetroExpansion.cs:613 | Cable grip and insertion, fuse recovery and measured wheel contact |
| S13 | Gameplay/MetroJourney.cs:101,117,221 | Departure, rail motion, strike plane, eye closure, restore prior sectors |

## AU01 file baseline

ffprobe -v error -select_streams a:0 -show_entries stream=codec_name,channels,sample_rate -of csv=p=0 on each WAV/OGG/MP3 under Assets. 210 readable headers. Mono Vorbis 24/32/44.1 kHz = 93/2/1, stereo Vorbis 44.1 = 1. Mono PCM16 24/32/44.1 = 5/76/13, stereo PCM16 44.1 = 18. Stereo MP3 44.1 = 1. No playback, loudness, clipping or cue timing conclusion from headers.

## V01 art direction and inspection targets

Keep Harput signage and the approved palette. The following are comparison criteria, not verified results. Reuse existing fixture families, worn finishes and built-in shading. Keep a single visual priority per view. Do not tile conspicuous stains across adjacent bays, use props as punctuation at work points, and inspect placement and collision before changing dressing.

| Zone | Material, light and focus | Cost constraint |
|---|---|---|
| S01 | Cold wet asphalt, irregular specular patches, cloudy silhouette. Frame the entrance along pale walkway slabs. | Existing rain and reflection setup, no extra full-screen layer |
| S02 | Chipped institutional paint, warm joinery, electrical hardware. Let the torch pick out the lever and socket indicators. | No extra door geometry or fill |
| S03 | Worn steel sill, dark rubber, lit ceiling apertures revealed from below. | Keep masked lighting changes local to the trap and drag |
| S04 | Cool utility concrete, insulated cable, matte housings. Use security status as focal point. | Share service practicals, leave unpowered surfaces dark |
| S05 | Retain singing lift exposure and mascot contrast. | No new effects in the cabin |
| S06 | Reception workstation green, administration paint, brushed workshop metal. Separate CRT glass highlights from printed documents. | No duplicate monitor lights |
| S07–08 | School desks and lockers, scuffed corridors, restrained emergency indicators. Keep Tıfas silhouette clear against wall. | Use sector visibility and current torch |
| S09 | Emerald optical assembly over reception, dry ceiling metal. Return to powered reception after scan. | Reuse powered fixture budget |
| S10 | Alternating service bays, neutral overhead guides, worn path. Keep the next lamp dominant. | Adjacent transition only |
| S11 | Private transit hall with cooler steel, concrete and a low-saturation green portal cue. Distinguish CRT, generator, three breakers, route rack. | Six persistent housings, only changing lenses need property updates |
| S12 | Dark rubber grip and metal contacts, safety labels and hydraulic assembly. Keep contact silhouettes unobstructed. | No additional lighting for hand shots |
| S13 | Rail sparks and exterior motion behind glass. Existing carriage practical and flashlight pick out the head and knuckles. | Bounded tunnel pool and no new window fill |

V02 clothing. AbandonedSchool.unity references M_Protagonist_Top and Bottom directly. Existing jacket/pants Ergates 1K RGBA masks have mean alpha 107.49/111.40 of 255. Their Standard _GlossMapScale of 0.4 now follows the previous Metro-only finish throughout the scene. This means mean smoothness input about 0.169/0.175, not a measurement of screen brightness. Linear data maps retain red metallic and alpha smoothness. Keep normal maps and original albedos as-is. Check in exterior sky, overhead, hand flashlight and cinematic fall.

## P02 retirement boundary

Chapter1EnvironmentBuilder.Transit.BuildForgottenTransit retains the route ancestors and excludes the player, objective and dialogue manager subtrees. MetroExpansion.Depart checks ContainsPassenger after the warning. MetroJourney.Ride closes the leaves, retracts the step, seals the previous door and calls RetirePreviousArea. MetroJourney.Update retires station presentation at 149 m. The latter two operations deactivate objects only. MetroTunnel uses a pre-authored 18 m segment ring and keeps 91 m behind the moving origin before recycling.

MetroJourney.Audio releases the data of earlier dialogue one clip per frame after departure and only with a passenger, outside developer sessions. It retains actual clip objects and reloads successfully unloaded clips before RestorePreviousArea. Seven journey/scrape clips including Metro_48 are protected. Current source inventory lists 81 earlier Vorbis files occupying 2,096,193 source bytes. This is **not** a memory delta. Inspect the player log for unload counts and object byte values and compare profiler snapshots on Android. Development jumps intentionally do not exercise this path.

Geometry unloading is unresolved. Station, earlier classrooms, MATEN, terminals and developer anchors are serialized together. DeveloperCheatMenu.Prepare and MetroCheckpoint.TryResume require inactive scene references. Deleting objects, calling global UnloadUnusedAssets or deactivating a group cannot provide safe, recoverable geometry streaming. A separately loadable owner with explicit rebind of cross-sector references needs runtime restoration and memory tests before adoption.
