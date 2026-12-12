# THE LAST BELL — Shared Agent Instructions and Project Memory

Last updated: 2026-12-12. Metro Expansion V1.0 is authored; verify the CI run and device behavior before treating it as released. Metro surface textures were replaced with an aged CC0 set.

## Mandatory workflow (Codex, Freebuff and all other agents)
- Read this entire file before starting any task. Inspect current branch, git status, recent commits, relevant source and nested AGENTS.md instructions. Never assume this file is more current than source.
- Preserve existing work and user-approved story. Do not invent story progression, change unrelated systems, introduce paid assets, or discard another agent's changes without approval.
- Implement the requested scope, inspect the diff, run relevant tests and validate actual assets and scene wiring. Do not claim runtime success from static inspection alone.
- Before finishing, update this file in the same change with the current architecture, implemented changes, relevant paths, test/build results, unresolved issues and next handoff. Keep the current-state section accurate and concise; append a dated handoff entry.
- Distinguish verified facts, user-approved plans, hypotheses and untested work. Record exact commands/results, commit or CI links when available. Never fabricate results or store credentials.
- Use the existing working branch unless the user requests otherwise. Do not force-push. If concurrent changes conflict, reconcile safely or report the blocker.
- Report in Turkish to the user; implementation prompts may be English.

## Project baseline
- Repository: yasintake23-tech/THE-LAST-BELL
- Working branch: codex/chapter1-android-polish
- Unity 6000.6.7f1 (b22767f04f04) at `bc5d336`; verify ProjectSettings/ProjectVersion.txt on future revisions. Android is the established APK testing target. PC/iOS are intended targets, not verified release builds.
- Scenes: Assets/Scenes/MainMenu.unity, OpeningCinematic.unity, AbandonedSchool.unity.
- Key systems to inspect: FirstPersonController, ProtagonistAnimationController, OpeningCinematicManager, SeamlessIntroManager, MobileControlsUI, MobileControlManager, MainMenuManager, PlayerHUD, TouchLookZone, MobileHoldButton.
- Git LFS stores large assets. Ensure actual LFS objects are available for Unity imports/builds; pointer-only inspection is not asset validation.
- Story first, then comprehensive visual quality, audio, optimization and bug-fix pass. Preserve mobile controls and existing gameplay.

## Story and gameplay context (user-approved historical baseline; verify current implementation)
- Facility name: Harput Eğitim Tesisi.
- Father returns five years after child's disappearance. Feştek is an electrical interaction device.
- Underground elevator/gas sequence, security puzzles, service corridor, singing animatronic Tıfas, reception/HATTES, maintenance room, flashlight and electrical keycard, classrooms, chase/hiding, Maten activation/conversation, transit corridor and metro station.
- At baseline `bc5d336`, `ForgottenTransit` ends after the station arrival question and records `TransitArrivalFinished`. Metro Expansion V1.0 starts there. The authored endpoint is the eye-closing fade to black after the approved Tıfas rises outside the moving metro window. No story continues past that fade.
- Preserve reception PC progress and exit behavior, Feştek sockets, one-use keycard, elevator interactions, Tıfas presentation and developer/test tools. Historical bugs must be rechecked rather than assumed open or fixed.

## Latest verified technical review
Static GitHub inspection on 2026-12-11, not a Unity runtime test:
- Assets/Characters/Protagonist/Protagonist_AnimatorController.controller: one Base Layer, 12 parameters, IK Pass disabled; turn-in-place states absent.
- Assets/Editor/ProtagonistAnimationSetup.cs: SetupAll builds a seven-layer controller, four masks, registry, imports 52 specified clips and wires scene components. `Assets/Editor/AndroidBuildHelper.cs` invokes it during both batch validation and Android build. Live IK and animation quality still require runtime testing.
- Assets/Resources/AnimationLibraryRegistry.asset: not found on inspected branch.
- Assets/Scenes/AbandonedSchool.unity: Character_Model Animator prefab overrides do not include m_Controller; effective runtime assignment remains unverified.
- Assets/Editor/AnimationImportPipeline.cs uses ModelImporterClipAnimation.events and CreateFromThisModel. Do not blindly convert normalized importer event times to seconds or change avatars without checking API and rig compatibility.
- Assets/Scripts/Player/ProtagonistAnimationController.cs uses broad groundLayers and scaled delta time for grip smoothing. FirstPersonController has two footstep paths with a shared 0.17-second guard. Actual behavior needs testing.
- Priority when animation work is authorized: verify CI setup invocation, generated controller/masks/registry, scene binding, real LFS clips, IK and APK behavior. Do not silently expand story tasks into an animation overhaul.

