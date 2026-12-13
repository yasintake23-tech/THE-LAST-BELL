# Quality Overhaul V2.1

Parent and baseline 1bb0aa20cdf6294eb7e297d84a9abc99f960f23b on codex/chapter1-android-polish. Owner brief dated 2026-12-12. Preserve the 90° Feştek sequence, route handshake, original Turkish story through the white “İyi misin?” card, saves, Android workflow and issue #2. Ordinary doors move without player choreography. Require licensed production assets, real captures and independent evidence.

| Tasks in dependency order | Status | Acceptance and next step |
| --- | --- | --- |
| B00 baseline, Q01 QA bootstrap | IN PROGRESS | Bootstrap observed once. Verify EntityId fix and anchor 31, inspect captures and profile |
| A01 rig, A02 protected sockets, A03 contacts, A04 doors | PARTIAL, NOT ACCEPTED | Compare generated animator, grip, hands and swept leaf evidence against baseline |
| S01–S04 opening through lift, S05–S08 song through locker, S09–S10 MATEN and transit, S11–S13 rooms, mechanisms and ride | PARTIAL, NOT ACCEPTED | Inspect each zone, play normal sequence, compare eye and observer captures and checkpoints |
| V01–V03 art, materials and placement, AU01 sound | PARTIAL, NOT ACCEPTED | Check mounts, clearances, light state and synchronized cues against licensed sources |
| P01–P02 mobile profile and retirement | PARTIAL, NOT ACCEPTED | Measure device frames, memory and safe restoration |
| Q01 coverage, Q02–Q04 route, evidence and release | PARTIAL, NOT ACCEPTED | Verify real interactions, PNG/MP4, exact SHA workflows and handoff |

2026-12-12 initial checkpoint. Read AGENTS.md and owner brief. git fetch origin codex/chapter1-android-polish and git merge --ff-only FETCH_HEAD advanced 2e4da35 to clean baseline. git log -6 --oneline confirmed ownership repair. gh run view 48982188981 --log-failed shows Unity launched but gameplay/menu/camera discovery failed. No images verified. APK 48976566497 passed on 30686ba. Docs only, no new assets or LFS.

