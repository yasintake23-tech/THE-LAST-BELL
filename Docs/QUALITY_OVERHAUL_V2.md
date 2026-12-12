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