## Current build/test status
The latest applicable baseline Android workflow inspected was [47633295171](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/47633295171) at `7835795`, before the docs-only `bc5d336`. Unity validation, the ARM64 IL2CPP APK build and artifact upload succeeded in that run. Metro Android runs 48830586577 and 48835230473 reached scene authoring and aborted before APK packaging. Metro runtime remains unverified.

## Handoff log
### 2026-12-11 — Shared memory initialization
- Added this root AGENTS.md to coordinate Codex and Freebuff.
- No gameplay code or Unity assets changed.
- Next: await user scenario, verify latest source and implement only approved scope.

### 2026-12-11 — Metro Expansion V1.0 preflight
- Read the root instructions and the [master story document](https://docs.google.com/document/d/1UzvL_ERAxfyclXYRSIUT-NHOuSum__8TGtOoF6Q8WEg/edit). Fast-forwarded to `bc5d336`. No nested AGENTS.md files were present.
- Existing integration points: `Assets/Scripts/Cinematics/ForgottenTransit.cs` owns station arrival and dialogue; `Assets/Editor/Chapter1EnvironmentBuilder.Transit.cs` and `.MetroArt.cs` build the station and externally sourced three-car train. The train already has separate sliding leaves, threshold anchors and an interior deck collider. `FirstPersonController` moves a CharacterController; `HattesProgress` writes flags through the isolated developer-test session; `DocumentPickup` handles collectible papers.
- The owner expressly approved the existing temporary speech generation method. Generated 51 Turkish clips using locally cached Supertonic 3 and the existing F3/M2 profiles, plus the F2 station PA. The existing arrival question remains in the previous conversation.
- **Scene authoring:** `Assets/Editor/Chapter1EnvironmentBuilder.MetroExpansion.cs` constructs four functional room sectors, 47 m main service run with the observation room and track-side lift barrier, mount points, controls, dialogue speakers, guidance fixtures, physical targets and the train/tunnel wiring. The Transit and Atmosphere builder partials open the left envelope, integrate the existing train and add room-specific fog. The existing Android batch entry runs this builder before validation and APK packaging. Do not hand-edit the generated gameplay scene.
- **Gameplay:** `MetroProgress.cs` owns the 28 sequential checkpoints and isolated test preparation. `MetroExpansion.cs` owns scene-level progression, electrical changes, terminals, door/guide states, item handling and networked rails. `MetroInteraction.cs` delegates reach, contact, approach, and control locks to the existing PhysicalContact system. Two standard Feştek docks use acceptance callbacks for charge and transfer. The item, security clearance and HATTES software continue to use the existing inventory and permission systems. The optional maintenance report uses DocumentPickup and the existing bag.
- **Continue/checkpoints:** `MetroCheckpoint.cs` reconnects the existing scene and inventory when continuing a legitimate Metro save. Mid-travel saves resume at boarding. Test flags remain isolated through DeveloperTestSession. The nine new anchors are installed by the Developer builder and shown in Test Lab through DeveloperCheatMenu.
- **Audio, animation and motion:** `MetroDialogue.cs` plays replaceable narration through room PA sources with existing subtitles and dialogue settings. The voice cue bank and 51 clips live under `Assets/Audio/Chapter2/Maten/Metro/`. `MetroVentMotor.cs` spins the reused rotor on charging power. `MetroJourney.cs` slides doors, retracts the threshold, moves the train, stages the two falls using the existing locomotion triggers, performs Tıfas's window contact on his original rig, and fades out. FirstPersonController receives the train displacement without being parented to the train. `MetroTunnel.cs` recycles 13 authored 18 m segments and expires station art after clearance.
- **Assets:** [THIRD_PARTY_ASSETS.md](THIRD_PARTY_ASSETS.md) records eight KiCad CAD derivatives under CC BY-SA 4.0, the CC0 Poly Haven valve and four PBR maps, two CC0 rail recordings derived from Jidanni, and the owner-approved temporary dialogue. The shipped license notice is `Assets/StreamingAssets/Metro_Third_Party_Notice.txt`. Existing approved sound, environmental models, and animation clips have been reused.
- **Validation completed locally:** Roslyn C# 9 syntax and scope passes, standalone .NET checks against the real 28-stage MetroProgress implementation, exact Turkish text comparison for 51 entries, ffprobe checks for 53 mono 24 kHz Vorbis files, Blender/FreeCAD model import and dimensions inspection. Added generated-scene checks to VerificationSuite for the Metro state guard, voice references, actions, and revised destination/socket counts. Unity Editor and Galaxy A56 were unavailable locally. The old Android run above is baseline evidence only.
- **Next handoff:** Open the Android run for this commit and read the Unity report before claiming compilation or APK success. Play through each Metro phase from story entry and compare with the Test Lab starts. Verify reach, furniture spacing, especially the service observation opening, threshold traversal, moving-platform collisions, paused/resumed rail audio, Tıfas window framing, and Android performance. Time a first-time gameplay run against the 20 minute design target. Preserve the exact fade-to-black endpoint.

### 2026-12-11 — Metro APK scene-authoring repair
- [Android run 48830586577](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48830586577) reached the Unity scene builder. It aborted in `SignTexture` because the Metro Control Centre caption had no matching PNG. The report was therefore not written and the APK build was skipped. `Library` restored successfully from run 47633295171.
- Added all nine Metro captions to `Docs/FacilitySources/build_printed_art.py` and checked in their hashed PNGs and Unity metadata using the existing printed-art style and DejaVu font. The `--metro-only` option selects this set for targeted generation or checking.
- The local caption manifest check passed for all 85 signs; the nine new PNGs were also decoded locally. The replacement run must complete Unity validation and APK packaging before release.


### 2026-12-11 — Metro guide fixture build repair
- [Android run 48835230473](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48835230473) passed the missing-sign point. Scene generation then aborted because the new wall-mounted `industrial_pipe_lamp` was searched for the ceiling pendant's material instance.
- `MetroArt.FixtureEmitter` now resolves an explicit model and material slot. Transit pendants retain `TransitMat00` on `hanging_industrial_lamp`. Metro wall and boarding guides use the emissive glass in `TransitMat01` on `industrial_pipe_lamp`. The guide-specific colour is applied via a separate material copied from the imported glass.
- Local checks confirmed both slots in the actual FBXs and catalog emission maps, the presence of nine relevant catalog packages, valid C# syntax, and the nine Metro sign files. The earlier run restored the Unity Library cache. The new CI result is still needed for scene-generation and APK verification.

### 2026-12-11 — Metro verification and environmental dressing
- [Android run 48838977932](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48838977932) completed scene generation and reported two verification failures. The rail particle renderer lacked a material, and the reception report assertion could select the new maintenance document from its descendants. The APK step was skipped.
- Assigned a persistent rail spark material using the existing localized-effect shader. The reception assertion now requires exactly one document with the existing reception ID and still checks its original title, body, author and page. No validation gate was bypassed.
- Added 36 separate CC0 Poly Haven model packages in `Assets/Environment/External/MetroDressing/`. `Chapter1EnvironmentBuilder.MetroDressing.cs` places the new room and service props. The station builder replaces the decorative reel and the restricted area's visual screens, keeping the existing restriction collider. The expansion swaps the decorative room cabinets and shelving where the new props take their place. Sources and usage are listed in [Docs/METRO_DRESSING_ASSETS.md](Docs/METRO_DRESSING_ASSETS.md).
- Local verification compared downloaded source checksums, reimported all 36 exported FBXs in Blender, checked triangle counts and materials, and matched all source types to placement calls. The Unity suite also checks the placed mesh asset sources and materials. Unity scene appearance, on-device performance and the fresh APK result remain to be verified.

### 2026-12-11 — Metro V1.1 targeted gameplay and layout repair
- Owner APK feedback: poor room/panel placement, broken PC interaction, upward doors, hands visible when opening, hidden Metro destinations and obsolete sectors active at boarding.
- Room doors now use side hinges and skip PhysicalContact. Three PCs reuse HattesTerminal camera, display, controls and exit handling; original physical controls remain fallback. Verifier checks three new and two legacy HATTES terminals.
- Moved transfer/charging controls toward rear walls, grounded misplaced props, added existing approved office furniture and route cabinet supports. No new external assets downloaded; full visual overhaul not claimed.
- Nine Metro destinations exposed in ordinary cheat menu with isolated test preparation. Boarding closes the station portal while keeping Metro active and deactivates off-path reception/corridor/admin/classroom branches; reversible for developer testing, not permanent memory unloading.
- Static source edits only; Unity, visual review, APK, runtime interactions, collision and FPS still unverified. Preserve story endpoint.

### 2026-12-11 — V1.1 follow-up: PC isolation, measured mounts and train lighting
- Metro HATTES no longer enters the reception MATEN menu after activation, nor overwrites reception objectives; restored the original computer reach profile/housing and turned the barrier monitor toward the aisle. Direct non-hand actions bypass unnecessary IK planning but retain distance/raycast checks.
- Distribution/charging/route cabinet positions are calculated from actual imported model bounds. Spare fuse/report share a measured workbench. Reused already imported industrial cable, duct and emergency fixture assets in the tunnel pool; improved existing carriage practical intensity/range and near LOD threshold. No new Internet asset acquisition claimed.
- Source changes only; verify all placements, clearances, graphics, generated scene and actual APK. Old sections are inactive, not physically unloaded. No story continuation.

### 2026-12-11 — Metro aged surface pass (Freebuff)
- Fast-forwarded the workspace to `3b87b64` before any asset work. Earlier analysis in this chat ran on `7835795` and never saw Metro Expansion; that mistake is closed.
- Replaced all seven environment surface sets under `Assets/Environment/External/Metro/Surfaces/` with aged CC0 Poly Haven textures: `dirty_concrete`, `concrete_layers`, `green_metal_rust`, `metal_plate_02`, `gravel_concrete_03`, `painted_metal_shutter`, `dirty_tiles`. Folder names, file names and `.meta` GUIDs are unchanged, so the builder, tinting and import settings keep working.
- Added `Tools/metro_textures.py` (download + ARM repack to R=metal, G=AO, A=smoothness). All maps are 1024 px. Sources and authors are recorded in [Docs/FORGOTTEN_TRANSIT_METRO_ASSETS.md](Docs/FORGOTTEN_TRANSIT_METRO_ASSETS.md).
- Verified: script ran with exit 0, all seven folders rewritten, every `MetallicSmoothness.png` is RGBA 1024×1024, and `git status` shows only the four map files per folder plus the two new tools/docs. Visual in-scene result, lighting balance and Android performance are NOT verified; Unity Editor and a device were unavailable.
- Next: run the Android/Unity validation, then judge the aged palette in Play Mode and adjust the surface tints in `Chapter1EnvironmentBuilder.Transit.cs` if a room reads too dark or too warm.

### 2026-12-11 — Aged palette tint correction (Freebuff)
- The dark tint values were tuned for the previous light surface maps. On the new grime-heavy albedo they multiplied down to muddy grey, so every Metro tint moved to roughly 0.85–0.95 (corridor floor 0.91, station wall 0.91, platform 0.89, ceiling 0.85, roof 0.81, painted steel 0.87–0.89).
- Files touched: `Assets/Editor/Chapter1EnvironmentBuilder.Transit.cs` (surface tints only, no geometry, no logic).
- Static audit of the Metro chain: `MetroProgress` stages, the four room doors, the fuse/power/switch chain, the barrier lock sequence (`ServiceAccess → BarrierDiagnosed → BarrierUnlocked → BarrierRaised`), the two route terminals and the ride hand-off all advance exactly once, so no dead end was found in the stage machine.
- NOT verified: Unity compile, in-scene brightness, grip/IK poses, object-to-wall clearances and the APK. A fresh CI run is required.

### 2026-12-11 — Metro dead-lock and animation timing pass (Freebuff)
- Fixed a real save lock: `MetroExpansion.Restore` set `ready` only from `TransitArrivalFinished`, so any Metro save without that legacy flag left every interaction disabled. `ready` is now also true when `Stage > Arrival`.
- Fixed a real fall-through: `Refresh` deactivated a room sector as soon as the story no longer needed it, even when the actor was standing inside. `OccupiesRoom` keeps the sector the actor stands in active.
- Added a watchdog: an interrupted action or intro focus can no longer disable interaction for good (15 s / 30 s ceilings).
- Sound: the metal knock played on every interaction. It now plays only for moving hardware via `Mechanical(action)`.
- Animation: the two ride falls used 1.18 s while the camera fell in 0.78 s, and the get-up took 1.44 s while the camera rose in 1.01 s. Durations now match, and `MetroJourney` resets `ProtagonistAnimationState` on disable so the actor cannot return prone.
- Not changed: room layout, PC placement and the four rooms' dressing. Those need a visual pass in Unity; this pass is source-only.
- NOT verified: Unity compile and the generated APK. Next run must confirm both.

### 2026-12-11 — Metro station and carriage corrections

- `Chapter1EnvironmentBuilder.Transit.cs` uses subdued CC0 concrete with larger UV scales, independent technical-room materials and corrected station sign and PA mounting. `Chapter1EnvironmentBuilder.MetroExpansion.cs` places the external cabinet housings, aligns guides and breaker signage, mounts the service handwheel to the sill, registers the two quest items and wires the player carry interaction and carriage ending. The middle-car FBX now omits the four center-aisle poles. The original train source, licensing and derivative changes are tracked in `THIRD_PARTY_ASSETS.md`.
- `MetroExpansion.cs` restores the spare fuse and data module through the existing inventory from the current stage. `MetroProgress.cs` tracks early spare collection separately so the fuse may enter the bag before the cabinet is open. `MetroCheckpoint.cs` clears the early marker on New Game. `MetroQuestItem.cs` preserves each existing physical instance over storage, equipment and installation. The socket objects stay active through withdrawal and later stage changes. The rail barrier sequence is diagnosis, mechanical lock, console and station return, with objectives keyed to the real stages.
- `MetroCable.cs` maintains fixed connector endpoints using a bounded chain with gravity, damping and collision sweeps. `MetroInteraction.cs`, `PhysicalContact.cs` and `CameraModeController.cs` handle crouched reach, moving grip and near-body visibility. `FestekSocketInteractable.cs` gates insertion separately from an already docked item's activation and retrieval.
- `MetroJourney.cs` stages the approach and cast in the carriage frame while platform deltas carry the actor. The new ending is: rail sparks, Tıfas rising at the side window and striking the glass, backward camera fall, muffled MATEN, black, and a white card reading `İyi misin?`. The two stingers are licensed online recordings, separate from the previously approved temporary voice bank.
- Validation available in this workspace includes Roslyn syntax/scope checks, source and Unity asset file audits, FBX geometry inspection in Blender, Vorbis decoding, Git LFS pointer/object checks and progression harness checks. Unity play mode, Android controls and performance cannot be measured locally. Use the existing developer destinations to test early fuse pickup followed by checkpoint restore, insertion and withdrawal in the energy room, the rail console/handwheel/console path and the finale from different passenger positions. Inspect the physical mounts and the detached free camera on the rebuilt APK before judging placement.

### 2026-12-12 — APK screenshot-based Metro repair
- Owner supplied 11 screenshots: cable silhouette/hold, dark and open service walls, PC overlap, dead terminal interaction, and upper-right-only white finale card. Also reported blocked boarding, oversized tunnel geometry, repeated interactions, audio mismatch, detached walk camera and too-fast Tıfas strike.
- Stage-aware prompts and non-IK-dependent cable insertion, buttons, parts, camera inspection and terminal actions; optional physical-contact fallback for cable pickup/wheel/panel; carry wrist pose; explicit switch objectives and distinct existing clips. Added measured PC collision, enlarged targets, closed corridor wall gaps and moved props inward. Cable uses camera-facing rounded strip with slack and floor correction.
- Increased train width/height 7%/8%, calculated boarding bridge against deck, moved/sized tunnel props, added moving cabin lights and carriage-only light exclusion. Reused existing approved models/sounds; no new Internet acquisition claimed. Tıfas waits 7.6 s before strike; walking uses real camera plus scripted gaze, full overlay anchors fixed, existing tension cue. Preserve all original Metro stage keys and latest ending.
- Static source inspection and Git changes only; Unity runtime, contact poses, lighting, collisions, FPS, and actual APK require verification. The screenshot issues are not declared resolved until device tests. Previous areas remain reversibly inactive, not unloaded from memory.

- Follow-up: quest prompts now do not disappear solely because IK planning fails; close-range, stage-gated physical-action fallback retains pickup/seat/turn gestures. PC sessions only open for relevant stages, service entry returns and observation west wall closed, room/corridor lighting strengthened, boarding pair derived from matching imported leaf names rather than two independent nearest leaves. Added positive generated-scene checks for repair geometry and moving cabin lights. These are CI assertions, not a completed Unity/device test.

### 2026-12-12 — Metro physical scale, HATTES and cinematic refinement
- Owner screenshots show oversized hydraulic equipment, floating controls, dark/gapped corridor, misaligned cable grip, props crossing the train, poorly seated broom, redundant route puzzle. Explicit new lore: MATEN placed a right-ear communication device during the scan; use a radio-like voice away from PA speakers.
- Normalize imported valve mesh sizes against an independent mount frame (0.30 m body, 0.24 m wheel), center CAD meshes to explicit human-scale sizes, mount switches closer to cabinet faces, replace floor signal masts in distribution room with mounted indicator lights. Re-seat tilted broom using bounds, resize gas mask and relocate rack. Check actual train mesh lateral clearance against station hardware and pooled tunnel props; raised barrier disappears from departure stage onward. Existing licensed assets retained.
- Remove nine physical duplicate/retired targets, including route PC's three buttons, control/barrier fallback buttons and route module interactions. Three HATTES sessions retain existing SecurityTerminalControls four-way/BAS navigation; screen controls no longer directly trigger via world raycaster. Route PC performs a timed four-step diagnostic handshake with the existing saved stage keys, including resumed intermediate saves; legacy module hidden and removed from bag. No other story progression removed.
- Cable uses calibrated left-hand socket and tension-only constraints; right-ear radio uses high/low-pass audio and stereo pan when no nearby active PA. Finale uses actual face tracking, bounded physical retreat, gradually increased exterior spot, reused player reaction 'Maten?' and smoother fall. Existing ending and 7.6 s strike retained.
- VerificationSuite adjusted for intentional removed targets and real valve span. Source review only; actual Unity import, lighting, camera and contact animations require CI and device testing. No new models/voice recordings downloaded, no general animation-system overhaul. Previous APK run 48958197882 succeeded but owner feedback confirms it was not a runtime-quality pass.