### Q01 bootstrap — IMPLEMENTED UNVERIFIED
Parent 4e9ce0fc5f426295446e73c015a0de887e8e8173 confirmed by git ls-remote. Tools/VisualQA/VisualQARunner.cs Start temporarily activates the Linux-disabled touch root for MobileControlsUI.Start to install the real developer menu. Restore platform controls after discovery. Jump fails immediately if relocation fails while paused. Pickup requires ConnectCable availability. Roslyn Check.dll syntax Tools/VisualQA/*.cs returned 0 errors. git lfs fsck --pointers HEAD and git lfs fsck --objects HEAD both passed. No new assets. Check next independent QA report and player.log for Bootstrap and Ready, then review captured stages. No full route or device verification.

### B00 / A01 / AU01 inventory — IN PROGRESS
Parent bf17286d0ff787c185b05618675ab235d3b4ead3 confirmed remotely. Q01 run 48987890618 pending. Tools/VisualQA/VisualQABuild.cs Inventory emits scene bindings after regeneration to distinguish editor-generated assets from checked-in state. Docs/QUALITY_OVERHAUL_V2.md maps S01–13 and records ffprobe command and 210 readable headers. git diff --check and Check.dll syntax Tools/VisualQA/*.cs passed. No new assets or LFS. Next inspect bindings.tsv, report.txt and real captures, compare generated rig and inactive sectors. No Unity runtime or visual acceptance yet.

### Q01 / Q03 / AU01 isolated views and audio — IMPLEMENTED UNVERIFIED
Parent 602535300240552cb4a30bb7341ff7ff28d11b9a remotely verified. Run 48988320115 pending behind 48987890618, may be superseded. Retrieved baseline artifact 16620278982 via GitHub connector after CLI blob 403. qa-output/player.log confirms llvmpipe, FMOD emulation, missing bootstrap and no usable shots. VisualQARunner.Start supports single anchors 0–39, spawn, memory and partial progress diagnostics. RecordFrames uses Unity AudioRenderer. Independent visual-qa.yml encodes AAC and requires audio. No trigger or Android changes. No new assets. Check.dll syntax Tools/VisualQA/*.cs, git diff --check and bash -n on extracted encode step passed. FFmpeg fixture from Skeleton_Preview.png and Amb_RainOnPavement_CC0.ogg at 48 kHz stereo yielded six H264 frames and AAC both 0.200 s via ffprobe. Missing mix returned failure. This tests tooling only. Next inspect actual bootstrap log, bindings.tsv, audio duration and game frames. Full playthrough, device and runtime mix remain unverified.

### A04 ordinary doors — IMPLEMENTED UNVERIFIED
Parent 0efda3735d649f4eaf9fd43d2ce1f6ee64f3efb9 verified, QA 48988705933 queues the cumulative harness after 48988320115 was superseded by Actions. DoorInteractable.BeginSwing/StepDoor starts without IK, approach, camera, retreat or forced stow. Preserve key/card, latch, leaf lead and chase. Substep moving leaf boxes against the controller and check the seam on closing. PlayerInteractor.CanOffer retains reach and occlusion. MetroInteraction.UsesDirect already routes room doors directly to MetroExpansion.OpenDoor. Chapter1EnvironmentBuilder.cs:1299 uses DoorInteractable, not legacy DoorInteraction. InteractionRuntimeChecks.CheckFreeSwing asserts free controls and item retention. VerificationSuite checks first .12 s and original .70 s. Check.dll syntax on four changed C# files returned 0 errors. git diff --check passed. No new assets. Next test skin overlap, front/back blocked arc, crouch, equipment, interruption and reported wood artifact in actual Unity. No visual cause claimed. Next independent work S11 MetroExpansion.SetGuide.

### S11 guides — IMPLEMENTED UNVERIFIED
Remote parent e42bd971f015668315de0db257dfa90164882e94 APK 48988944473 started. Chapter1EnvironmentBuilder.MetroExpansion.Guide binds six persistent MetroGuideLamp components to imported glass slots and spots, including the formerly bare boarding light on the moving door header. MetroExpansion.ApplyGuide blends only lamp output over .21 s, restores absolute levels, preserves -1. Breaker markers contain only confirmation lights below fixed indicators, so their toggles are independent. VerificationSuite.VerifyMetroExpansion tests housing and spot states. Reuse https://polyhaven.com/a/security_light by Maximilian Schuster, CC0, Docs/METRO_DRESSING_ASSETS.md. No additional asset/LFS. Blender 4.3.2 background import verified security_light_glass / TransitMat02, matching dressing manifest. Check.dll syntax on 4 changed C# files and git diff --check passed. Python MoveTowards arithmetic at 15/30/60/90/120 Hz, 13 targets including -1, all 65 endpoints exact with <=2 active. Unity scene tests and actual mounting, emissions, moving envelope pending. Next inspect Q01 runtime, then S13 MetroJourney.Reveal and source licences.

### S13 / AU01 / Q03 window sequence — IMPLEMENTED UNVERIFIED
Parent 59cde97b72fbc2056ad3e5de4201c104a1c269c3 confirmed remote. S11 Android 48989179562, superseding 48988944473. MetroJourney.Reveal and MetroJourney.Window.StepWindow replace the 7.6 s single blow with seven markers through 13.48 s, continuous bracing/recoil, pitch, jaw, eye tracking, character retreat, fall, closure and existing card. TifasCrawl.PerformWindow corrects wrist targets from estimated digit-plane distances only in this sequence. Builder wires two spatial channels beside the window, no extra reveal lamp. Tools/VisualQA/VisualQARunner.RecordFrames now checks completion, hit count and estimated digit clearance on filmed journeys. Check.dll syntax on five files and git diff --check passed. Python marker replay at 15/24/30/45/60/90/120 Hz including pause emitted exactly seven anticipation/contact pairs each. Blender FBX import found UpperA/B, ElbowA/B, WristA/B, MascotHead and MascotJaw. Freesound 839335 download timed out once, complete retry 1591241 bytes decoded with ffmpeg -v error -xerror. 446253 and 839335 CC0 links, excerpts and credits in THIRD_PARTY_ASSETS.md. Python wave verified 3 mono 44100 Hz LFS WAVs (122598/21168/26460 samples). No mesh contact, audio mix, camera, cabin light or gameplay acceptance yet. Next check Q01 artifacts and actual strike frames including external camera. No other Tıfas sequence changed.

### V01 direction / V02 clothing — IMPLEMENTED UNVERIFIED
Remote parent c023fc1fa97345001c5396760dc16b874091160e. Three LFS objects uploaded. git lfs fsck --objects HEAD and --pointers HEAD passed. Android 48989742969 superseded 48989179562. QA 48989742987 pending behind 48987890618, 48988705933 superseded. Docs/QUALITY_OVERHAUL_V2.md contains zone direction. M_Protagonist_Top/Bottom.mat and jacket/pants mask meta carry the previous local .4/.18 gloss values and linear mask import. Removed ApplyMetroClothFinish/RestoreMetroClothFinish and renderer scans in MetroExpansion. Python verified both scene GUIDs and all material texture references unchanged, read packed alpha and checked linear settings. Check.dll syntax Assets/Scripts/Gameplay/MetroExpansion.cs and git diff --check passed. No new assets or LFS. Compare under flashlight in generated scene. Next P02 ownership and Q01 runtime evidence.

### Q01 / Q02 sector activation — IMPLEMENTED UNVERIFIED
Remote parent 9c79c23a0d71e87ac28d43c40a9369ab0a5a78b7 APK 48989991195 superseded 48989742969. gh run view 48987890618 --log-failed: actual Linux player found Player_Protagonist, Gameplay_HUD_Canvas, Main Camera and 9 anchors, then failed safe teleport 31. Bootstrap VERIFIED on Linux, no actual captures in that run. MetroExpansion.OnEnable -> Restore -> Refresh can close the requested child while activating the station. DeveloperCheatMenu.LoadDestination now snapshots every ancestor, resolves top-down and rolls back activation flags on both rejection paths. Both physics tests retained. VisualQARunner.Jump records status and stops promptly on refusal. git diff --check and Check.dll syntax both files passed. Python simulation of 32 five-level states with parent turning off child passed activation and rollback. Exact Linux rejection reason was not logged in old run. Next run 48989742987 predates this change. Inspect subsequent run's progress.txt for STAGE 31 and bindings.tsv. P02 audio retirement remains next independent task.

### P02 audio retirement — IMPLEMENTED UNVERIFIED, geometry unloading BLOCKED
Remote parent 653d17da67a8e9e67a71f07fd0c1bd293cfe09d7 APK 48990221446 supersedes 48989991195, independent QA 48990221498 pending. Chapter1EnvironmentBuilder.Transit collects bound prior speech excluding journey cues, MetroJourney.Ride/RestorePreviousArea uses MetroJourney.Audio.cs for gradual unloading and reload. No assets added. Check.dll syntax and scope on three changed files and git diff --check passed. Python Dialogue.json + file check: 81 prior files, 7 protected incl Metro_48. Read Docs/QUALITY_OVERHAUL_V2.md P02 for geometry ownership blocker. Next inspect actual memory counters on a non-developer ride. No measured savings. Q01 pending, S12 inspect contact fallbacks independently.

### A03 / S12 cable — IMPLEMENTED UNVERIFIED
Remote parent 9070f5569fab50a72493bb477eb50e5864dc5de6 Android 48990346296 supersedes 48990221446. QA 48989742987 failed "Scripts have compiler errors" before player build. gh run view --log (full) ends Bee output at step 576 without a CS location. Artifact 16622962851 contains only service and package logs. Inspect next QA 48990221498. No green compile claim. Local Roslyn semantic pass using temporary UnityEngine.Modules 6000.6.7 references lacks UnityEditor/UGUI/TMP, inconclusive. No new dependency in project.

Python read KiCad source Plug.obj (1664 vertices) and Receptacle.obj (2350), both longitudinal Y, transformed sizes in millimetres 56.25x28.66x75 and 58.17x29.63x75. Chapter1EnvironmentBuilder.MetroExpansion aligns +Y to +Z, routes MetroCable from -36 mm exit, gives crouching pre-seat. VerificationSuite checks real tail. MetroInteraction.Execute and MetroExpansion.HandleCable remove direct completion after failed contact, measure evaluated palm in LateUpdate before pickup and seat, permit retry. No new assets. git diff --check and Check.dll syntax/scope on 4 changed files passed. Next inspect failures, stage 32 reach and actual calibrated wrist errors. Keep failure guards, adjust stance if runtime evidence requires it.

### Q01 compile recovery — IMPLEMENTED UNVERIFIED
Confirmed parent 985dd1c07cd7106b3dda78adbfac8cc10434edb1, APK 48990895241 in progress. gh run view 48990221498 --log reports CS0619 at VisualQABuild.cs:84 and explicitly names the successor. Replaced obsolete identity API, retaining BROKEN vs empty classification. Roslyn syntax passed, no remaining obsolete calls in project C#. Supplemental external module/uGUI analysis is inconclusive due to 65 third-party source errors. No asset changes. Next verify actual Unity compilation, then read exported bindings and capture evidence.

## FreeBuff resume point — 2026-12-12, owner quota stop, PARTIAL

Last source commit 7507894c06334bc7884b8b70d42d8aa171c1a314 confirmed on origin. Clean working tree before this documentation checkpoint. This checkpoint changes AGENTS.md and this ledger only. Resolve its own SHA with git log -1 -- AGENTS.md. No outstanding local implementation edits. Full brief THE_LAST_BELL_QUALITY_OVERHAUL_V2_1_CODEX.txt is an owner attachment, not a repo asset. Read it alongside AGENTS.md and Docs/QUALITY_OVERHAUL_V2.md. Keep the owner's quota stop until asked to resume.

### Evidence and pending builds
At handoff, [QA 48991206007](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48991206007) on 7507894 and [APK 48990895241](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48990895241) on 985dd1c were running. Different path filters. Do not infer either result. 48990346296 and 48990221446 cancelled. No APK workflow edits. Linux 48987890618 discovered the player, camera, menu and nine anchors but rejected jump 31. 48989742987 compilation failed, 48990221498 confirmed CS0619. Latest API change has only passed syntax. No accepted Linux gameplay frames, full build, device timing, Android interaction or visual sign-off for this series.

### Implementation map and remaining checks
- 4e9ce0f baseline. bf17286, 6025353, 0efda37, 653d17d and 7507894 cover Q01 discovery, generated bindings, isolated captures/audio, sector reactivation and compile recovery. Tooling fixture and source checks above passed. No implication of a successful real route.
- e42bd97 A04 ordinary door input and collision safeguards. Test blocked sweeps, locked prompts and held items. 59cde97 S11 six guide housings. Check mounts in every lighting state. c023fc1 S13 seven strikes, rig recoil and three licensed audio files. Verify palms/glass, camera, sound, moving train and fade. 9c79c23 V01/V02 clothing and art notes. Inspect flashlight response. 9070f55 P02 speech buffer retirement. Verify return and memory. 985dd1c A03/S12 cable. Verify reach, crouch, pickup retry and insertion. Runtime acceptance outstanding for every change.
- Confirmed limits include P02 geometry ownership blocker documented in V2.md, incomplete scene inventory, no generated rig evidence yet and no local Unity/device. A suspected race remains untested. MetroExpansion restores Boarding via StartCoroutine(journey.OpenDoors()) while Update can start Depart if an actor is already inside without speech. Compare stages 38/39 against normal boarding and pause, ensure the step and gate finish before closing. No change made for this hypothesis.
- On resume, read both pending runs once. For failure inspect first diagnostic. Retrieve qa-output/player.log, report.txt, bindings.tsv and actual frames where present. If gh run download returns blob 403 use the GitHub artifact connector. Check sector refusal at 31 before measuring cable contact at 32. Preserve validation failures. Compare generated seven layers, masks, clips and IK before editing A01. Capture A02 protected Feştek unchanged. No new animation or timing edits to its insertion/turn.
- V2.2 resume above supersedes the two pending-run unknowns. Remaining work includes B00 inventory completion, A01–03 motion and contact coverage, A04 acceptance, S01–10 scene passes, S11–13 full route and mechanism regressions including early fuse, distribution, wheel and checkpoint retries, V01–03 visual and placement evidence, AU01 listening and mix, P01 device profiling and P02 ownership-safe retirement, Q01–04 capture, route, evidence and release. See dated entries for exact checks. Preserve final white card, removed module puzzle and commercial asset rules. Commit both handoff files with each milestone and confirm remote SHA. No polling.

## V2.2 resume checkpoint — 2026-12-12 (FreeBuff)

Owner authorized resume of the quota-stopped V2.1 work. Workspace branch `freebuff/eb883599940cf51a6362c840` is a direct descendant of remote `codex/chapter1-android-polish` at `daf98e48e9ca6b550cfcf6cf78c16f879042d371`; working tree was clean. Tool availability in this VM: git, curl, python3, node. **Missing: Unity, dotnet/csc, ffmpeg/ffprobe, Blender, gh CLI.** Independent QA artifacts cannot be downloaded (GitHub returns 401 unauthenticated), but run/job state, step conclusions and check-run annotations are readable through the public API. Logs are not.

### B00 evidence resolved: APK 48990895241 is GREEN
Run [48990895241](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48990895241) on `985dd1c` concluded **success** with every relevant step green: "Validate Unity project (compile, mobile setup, video & scene check)", "Publish & enforce validation report", "Build Android APK (Unity 6000.6.7f1 + IL2CPP + ARM64)", "Verify APK output" and "Upload Android APK artifact" (TheLastBell-Android-APK, 291,692,964 bytes). This is real CI evidence that at `985dd1c` the whole `Assets/` project compiles, the chapter builder regenerates the scene, VerificationSuite passes and the ARM64 APK packages. It is still not device or visual acceptance.

### Q01 QA failure diagnosed
Run [48991206007](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48991206007) on `7507894` concluded failure. Step conclusions: "Build temporary Linux preview" = success because of `continue-on-error` (its real outcome was failure), "Verify successful Unity player output" = failure. Check-run annotations state "Unity did not certify a successful QA build" and "Build failed with exit code 1"; the upload artifact is only 41,027 bytes, so no player ran and no frame exists. No log text is reachable without an authenticated token, so the exact build-side line is still unknown.

Found cause in the gate itself: `VisualQABuild.BuildLinux` certified the build with `Path.GetFileNameWithoutExtension(output)+"_Data"`. For `VisualQA.x86_64` that helper returns `VisualQA.x86`, so the data folder test always looked for `VisualQA.x86_Data`, never existed, and the marker `.tlb-qa-build-ok` was never written even after a successful `BuildPlayer`. Fixed by stripping the known `.x86_64` suffix before composing the data path, and by logging the result, executable and data-folder state.

The workflow gate now: wipes the whole `build` directory before authoring so any binary is from this run, prints the build tree, keeps the marker as the only certification, checks each required player file, resolves the `*_Data` folder by name instead of a hard-coded string, and emits `::error::` annotations with the concrete file that is missing. Failure semantics are unchanged: no marker, no runtime QA.

### S13 / boarding — two source defects fixed
- Multi-marker catch-up in `MetroJourney.StepWindow`: the old body consumed at most one blow per call and returned on contact, so a stalled or very slow frame compressed later blows into consecutive frames, dropped their servo anticipation cues and jumped their poses. It now consumes every marker crossed in that frame, keeps each contact cue and pose, and returns the strongest impulse.
- Boarding readiness interlock: `MetroJourney.DoorsMoving` / `BoardingReady` are new. `OpenDoors` and `Ride` now mark the doors busy, `OnDisable` releases the flag, `MetroExpansion.Update` requires `BoardingReady` before starting `Depart`, and `Depart` waits for settled doors with an 8 s ceiling and aborts without advancing the stage if they are not open. This closes the documented restore/early-passenger race where `Restore()`'s `OpenDoors()` and `Update`'s `Depart()` fought over the same leaves and threshold.

### Checks in this checkpoint
Brace/parenthesis balance clean on the four changed C# files; `visual-qa.yml` parses as YAML and every `run` block passes `bash -n`. No local C# compiler and no Unity, so compilation is unverified here; the successor QA run must show a green build step and, for the first time, actual `qa-output` PNG/MP4.

### V2.2 S05 mascot continuity and S13 fixture light — IMPLEMENTED UNVERIFIED
`FacilityMascot.Apply` no longer holds the last phrase pose like a mannequin between lines: the gesture now eases out over 1.15 s after its subtitle ends, and a continuous breath, weight shift and servo idle move the torso, head and shoulders for the whole song. The head also keeps a reduced gaze on the player outside the two lines that used full tracking. The audio envelope rate was checked against the asset: `Rabbit_Vocal_Envelope.bytes` is 2505 bytes for the 62.64 s song, so the existing 40 Hz lookup is correct and was not changed. Timeline count and cue boundaries were re-read: 16 phrases, contiguous where they touch (27.30, 41.02, 48.10, 50.30).

`MetroJourney.Window` no longer rotates the ceiling lamp housing to aim the finale light. Only its intensity reacts to the strikes, which keeps a mounted fixture geometrically still, as S11 requires. `fixtureRest` is gone.

Elevator shake was checked without change: `ChapterFinale` calls `ElevatorMotion.Offset(..., true)` for the first descent and `FacilityLift` calls it with `false` for the singing lift, so the second lift is already the calmer one.

Checks: brace/parenthesis balance clean on both files, `git diff --check` clean. No local Unity, so no compile, frame or audio evidence.

### V2.2 footsteps and boarding restore — IMPLEMENTED UNVERIFIED
`FirstPersonController` now treats the rig footstep event as the timing source. The distance rule stays as a fallback that only fires after `max(.45 s, 1.45 x expected stride)` without an event, so a sound can no longer land between real footfalls. `animationStepAge` resets on footstep and on disable.
`MetroJourney` keeps its door-open state across `OnDisable`; `ResetJourney` clears it. `MetroExpansion.Restore` opens the boarding doors only when they are not already open, which stops a repeated door-travel sound and motion on checkpoint restore or sector reactivation.
Checks: brace balance and `git diff --check` clean. No compile or runtime evidence.

### V2.2 restore, reset and boarding watchdog — IMPLEMENTED UNVERIFIED
`MatenFirstContact` restores the opened scanner from `MatenFirstScan` instead of only the cursor, so a save after the scan no longer reloads with a closed housing and dark beam. `ProtagonistAnimationController.ResetAnimationState` clears the one-shot triggers and the cinematic flag before `Rebind`, so a released rig cannot replay a fall or stumble. `MetroExpansion` retries the boarding door opening after 5 s of a closed, idle door at the boarding stage without forcing any stage advance. The QA diagnostics step publishes the log tail as annotations, since the raw log stays unreachable.
Checks: YAML parse, `bash -n` on every run block, brace balance, `git diff --check`. No compile or runtime evidence.

### V2.2 switched-off fixture albedo — IMPLEMENTED UNVERIFIED
`FacilityPowerManager.SetFixtureEmission` wrote the powered white `_Color` and never restored the fixture's own albedo when the tube went dark, so a switched-off fixture could read as pale plastic. The original albedo is captured once per renderer and submesh and restored whenever emission is dark. The per-call `MaterialPropertyBlock` allocation is now shared.

## Requires Unity Editor or a device (Codex only)
These tasks cannot be done or judged from the FreeBuff workspace: no Unity, no GPU, no audio output, and GitHub artifacts return 401 unauthenticated.
- Acquire and import new CC0/commercial-use environment models, PBR texture sets and sound recordings, with licence records and real import checks.
- Any measured placement or clearance judgement for new dressing, and every "no floating/crossing prop" acceptance.
- Visual acceptance of lighting, emissive balance, material gloss and the seven-strike finale; audio mix, loudness and cue sync by ear.
- Device frame time, memory and thermal measurement on the Galaxy A56.
- Fixing the Visual QA build: the job now reports the Unity log tail as annotations, but the build still fails before producing a player and the cause is only visible in the editor log.

### Exact changed paths from 1bb0aa2 through 7507894
```
.github/workflows/visual-qa.yml
AGENTS.md
Assets/Audio/Chapter2/Tifas_Window_Growl.wav
Assets/Audio/Chapter2/Tifas_Window_Growl.wav.meta
Assets/Audio/Chapter2/Tifas_Window_Hit_A.wav
Assets/Audio/Chapter2/Tifas_Window_Hit_A.wav.meta
Assets/Audio/Chapter2/Tifas_Window_Hit_B.wav
Assets/Audio/Chapter2/Tifas_Window_Hit_B.wav.meta
Assets/Characters/Protagonist/Materials/M_Protagonist_Bottom.mat
Assets/Characters/Protagonist/Materials/M_Protagonist_Top.mat
Assets/Characters/Protagonist/Materials/jacket_Ergates_UnityMetallicSmoothness_1K.png.meta
Assets/Characters/Protagonist/Materials/pants_Ergates_UnityMetallicSmoothness_1K.png.meta
Assets/Editor/Chapter1EnvironmentBuilder.MetroExpansion.cs
Assets/Editor/Chapter1EnvironmentBuilder.Transit.cs
Assets/Editor/InteractionRuntimeChecks.cs
Assets/Editor/VerificationSuite.cs
Assets/Scripts/Cinematics/TifasCrawl.cs
Assets/Scripts/Gameplay/MetroExpansion.cs
Assets/Scripts/Gameplay/MetroGuideLamp.cs
Assets/Scripts/Gameplay/MetroGuideLamp.cs.meta
Assets/Scripts/Gameplay/MetroInteraction.cs
Assets/Scripts/Gameplay/MetroJourney.Audio.cs
Assets/Scripts/Gameplay/MetroJourney.Audio.cs.meta
Assets/Scripts/Gameplay/MetroJourney.Window.cs
Assets/Scripts/Gameplay/MetroJourney.Window.cs.meta
Assets/Scripts/Gameplay/MetroJourney.cs
Assets/Scripts/Interaction/DoorInteractable.cs
Assets/Scripts/Interaction/PlayerInteractor.cs
Assets/Scripts/UI/DeveloperCheatMenu.cs
Docs/QUALITY_OVERHAUL_V2.md
Docs/QUALITY_OVERHAUL_V2_PROGRESS.md
THIRD_PARTY_ASSETS.md
Tools/VisualQA/README.md
Tools/VisualQA/VisualQABuild.cs
Tools/VisualQA/VisualQARunner.cs
```

## 2026-12-12 — V2.2 P0 cable pickup regression repair (FreeBuff)

Owner report: the energy-room cable pickup played the reach animation and then cancelled, so the mandatory cable could not be collected and Metro progression stopped.

Cause (source-proven, not runtime-observed): `MetroExpansion.HandleCable` demanded that the solved calibrated palm land within 0.045 m and 23° of the floor plug within 0.48 s, then called `contact.Interrupt("Fiş kavranamadı.")`. The plug rests at y = 0.018 m, so the reach is often outside the crouched arm envelope. The same method also returned silently when `carryRig` was null, and `Available(PickUpCable)` required `carryHand` (the animator's left Festek socket). Three separate animation/rig conditions could therefore block a mandatory item.

Changes:
- `MetroExpansion.HandleCable` pickup branch: 0.30 s presentation beat, then the cable is taken unconditionally (`cableHeld = true`) and lifted 0.40 s into the carry anchor. No IK tolerance and no `Interrupt`. Seating branch: blends the plug from its carried pose into the socket position and orientation, then advances the existing `EnergyRoom "Cable"` milestone. Socket geometry and connector orientation are unchanged.
- `MetroExpansion.CarryCable`: falls back to the carry anchor and carry rotation when the rig or calibration is missing, so the plug is never left in mid-air.
- `MetroExpansion.Available(PickUpCable)`: no longer requires the animator socket; only the physical connector and the `EnergyRoom` stage.
- New `MetroExpansion.TryFallbackPickup` / `FallbackPickup` / `CableInSight` / `CarryAnchor` / `CarryRotation` / `Near`: a last-resort collection used when the contact sequence cannot start or fails. It keeps the stage check, 2.6 m reach limit and a line-of-sight raycast that ignores the actor, the plug and floor hits within 0.22 m of the plug.
- `MetroInteraction`: both the `TryBegin` failure path and the failed-contact path now try the fallback for `PickUpCable` before showing an error, so no animation result can cancel this item.
- `MetroExpansion.AnimateHandwheel`: a missed 7 cm rim calibration now keeps the authored contact pose and continues the three turns instead of aborting the mandatory barrier lock.

Static checks: brace/paren/bracket balance on both files, `git diff --check` clean. Not verified: C# compilation, runtime pickup, crouch/standing approaches, repeated attempts, checkpoint restore, carrying and socket insertion. The approved Feştek insertion/rotation animation and the APK workflow are untouched.

Remaining for Codex/device: play the energy room from the story entry and from a restored save; test pickup while standing, crouched and from both sides of the plug; press twice; carry out and back in; seat the plug; then confirm charger stage progression.

## 2026-12-12 — V2.2 interaction reliability and crawl weight (FreeBuff)

- `PhysicalContact.StepReach`: a precise grip (button, paper, card) used to fail when the fingers did not touch within 0.30 s unless the target was flagged guided. It now fails only when the planned reach is no longer clear, so a mandatory button or card press cannot be cancelled by a few centimetres of hand error. The obstacle check is unchanged.
- `TifasCrawl.Pose`: the cabinet now shifts its mass over the planted hand (lateral and vertical gait offset), the head counter-rotates to stay level and the jaw oscillates at twice the stride rate, all scaled by current activity and reduced when squeezing through a narrow gap. Each palm plant now absorbs 7 mm and recovers over the first 22% of the stride, so the crawl reads with weight instead of sliding.
- `MatenFirstContact.WalkAndScan`: the scanner hatch used to close after a completed scan while a restored save showed it open. The hatch now stays open with the beam dark in both cases.

Static checks only: brace balance on the three files and a clean `git diff --check`. Not verified: Unity compile, crawl appearance, button reach and the scanner state on a device. No story, Feştek or APK workflow change.

## 2026-12-12 — V2.2 crawl finger contact and carry cost (FreeBuff)

- `TifasCrawl.PlaceArm`: the crawl digits now close to 18° on the floor at the plant and open to 4° through the swing, instead of a constant 16°. The palm no longer reads as a rigid paddle, and the plant sound now lands on closed fingers.
- `MetroExpansion` caches the player `CharacterController` once instead of calling `GetComponent<CharacterController>()` on every carried-cable frame (`Update` carry pose, `CarryAnchor`). Same values, no per-frame managed lookup.

Static brace and whitespace checks only. Not verified: Unity compile and any visual result. No story, Feştek or APK workflow change.

## 2026-12-12 — V2.2 owner requirements: scanner closure, sector retirement, metro door trim (FreeBuff)

Owner-approved reversals and additions. All changes are source-level only.

1. MATEN scanner closure
- `MatenFirstContact.WalkAndScan` now closes the hatch after the scan with `AnimateScanner(false)`, which plays the existing `hatchSound` on the mechanism source across the 0.96 s close. The green light and dust stop first, and `opened` ends false.
- `ReadCheckpoint` no longer reopens the housing for a completed scan: it always restores `SetScanner(0f, false)` and `opened = false`. The scan sequence is not replayed. Dialogue and story flags are unchanged.
- The previous "keep the hatch open" decision and the comment that justified it are removed.

2. Sector retirement
- `SectorRetirement` (new) closes and permanently locks the sector door, waits until the player has crossed the exit threshold with 1.4 m clearance, deactivates the root, destroys it, and awaits `Resources.UnloadUnusedAssets()`.
- Memory evidence is per release: `Profiler.GetTotalAllocatedMemoryLong()` before and after, logged in MB. No RAM saving is claimed here; the numbers only exist on a device run.
- Retirement keys persist in `PlayerPrefs` under `TLB.Sector.<key>`. `Start` re-applies them before gameplay, and `New Game` forgets them.
- `SecurityAccessDoor` and `DoorInteractable` gained permanent close/lock APIs. Every reopen path checks the lock.
- Wired sectors: `Administration` (`Administration_Sector_Interior`) and `Classrooms` (existing classroom sector root), both completed by `ClassroomsTifasCleared` and retired only after the player returns to reception. The service room and HATTES workshop are shared, so a stricter earlier trigger would destroy a needed room.
- Metro departure releases the station roots through `SectorRetirement.ReleaseSet` after the fade; the train, tunnel pool, Tıfas window rig and audio stay. The 149 m pass still only hides them.

3. Metro entrance door
- Root cause (source): `LeftPortal` adds 2–5 `Station_Door_Formed_Stiffener` bars and a `Station_Door_Lock_Case` that stand up to 8 cm proud of the leaf front. When `MetroExpansion` converts the sealed portal into a swinging hinge door, those bars rotate through the fixed jamb, headframe and adjacent wall.
- Fix: the bars and lock case are removed from every metro swing leaf, all remaining leaf details are flushed to z = -0.044, and the hinge pivot moves 14 cm into the room so the arc clears the frame. The builder now throws if a moving portal still carries sealed trim. No lighting or darkening was used to hide anything.

Open and unverified
- APK run 150718413097 on `f62535b` failed; the Unity step produced no `ci-validation-report.txt` and the cause is not readable from the public API. Treat compile and scene generation as unknown for both that commit and this one until a green run exists.
- Not tested at runtime: scanner close sound sync, restored closed state, door lock, sector release timing, the memory log values, and the metro door appearance. Requires Unity Editor or device.
- Not yet implemented: retiring the reception, transit corridor and remaining earlier sectors at metro entrance (blocked by shared owners: the station is a child of the transit corridor and many components hold those references), and per-room metro retirement.

- CI diagnosis: `AndroidBuildHelper.ValidateProjectBatch` now writes `Logs/ci-validation-report.txt` from a catch block when setup or verification throws, and still exits 1. The previous behaviour aborted before the report, so CI could only report a missing file. With this change the next failed run publishes the real exception through the report summary. No gate was weakened.
- Local semantic compile (Roslyn 4.11 against UnityEngine 2021.3, UnityEngine.UI and UnityEditor 2021.1 reference assemblies) reported no errors in any changed file; the only remaining errors are missing TextMeshPro/UI types that come from those reference sets, not from the project.

### 2026-12-12 — Sector safety continuation (ChatGPT)
- Run 49008452586 did not launch Unity: GameCI CLI v0.1.80 binary download returned HTTP 404 (curl 22). Missing validation report is a consequence. Android workflow unchanged.
- Added actual portal-plane/capsule and world bounds/support checks, protected core and carried items, serialized unused-asset release, suppressed irreversible retirement in developer sessions, fixed New Game key clearing. Administration eligibility now follows used card, recovered torch and software; classrooms still require finished encounter and safe exit. Normal closing uses clearance/sweep and permanent locks, restored closures use exact closed pose. Remaining shared reception lighting, developer reconstruction and station-entry retirement require the next checkpoint. Source replacements only; no Unity or measured memory result.

### 2026-12-12 — Station-entry retirement and shared lighting (ChatGPT)
- Reception powered lights have an independent owner; retiring administration no longer removes them. Authorization socket respects permanent closure. The sector manager is excluded from the prior-area list.
- After verified station entry and adequate clearance, close and lock the station portal, close the reception portal and retire the previous-area presentation. Destroy only script-free roots and request Resources.UnloadUnusedAssets; shared scripted roots and ancestor chain remain inactive or retained as needed. Full additive-scene migration and complete RAM unloading remain outstanding. The developer menu offers a fresh isolated Test Lab rather than teleporting into an irreversibly retired normal world. Check station checkpoint restoration and door clearance on device.
- Targeted source edits and remote branch lease only; no Unity compile, actual captures or memory measurement. Android workflow, approved Feştek, cable, MATEN closure and story unchanged. Do not mark V2.2 complete.

### 2026-12-12 — FPS display and GameCI download recovery (ChatGPT)
- Owner requested live FPS in upper-right, toggleable in settings. PlayerHUD measures completed Update frames per 0.5 s of unscaled frame time, independent of target FPS, resets on pause/background, non-raycast label only while enabled; MainMenuManager clones existing settings toggle row, MobileControlsUI adds pause-menu toggle; PlayerPrefs TLB_ShowFPS defaults off.
- Android run 49009822009 job 150746012591 failed before Unity: game-ci CLI v0.1.80 archive HTTP 404. Official release API lists no Linux archive on v0.1.80; v0.1.79 has game-ci-linux-x64.tar.gz (42231941 bytes), and successful APK run 48990895241 used v0.1.79 for both validation and packaging. Owner requested build repair: only pin cliVersion in all three existing Android builder invocations; no change to validation gates, Unity version, credentials or packaging. Visual QA workflow unchanged.
- Source anchors and release metadata checked; no Unity compile, layout or device acceptance yet. Verify actual FPS against profiler, toggle persistence, pause/resume and safe area on Galaxy A56. Prior sector retirement limitations remain.

### 2026-12-12 — FacilityPowerManager Unity initialization repair (ChatGPT)
- Android run 49010492034 / job 150748192135 restored CLI v0.1.79 successfully, then failed during scene authoring at Chapter1EnvironmentBuilder.cs:1643–1644. Stack trace identifies FacilityPowerManager.cs:213 static MaterialPropertyBlock construction (UnityException CreateImpl during component construction).
- Move property block creation into SetFixtureEmission, which is invoked from main-thread Awake/Configure/gameplay; reuse one block per manager, keep albedo cache per instance and clear it on reconfiguration; skip renderers without material slots. Preserve original switched-off albedo and lighting behavior. No workflow or FPS changes, no validation bypass. Source anchor checks only; new Unity build and device acceptance pending.

### V2.3 P0 entrance — IMPLEMENTED UNVERIFIED
Parent 88a729c129bb49dafb39509488a82f44e08114b3, APK 49012342818 green on that parent. Owner screenshot shows North_Future_Clearance. In the builder, reception wall near face is +.13 m relative to the portal; the old door travelled in front of it and first corridor piers started at -.07 m in a separately activated root. The leaf now travels at +.28 m, the first floor/walls/piers/roof/brace stay in a fixed vestibule and corridor activation begins 1.45 s before authorization. Source positions are evidence, visual root cause attribution still requires recording. Changed Chapter1EnvironmentBuilder.Transit.cs, ForgottenTransit.cs, VerificationSuite.cs, VisualQARunner.cs. Check.dll syntax on 4 files and git diff --check passed. Stage 25 isolated video tests motion of the real leaf and checks fixed renderer transforms/bounds/activation throughout the recording. Inspect its PNG frames and compare to the screenshot. APK workflow unchanged.

### V2.3 P0 cable socket — IMPLEMENTED UNVERIFIED
Parent cf13504ca4fd318e05039412053e1232db9384e6, Android 49037608047 and independent QA 49037607971. Source inspection found ConnectCable could fail at PhysicalContact.TryBegin or while stepping contact. The calibrated endpoint path from V2.2 ran only after those gates. MetroInteraction.cs and MetroExpansion.cs now separate cable seating from hand approval, retain stage/reach/visibility/Feştek-in-hand guards, and commit after the plug reaches the socket. VisualQARunner.cs tests distance denial, offset seating and restoration via the real entry point in developer setup. Roslyn syntax on all three files and git diff --check passed. No new assets, gameplay recording or Android verification. Next complete retirement and inspect actual CI output.

### V2.3 P0 sector ownership and locks — IMPLEMENTED UNVERIFIED
Parent 92b0bd0d00fa8679f86189171a1492cf85b7027b. SectorRetirement.cs now evaluates the authored exit plane, individual solid collider overlaps and supporting floor. Uses available HATTES Feştek from PlayerInventory before administration release, persists only after successful destruction, adds transition and memory logs and protects the shared simulation owners. Sectors builder reduces threshold margin from 1.4 to .25 m plus capsule radius. DoorInteractable/SecurityAccessDoor add closure latch cues. ClassroomRoute stops requesting old tasks after the encounter. ForgottenTransit starts closing immediately at the station threshold, before the unchanged speech point at 5 m. MetroJourney clears obsolete scene roots including previous named school geometry and authored siblings under the persistent station spine. Transit/MetroExpansion/primary builder register explicit roots and isolate the rail approach shell. MetroExpansion no longer reapplies station references at travel milestones. VerificationSuite checks the generated ownership layout.

Release uses Destroy followed by Resources.UnloadUnusedAssets. It retains shared and protected owners. Profiler logs will report actual allocated memory before/after. No measurements exist yet. Existing Test Lab scene reload remains the reconstruction path. Roslyn syntax over 12 changed files, git diff --check and git lfs fsck --pointers HEAD passed. A supplemental semantic script from the previous environment could not run because its temporary reference directory was gone. No assets acquired. Next run Unity validation and capture ordinary story crossings, verify lock retry and resume, then inspect memory measurements and rear-window appearance. No device claim.

### V2.3 A01 / S05 / S09 / Q03 — IMPLEMENTED UNVERIFIED
Parent ca3b61dbad9ae2bd59075186934dd186ee7ab776, Android run 49038244645 pending Unity validation. cf13504 independent 49037607971 still building and 92b0bd0 independent 49037879958 pending at prior checkpoint. FirstPersonController and ProtagonistAnimationController now use real ground motion for locomotion/steps and bounded sole adaptation. FacilityMascot phrase envelopes control continuous recovery, jaw articulation and individual digit offsets. VisualQARunner adds stage 22 hatch assertions. visual-qa.yml and README add single-stage dispatch input. Roslyn syntax and scope on four C# files, git diff --check and YAML dispatch parsing passed. Existing licensed asset reuse only. Check blocked walking, crouch/run gait, platform transport, scanner, full 62.64 s song and protected socket poses on device. Larger cinematic and art scope remains open.

### V2.3 V02/V03 art and Q01 inventory exception — IMPLEMENTED UNVERIFIED
Parent 6edbfc970ad39fd258300a1bdf44be944025f9b6. Android 49038629520 and independent QA 49038629516 started from that parent. QA 49037607971 failed at VisualQABuild.Inventory:66 on Harput_Plaque_Lettering. This was a TextMesh missing MeshFilter, after C# compilation and scene generation. Mesh lookup now checks Unity object validity. No validation gates changed. Four source-matched PBR sets and the commercial CC0 optical bench model added in Chapter1EnvironmentBuilder.Transit, MetroExpansion, Administration and QualityV121. The catalog records the original model. Docs/V23_ART_SOURCES.json contains file URLs and source hashes. Printed previews are not gameplay evidence. Verified download MD5s, decoded source maps, visually reviewed Poly Haven material previews and Blender microscope output, FBX reimport succeeded (7,857 tris, 8,621 verts). Roslyn syntax and git diff --check passed. Unity material output, collider and placement, Android memory and broader environmental pass remain open.

### V2.3 S03 / AU01 — IMPLEMENTED UNVERIFIED
Parent 1eac1bde47e69beb8c9101d1c5fe19b53d9ead9c, Android 49039046688 in Unity validation, isolated entrance QA 49039054899 pending. QA 49037879958 on the older cable checkpoint failed the player certification gate prior to mesh-audit repair. ChapterFinale fall entry now blends from the actual evaluated humanoid stance and looks through the moving eye frame without relying on a world-up LookRotation at vertical angles. SecurityAccessDoor, MetroJourney, MetroExpansion and their Administration/Transit/MetroExpansion builders wire three public-domain real recordings. SHA-1 matched downloads, all final Vorbis clips decoded as mono at 32 kHz, duration .55/1.20/1.486 s, peaks -2.9/-6.9/-4.9 dBFS. Syntax/scope on seven C# files and git diff --check passed. Updated AUDIO_PROVENANCE, notice, art manifest and V2 evidence index. Unity captures and device mix still pending.

### V2.3 V02 / P01 atmosphere — IMPLEMENTED UNVERIFIED
Parent b222252. RoomAtmosphere keeps the authored exterior boundary as coordinates when the original world is released. Applies render settings at actual interior/exterior transitions, optimizes the weak practical dust lookup and removes unreachable crossed haze geometry code. Chapter1EnvironmentBuilder.Atmosphere changes two zone fog densities to keep practical-lit focal objects visible across the room. No additional realtime lights. Syntax and diff checks passed. Android 49039046688 and entrance Visual QA 49039054899 were both still in Unity build stages at checkpoint. Need actual frame and camera comparison.

### V2.3 S12/S13 and saved station seal — IMPLEMENTED UNVERIFIED
Parent a6bdad59e5775628205064ca1edab49c7fbc8129, Android 49039784560 queued then building. MetroExpansion.SeatCable uses existing low reach and first-person self-occlusion handling only while it owns player focus. ForgottenTransit saves seal completion and checks safe arrival before restoring. MetroCheckpoint clears the seal for New Game. MetroJourney.Window and TifasCrawl add asymmetric reach, support-hand pressure and root roll while preserving seven impact times. No new assets. Roslyn syntax and scope on five files and git diff --check passed. Actual .NET smoke test compiled the repo MetroProgress, HattesProgress and DeveloperTestSession against a memory-only PlayerPrefs stub. All ten assertions passed, including single commit, connected restore, charge progression, early fuse, berth recovery and no test flag leakage. No controller, scene, physical closure, graphics or runtime footage was validated by that harness.

### V2.3 V02/P02 optical exits and audio ownership — IMPLEMENTED UNVERIFIED
Parent cc18f39. Continuing checks: Android 49039784560 at a6bdad5 is validating the generated scene and prior improvements. Stage 25 Visual QA 49039054899 at 1eac1bd remains in Linux build. No substantial remote changes since a6bdad5 at inspection. MetroArt.PracticalOpticalExit projects material slot mesh bounds into the fixture frame and places the light beneath the measured optics. Transit and MetroExpansion use it for station banks, guidance pendants and mounted guides. Transit and MetroJourney split speech owners by the actual bound clips for early arrival unload, departure unload and retained on-board dialogue. Native geometry release is still guarded by exit/occupancy and existing shared owners. No new assets. Roslyn syntax/scope on five files and git diff --check passed. Remaining acceptance includes direct corridor footage, real event/timing measurements, station and ride memory checks, device performance and broad art/cinematic coverage.

### V2.3 P0 save isolation / Q03 entrance keyframes — IMPLEMENTED UNVERIFIED
Parent d709a06. MetroCheckpoint.StartNewGame previously cleared Metro flags and door retirement markers but could retain the classroom-complete and MATEN state. It now clears the owned progression keys through MatenActivation, MatenFirstContact and ForgottenTransit and restores the two documents via CollectedDocument. Preferences are preserved, including the FPS meter. HattesProgress removes the owned keys without a disk flush per key. No changes to Continue logic. VisualQARunner stage 25 records named PNGs at closed, mid-travel and open states, preserving actual full video. Syntax/scope and diff checks passed. Thirteen local .NET smoke assertions passed against production progress classes, verbatim reset-method excerpts and simulated PlayerPrefs. Unity reload, real captures, normal story acceptance and device performance remain pending.

### V2.3 A03/V02 — IMPLEMENTED UNVERIFIED
Parent 1169557. MetroInteraction now uses the existing physical path and retries the transfer panel through MetroExpansion.TryFallbackPanel only when the story, controls, distance and front-side visibility agree. Actual authored panel movement remains required. Focus and torch restoration are routed through the same cleanup. MetroExpansion.Update finalizes the guide before releasing station owners. Primary builder uses measured tile repetition for selected early-school interior wall faces with existing PBR source reuse and no exterior assignment change. Roslyn syntax/scope and git diff --check passed. Prior Android 49039784560 validated and entered APK packaging. Prior stage 25 QA 49039054899 entered runtime. No final runtime result for this checkpoint.

### V2.3 P0 entrance — VERIFIED in isolated Linux capture on 1eac1bd
Independent QA 49039054899 succeeded. Artifact 16644633845 contains the original Unity stage-25 preview.mp4, first frame, runtime report and regenerated bindings. ffprobe reported 180 H.264 frames at 1920×1080/30 FPS with stereo AAC. Read the report and visually reviewed the closed, mid-travel and open sequence. The annotated wall and lintel regions remain fixed in the capture. The report explicitly asserts unchanged renderer transform, bounds and activity on every frame. No authored door motion in the frame surroundings. This does not verify Android, a full story playthrough or later revisions of fixture placement. The video shows an overexposed pool from the existing guide fixture and five debug-time disabled-source warnings on the player console, identified in player.log as television activation (2) and security terminal cue playback (3). Runtime gate itself passed.

### V2.3 audio lifecycle after entrance review — IMPLEMENTED UNVERIFIED
Parent e52ea83. AbandonedTelevisionController and SecurityTerminalAudio now play only from active sources. TV visuals and powered state still apply when restoring an inactive sector and its loop starts on activation. Feştek animation unchanged. Checked C# syntax/scope and diff. Await another Linux capture for warning verification. Android 49039784560 on a6bdad5 succeeded including Unity validation, packaging and APK artifact upload 16645680133. Later commits are queued for independent validation after push. Still open: actual cable seating and charge footage, story-mode retirement transitions and profiler data on target hardware, broad quality and cinematic acceptance.

### V2.3 P0 locks / P01 cable idle / Q01 headless playback — IMPLEMENTED UNVERIFIED
Parent ac1ba99e3e7bf8d43b31b7546a2b41df1217d278. Android 49080264795, normal independent suite 49080264829 and stage-32 isolated QA 49080270030. Scene builder and runtime wire socket insertion availability to permanent closure and extinguish the old classroom route lamp. Door housing and lights' physical models remain. Move to Test Lab reconstruction as soon as a permanent lock begins. MetroCable sleeps after 24 quiescent solver ticks, wakes when an endpoint travels more than .7 mm and preserves its authored movement, floor tests and exact endpoint constraints. Set headless ALSA PCM and Mesa cache. Unity 1eac1bd stage-25 image analysis tracked both jambs and the lintel across 153 frames after camera settling, maximum shifts 0, 1 and 4 px at 960×540 while the real Unity check reported unchanged geometry across all 180 frames. The bright spot visibly clipped the floor, so only the existing practical was tuned to 6.5/64 degrees. Its new light output requires a comparison capture. Roslyn, YAML and bash syntax, diff and libasound default-PCM open checks passed. No APK workflow changes or memory/FPS measurements.

### V2.3 P0 closing reversal / AU01 ambience / Q03 recording — IMPLEMENTED UNVERIFIED IN UNITY
Parent cda77fe. SecurityAccessDoor and DoorInteractable reverse movement on a return to the threshold and lock at the closed pose. The swing keeps collision-safe arc checks and now tells the player that a retired classroom door is locked. SectorRetirement and ForgottenTransit retry aborted closes and persist only successful locks. ChapterFinale fades and clears the awakening room-tone loop on handoff. MetroJourney detaches that completed director and its private audio emitter on normal station arrival. VisualQARunner and visual-qa.yml encode video from quality-96 JPEG intermediates and retain the first and named stills as PNG. Capture time, 1920×1080 resolution and synchronized audio gates are intact. Android APK workflow untouched. No assets added.

Verified Roslyn syntax/scope on seven sources, git diff, YAML and eight shell blocks. Ten simulated conditions passed with the real SecurityAccessDoor source and stub Unity services, including retreat, full clearance, exact paired travel stops, permanent insertion lock and one latch cue. Local ffmpeg test from previously captured Unity imagery produced 30 H.264 frames at 1920×1080 with one second of synchronized stereo AAC. These tests do not verify swing physics, fresh Unity captures, normal-story sector retirement or device memory. At the last checkpoint runs 49080264795 and 49080264829 were active and manual run 49080270030 was waiting. Next inspect the runtime report and cable video, then verify normal gameplay exit/retreat on both gates and collect allocation measurements.

### V2.3 A01 camera and crouch / V01–V03 teaching and maintenance dressing — IMPLEMENTED UNVERIFIED IN UNITY
Parent a4300e0. FirstPersonController sweeps the actual top of the capsule on standing and during the rise. Center and camera follow the same realized height. CameraModeController keeps the rig-authored eye roll near vertical and eases toward a leveled horizon through generic full-body clips. Classroom builder keeps the chase room and passage clear and makes Derslik 02 a teaching projection room with a grounded tripod screen, existing deeper worktop and a matched 8 mm projector. Bounds checks protect wall clearance and the projector's footprint. MetroExpansion builder seats the imported paired screwdrivers on the fuse bench, apart from the fuse and report. Three original CC0 Poly Haven glTF downloads, their buffers and maps were verified against every source MD5 and visually inspected from the published previews. Blender FBX reimport confirmed UV/material assignments, grounding and 15,989 / 8,727 / 3,548 triangles. Measured the original desk depth at .460 m at 1.26 m span, so the placement uses the deeper existing metal desk. Catalog, source hashes and licenses are in TeachingAndMaintenance, V23_ART_SOURCES.json and THIRD_PARTY_ASSETS.md. The runtime uses shared materials, existing ASTC, 1K maps and distance culling. Roslyn and diff checks passed. Unity placement/framing, crouch under actual geometry, mobile performance and broader overhaul remain unverified.

### V2.3 V02 material import correction — IMPLEMENTED, SOURCE DATA VERIFIED
The inherited texture exporter wrote RGBA (0,0,0,255) on every pixel of 37 masks across 28 Poly Haven Metro models. Repacked from the original checksum-matched CC0 sources at 256–512 px (R metallic, G AO, A inverse roughness). Matched the PA horn to the upstream Megaphone 01 source (.999 diffuse pixel correlation) and corrected its mask. No new mesh for these 29 repairs. The new teaching tools use the same corrected path and common maps are shared within the projector. Metro, MetroHardware and TeachingAndMaintenance catalogs record actual mapped dimensions. Remaining two BlenderKit cabinet masks need their original ARM or separate material maps verified before repair. See Docs/V23_MATERIAL_REPAIRS.json for every source URL, MD5, model and output size. Unity material and lighting comparisons are pending. Android APK 49080264795 succeeded at ac1ba99 with artifact 16661942971. Independent 49080264829 reached Unity runtime and stage-32-only 49080270030 was pending at the last status check.
