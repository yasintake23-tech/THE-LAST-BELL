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

### 2026-12-12 — Metro V1.4 owner screenshot repair (issue #2)
- Seven new owner APK screenshots show disconnected cable palm, poorly mounted cabinet controls/monitor, floor z-fighting at service entry, obsolete elevator hardware, broom/wall gaps, dark low hydraulic wheel, unrelated lamp and severe cabin light hotspots. Issue #2 tracks all 14 reported shortcomings plus hydraulic animation and clear glass. Do not close until device acceptance.
- Calibrated grip API returns solved wrist/palm contact with the actual cable profile. MetroExpansion runs at execution order 100 after protagonist rig 80; MetroCable at 110 after the plug attachment. Cable pickup and insertion use profile-specific contact; 28 physics nodes and bounded midpoint interpolation; narrower matte rubber. No general protagonist material changes (clothing shine remains open).
- Hydraulic body mount at 1.19 m, real rim anchor and corrected thinnest-axis wheel orientation; approach/contact must succeed, then settle, three controlled 110-degree turns, two open-hand regrips, release, and only then advance. On failed contact no automatic progress. Transparent glass alpha .065, nonmetal, no shadow casting, physical collider retained. Added sill support and task lighting. Need actual runtime animation/hand reach checks; orientation based on mesh bounds, not Blender visual review.
- Entry floor gap only .265 m; replaced exposed elevator rail with hinged service leaf/jamb and added missing corridor-observation threshold walls/roof. Broom re-seated by transformed bounds. Cabinet buttons/receptacle use mount plates, readout CRTs placed on desks, matte local finishes. New station guide light replaces inappropriate imported lamp inside passenger car. Exterior lights exclude carriage render layer, cabin lights dimmed and limited to carriage, intermediate corridor light banks improve coverage. Existing approved assets only.
- VerificationSuite adds checks for rim, glass, threshold and cabin lamp regression. Source audit only; Unity build, generated scene, full route clipping, character material polish and mobile visual/animation test remain pending. Preserve V1.3 route handshake and story. Issue https://github.com/yasintake23-tech/THE-LAST-BELL/issues/2 remains open.

- V1.4 follow-up: cable seating uses the real PhysicalContact approach; suspend carry IK during approach and restore after failure. Wheel checks actual calibrated grip within 7 cm before turning, uses a tangent-derived wrist frame and closer approach. Metro-only clothing material property overrides lower top/bottom gloss and restore when leaving the sector; cabin practicals also illuminate actor renderer layers. Side hardware constrained to available railway clearance and added measured corridor wall conduit. Device visual checks still pending.

### 2026-12-12 — Independent Visual QA bootstrap
- Owner explicitly prohibited changes to existing APK build system. Added only .github/workflows/visual-qa.yml and Tools/VisualQA sources/docs; Android workflow and tracked Assets unchanged. QA sources copied into disposable runner checkout. Separate concurrency/cache scope; no Android build invoked.
- Build temporary Linux development preview using existing authoring pipeline, render under Xvfb/Mesa OpenGL, reuse developer menu/studio, capture Metro stage views and attempted cable/wheel interaction plus accelerated finale. Upload real PNG/MP4 (silent) and runtime logs. Initial implementation not yet validated; no actual images or video claimed. Full route progression, audio capture and automatic geometry checks remain future QA work. See Tools/VisualQA/README.md.

- Visual QA run 48968756233 failed during scene loading due to Docker /dev/shm exhaustion (1 GiB). Separate QA workflow now wraps Docker run/create to request 6 GiB shared memory on its disposable runner. Existing APK workflow unchanged. Retry pending; no visual output verified.

- Visual QA run 48971382532: Unity logged `Visual QA build: Succeeded` and `Build succeeded`; the GameCI output directory was empty because custom builder wrote to build/VisualQA instead of GameCI's target path. Align customBuildPath/buildName/buildsPath and discover actual executable before launch. Shared memory fix validated at build stage. No runtime evidence yet. Android CI untouched.

### 2026-12-12 — Owner screenshot repair and Visual QA cleanup recovery
- Reviewed failed Visual QA run 48973460859 / job 150629358125: Unity reported success and listed the actual Linux executable, player data and library; GameCI returned exit 1 after license return errors. QA-only workflow now requires a success marker from BuildPipeline plus actual player output before launching even if the wrapper fails; runtime exit/report and PNG evidence remain mandatory. Licensing cleanup itself remains unresolved; Android workflow unchanged.
- Replaced the articulated door guide with the existing licensed enclosed security-light model, mounted against the measured station wall; guide light remains stage-controlled. Reduced plug/receptacle to 75 mm, adjusted seat and left-hand clearance/closure, and matched pickup/seat grip dimensions. Removed upright hammer, loose circuit board, broom and cleaner from the problematic areas; remaining table tools rest on their measured broad face. Closed the approximately 0.175 m observation front/corridor junction gap by extending the existing front wall west, not blocking the entrance. Verification expects the 32 intentionally retained dressing assets and rejects the four retired placements.
- Static targeted replacement checks only; Unity import, actual model orientation, finger penetration, lighting, visual acceptance, APK and QA runtime pending. LFS CAD mesh contents unavailable to this connector. Prior areas are still reversible inactive objects, not unloaded; broader memory lifecycle/refactor and other historical warnings are not addressed by this patch. Preserve story, Android pipeline and issue #2 until owner acceptance.

### 2026-12-12 — Visual QA Linux player ownership repair
- Run 48976566512 / job 150639277150 passed the Unity build, success-marker check and host graphics-tool installation. It failed before launching the player at chmod: Operation not permitted, because the Docker-produced executable is owned by a different UID. No player runtime report or visual output was produced.
- QA workflow now normalizes ownership of only the disposable Linux player directory to the runner UID/GID, changes execute permission only if necessary, verifies executable access and prints the player log tail on nonzero exit while preserving the exit code. Unity success-marker and runtime evidence gates remain mandatory. No APK workflow or gameplay changes.
- Static replacement verification only; retry must prove actual player launch and runtime capture. Previous license cleanup warning remains a separate issue. Do not claim visual or Android acceptance from this fix.

### 2026-12-12 — Quality Overhaul V2.1 baseline
Follow Docs/QUALITY_OVERHAUL_V2_PROGRESS.md for checkpoints and current acceptance gates. First repair the independent Visual QA runtime discovery failure in run 48982188981. Retain the current route handshake and the white “İyi misin?” ending. No gameplay, build or asset edits at this checkpoint.

- Q01 bootstrap checkpoint after 4e9ce0f. Independent Linux QA restores touch-root startup for menu installation and checks pickup state. See the V2 progress ledger for tests and pending runtime verification.

- V2.1 B00/A01/AU01 parent bf17286d. See Docs/QUALITY_OVERHAUL_V2.md and progress ledger. Independent VisualQABuild.Inventory exports regenerated scene paths, component references, lighting, models, audio and animation data to qa-output/bindings.tsv before runner injection. Source syntax and audio headers checked, actual bindings and capture still pending. Do not infer runtime behavior from headers or teleport tests.

- V2.1 Q01/Q03/AU01 after 6025353. Tools/VisualQA/README.md documents optional TLB_QA_STAGE, mix validation and progress.txt. Independent workflow muxes real offline samples. FFmpeg fixture passed, missing mix rejected. Check latest player artifact before accepting any visual or audio result. Developer jumps do not establish normal progression.

- A04 after 0efda37. DoorInteractable, PlayerInteractor, InteractionRuntimeChecks and VerificationSuite changed for direct ordinary leaf motion and occupancy. Do not reintroduce hand ownership. Syntax checked only, verify the blocked sweep and inspect for duplicate geometry in real captures. No changes to Feştek, security gates or lockers. See V2 ledger.

- S11 after e42bd97. Regenerate station with Chapter1EnvironmentBuilder.MetroExpansion.Guide for the typed MetroGuideLamp[] bindings used by MetroExpansion.ApplyGuide. Five portal lamps and a moving boarding lamp use the existing Poly Haven glass slot. VerificationSuite checks six fixtures. Blender hierarchy and fade arithmetic checked, runtime and mount still pending. See V2 ledger.

- V2.1 S13/AU01 after 59cde97. MetroJourney.Window.cs owns seven window beats. MetroJourney.Reveal/hold/fall/fade use StepWindow. TifasCrawl.PerformWindow is window-specific. Chapter1EnvironmentBuilder.MetroExpansion wires emitter sources. Three LFS WAVs with meta and permissions in THIRD_PARTY_ASSETS.md. VisualQARunner requires Complete and measures approximate digit gaps. Recheck skinned geometry and audio on film. No new dialogue or endpoint. See ledger for actual checks.

- V01/V02 after c023fc1. Art targets and cloth data in Docs/QUALITY_OVERHAUL_V2.md. Top and Bottom shared materials and packed map import now own the prior Metro finish across zones. MetroExpansion no longer overwrites property blocks. Material GUIDs verified, no visual acceptance yet. Check ledger before resuming.

- Q01 after 9c79c23. Bootstrap works in Linux run 48987890618 but stage 31 rejected. DeveloperCheatMenu.LoadDestination now accounts for activation callbacks changing child states. VisualQARunner.Jump reports reason and location. 32 chain simulations and syntax passed, runtime retry pending. Do not skip physics checks. See progress ledger.

- P02 after 653d17d. Chapter1EnvironmentBuilder.Transit and MetroJourney.Audio.cs/MetroJourney.cs filter prior dialogue, release clip data gradually and restore before earlier area activation. Test in normal progression, not HİLE. No geometry unloading or measured memory claim. See V2 ownership analysis and ledger.

- S12 after 9070f55. MetroInteraction and MetroExpansion.HandleCable now require real contact. Builder and VerificationSuite use XT60 tail marker and aligned axes, crouched pre-seat. CAD extents and syntax checked. No runtime acceptance. QA 48989742987 aborted during compilation without CS location in CLI logs. See ledger and check next diagnostic before assuming cause.

- Q01 after 985dd1c. VisualQABuild.cs uses Unity 6000.6 EntityId for unresolved references following QA 48990221498 CS0619. Verify bindings.tsv and first failed capture in successor. APK pipeline unchanged.

### FreeBuff handoff 2026-12-12 — explicit owner stop at 8% quota
Partial V2.1 only. Last source SHA 7507894c06334bc7884b8b70d42d8aa171c1a314 confirmed remote. No uncommitted code. Read Docs/QUALITY_OVERHAUL_V2_PROGRESS.md section “FreeBuff resume point” for the exact 35-file manifest, commit map, evidence, open work and run links. No development until owner resumes. This commit only updates these two documents.

- Implemented, pending runtime acceptance: Tools/VisualQA runner/build and independent workflow, DeveloperCheatMenu sector recheck, DoorInteractable/PlayerInteractor and editor checks, MetroExpansion/Transit builders, guide glass, MetroInteraction cable contact, MetroJourney audio/window partials, TifasCrawl, three CC0 WAVs with THIRD_PARTY_ASSETS.md and protagonist material/mask metadata.
- Verified only as recorded in ledger: source checks, media fixture positive/negative, LFS checks, CAD measurements and one Linux bootstrap. 48987890618 failed jump 31. 48990221498 failed VisualQABuild.cs:84 CS0619. EntityId replacement passed syntax only. Independent QA 48991206007 on 7507894 and Android 48990895241 on 985dd1c both in progress at snapshot. No release, frame, FPS or device claim.
- On authorized resume check these once and inspect actual evidence. Resolve QA before visual acceptance. Test 31/32 and restored boarding 38/39 for possible opening/departure overlap. Geometry retirement blocked by shared ownership. A01–04, S01–13, V01–03, AU01, P01–02 and Q01–04 remain incomplete as detailed in ledger. Keep original story endpoint, protected Feştek motion and APK workflow unchanged.

### 2026-12-12 — V2.2 resume: QA gate repair, boarding interlock, window catch-up (FreeBuff)
- Owner authorized resume after the quota stop. Branch descendant of `daf98e4`, clean tree. No Unity, dotnet, ffmpeg, Blender or gh in this VM; QA artifacts are not downloadable (401), only run state, job steps and check-run annotations are readable.
- Evidence: APK [48990895241](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48990895241) on `985dd1c` is green end to end — Unity compile, scene generation, enforced validation report, IL2CPP ARM64 APK and upload. Independent QA [48991206007](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/48991206007) failed at the player-certification step with a 41 KB artifact, so it produced no frames.
- `Tools/VisualQA/VisualQABuild.cs`: the certification marker was never written because the data-folder test used `Path.GetFileNameWithoutExtension`, which turns `VisualQA.x86_64` into `VisualQA.x86`. The `.x86_64` suffix is now removed explicitly before the `_Data` lookup, and the build logs the executable and data-folder state.
- `.github/workflows/visual-qa.yml`: wipes `build` before authoring, prints the build tree, checks each required player file, finds the `*_Data` folder by name, and reports the missing file as an annotation. Gate strength unchanged; Android workflow untouched.
- `MetroJourney.StepWindow` now consumes every strike marker a frame crosses instead of one, so slow frames cannot compress or skip blows. `MetroJourney` gained `DoorsMoving`/`BoardingReady`; `MetroExpansion.Update` and `Depart` wait for settled doors so a restored or early passenger cannot close the doors while `OpenDoors` is still running.
- Not verified: C# compilation and any runtime or visual result. The next QA run must show a green build step and real PNG/MP4 before A04, S11–S13 or any visual claim is revisited.

### 2026-12-12 — V2.2 S05 mascot continuity and S13 fixture light (FreeBuff)
- `FacilityMascot` now keeps performing between lines: the last gesture eases out over 1.15 s, and breath, weight shift and servo idle drive the torso, head and shoulders across the whole 62.64 s song. Head tracking toward the player continues at reduced weight outside the two greeting lines. Envelope rate checked (2505 bytes / 62.64 s = 40 Hz); the timeline's 16 phrases and their boundaries were re-read and are unchanged.
- `MetroJourney.Window` now changes only the finale lamp intensity. The mounted housing no longer rotates, so a fixture cannot swing away from its bracket during the attack.
- Elevator shake reviewed and left alone: the first descent uses the stronger `ElevatorMotion.Offset(..., true)` profile and the singing lift the calmer `false` profile.
- Not verified: no Unity compile, no captured frames, no listening. Static checks only.

### 2026-12-12 — V2.2 footstep sync and boarding restore (FreeBuff)
- `FirstPersonController` had two footstep producers on one shared timer: the rig's animation event and a pure distance rule. When the distance rule fired between real footfalls, steps audibly slid against the walk cycle, and a dropped event left the two out of step. Animation events are now the timing source and the distance rule only acts as a fallback after 1.45 expected strides without an event.
- `MetroExpansion.Restore` replayed the whole boarding door opening, including its travel sound, on every restore or sector reactivation. It now opens only when the doors are not already open. `MetroJourney.OnDisable` keeps the open state instead of clearing it and only releases the moving flag.
- Not verified: no Unity compile, no captured frames, no listening. Static checks only.

### 2026-12-12 — V2.2 restore and reset defects (FreeBuff)
- `MatenFirstContact.ReadCheckpoint` restored only the dialogue cursor, so a save after the scan reloaded with the housing shut and the beam dark. It now restores the open scanner state without replaying the animation.
- `ProtagonistAnimationController.ResetAnimationState` rebound the rig but left the one-shot triggers latched, so a released rig could replay a fall. It now clears the fall, get-up, stumble, startle, flinch, door, pickup and interact triggers and the cinematic flag before rebinding.
- `MetroExpansion` gained a boarding watchdog: if the door coroutine is interrupted and the doors are neither open nor moving for 5 s at the boarding stage, it starts the opening again. No stage advance is forced.
- Visual QA diagnostics now also publish the tail of the Unity log as annotations on failure, because the build log itself is not reachable from the public API.
- Not verified: no compile, frame or device evidence.

### 2026-12-12 — V2.2 switched-off fixture albedo (FreeBuff)
- `FacilityPowerManager.SetFixtureEmission` now restores the fixture's original albedo when the emission goes dark and reuses one property block, so a switched-off tube no longer keeps the powered white tint.
- The V2 ledger now lists the tasks that need Unity Editor or a device explicitly, so the next Codex session does not have to rediscover them.
- Not verified: no compile or visual evidence.

### 2026-12-12 — V2.2 P0 cable pickup regression (FreeBuff)
- Owner APK test: the energy-room cable pickup animation cancelled before collection, which blocked Metro progression.
- `MetroExpansion.HandleCable` no longer interrupts on an IK tolerance. Pickup takes the cable after a 0.30 s beat and lifts it to the carry anchor; seating blends the plug into the existing socket transform. `CarryCable` falls back to the carry anchor when the rig cannot solve. `Available(PickUpCable)` dropped the animator-socket requirement.
- Added `TryFallbackPickup`/`FallbackPickup`/`CableInSight` and wired them into `MetroInteraction` for both contact start and contact failure. The fallback keeps the stage, 2.6 m reach and a line-of-sight raycast, so walls still block it.
- The hydraulic wheel no longer aborts when the rim calibration misses; the mandatory barrier lock continues with the authored pose.
- Static balance and whitespace checks only. No compile, runtime or device evidence. Feştek animation, story and APK workflow unchanged.

### 2026-12-12 — V2.2 interaction gate and Tıfas crawl weight (FreeBuff)
- `PhysicalContact` no longer fails a precise button/paper/card grip when the fingers miss, as long as the planned reach stays clear. Other mandatory interactions use the same gate.
- `TifasCrawl.Pose` gained planted-hand weight shift, a level-seeking head counter-rotation, a jaw secondary motion and a millimetre-scale palm plant absorb.
- `MatenFirstContact` keeps the scanner hatch open after a completed scan, matching the restored-save appearance.
- Static balance checks only; no compile, frame or device evidence.

### 2026-12-12 — V2.2 crawl finger contact and carry cost (FreeBuff)
- The crawling cabinet's fingers close on the plant and open in the swing; the plant sound now matches closed digits.
- `MetroExpansion` caches the player capsule for the per-frame cable carry pose instead of a repeated `GetComponent`.
- Static checks only; no compile or visual evidence.

### 2026-12-12 — V2.2 owner requirements: scanner closure, sector retirement, metro door trim (FreeBuff)
- MATEN scanner now follows the owner-approved closure: after the 7 s scan the hatch closes on `AnimateScanner(false)` with the existing mechanical travel clip, the optics go dark and `opened` becomes false. `ReadCheckpoint` restores the closed, inactive housing and never replays the scan. The earlier "keep the hatch open" decision is reversed.
- New `Assets/Scripts/Gameplay/SectorRetirement.cs` owns the completed-area lifecycle. A sector has an interior root, one door, one reception-side exit threshold and a completion flag. When the flag is committed and the player is past the threshold and clearance, the door closes and locks, the root is deactivated, destroyed, and `Resources.UnloadUnusedAssets()` is awaited. `Profiler.GetTotalAllocatedMemoryLong()` is logged before and after as evidence. Retirement state is stored per key in `PlayerPrefs` and re-applied in `Start`, so a load never shows a retired interior. `MetroCheckpoint.StartNewGame` clears it.
- `SecurityAccessDoor.ClosePermanently`/`LockPermanently` and `DoorInteractable.ClosePermanently` provide the permanent lock; all reopen paths (`Authorize`, `OpenFromStory`, `RestoreStoryDoor`, developer open, classroom `Start`) now refuse a locked door.
- `Chapter1EnvironmentBuilder.Administration` moves every interior part into `Administration_Sector_Interior`; the door frame and leaf stay on the portal. `Chapter1EnvironmentBuilder.Sectors.WireSectorRetirement` registers the administration and classroom sectors with the reception-side thresholds. Both retire on `ClassroomsTifasCleared`, because the service room and workshop share that corridor.
- Metro departure: `MetroJourney` still hides the station at 149 m, but the destruction now runs after the fade to black through `SectorRetirement.ReleaseSet`, so no live PA speaker or guide light disappears mid-cinematic. `ClassroomRoute` and `MetroJourney` are null-safe against released roots.
- Metro corridor door: the sealed-portal art added 2–5 `Station_Door_Formed_Stiffener` bars and a `Station_Door_Lock_Case` proud of the leaf face. On a swinging leaf they swept through the fixed jamb, headframe and wall, which is the reported "wooden bars". They are removed from every metro leaf, remaining leaf details are flushed to the leaf face, and the hinge now pivots 14 cm inside the room. The builder throws if a moving portal still carries sealed trim.
- Not verified: no Unity compile, no scene generation, no APK, no device. APK run 150718413097 on `f62535b` failed with "Unity validation did not produce Logs/ci-validation-report.txt"; the cause was not readable from the public API. The next run must show a green Unity step before any of this is treated as working.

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

### 2026-12-12 — V2.3 reception transit entrance
- Started from 88a729c after reviewing V2.1 and V2.2 history. Its APK run 49012342818 succeeded. Owner still observed a pop at the reception entrance.
- Transit builder keeps the first architectural bay under a fixed vestibule separate from the activated corridor and moves the leaf along a pocket behind the façade. ForgottenTransit prepares the remaining corridor during closed-door authorization. VerificationSuite checks authored geometry and the QA stage 25 video logs per-frame structure stability from the actual gameplay camera.
- Syntax checks passed. The generated scene, recorded opening and device result remain pending. Next priorities are retirement ownership, then cable seating. No new external assets.

### 2026-12-12 — V2.3 cable socket
- MetroInteraction sends the valid cable action to MetroExpansion.TrySeatCable. The same reach profile, a front-side check and a solid-world sightline protect the socket. MoveCableInHand advances along the pre-seat and plug axis, then commits exactly once. IK follows the connector and cannot veto its installation. Focus is released on completion, disable and restore. Approved Feştek code untouched.
- Stage 32 QA now checks out-of-range refusal, seated position and rotation from an offset stance, and Restore. Roslyn C# syntax and git diff --check passed. Runtime, charging handoff and visuals are pending.

### 2026-12-12 — V2.3 normal-play sector ownership
- SectorRetirement now reports why each entrance is waiting, blocked, closing, locked or released. It tests the actual exit plane and individual colliders instead of the union of all interior bounds. Administration requires the used card, recovered flashlight and available HATTES Feştek. Classrooms require the finished encounter and player clearance.
- At station entry ForgottenTransit begins permanent closure as soon as the player clears the portal. The original dialogue trigger remains farther onto the platform. MetroJourney releases obsolete owned siblings and school roots, keeping the active station ancestors and shared systems. After departure, the existing travel clearance releases station rooms while preserving the rail approach shell, train and tunnel. This uses destruction and Unity unused-asset collection. Shared assets may remain live.
- Builder and VerificationSuite validate protected scene ownership. Roslyn syntax on the 12 touched C# files, git diff --check and Git LFS pointer check passed. Normal route closure, checkpoint reactivation, actual memory delta and performance remain unverified.

### 2026-12-12 — V2.3 locomotion, singing and targeted QA
- FirstPersonController feeds the animation blend tree actual local capsule displacement, excluding moving platform transport and blocked motion. Guided cinematics use the same locomotion and footstep clock. ProtagonistAnimationController samples walkable ground without self-collider masking and smooths bounded sole/normal correction.
- FacilityMascot now eases arms and head out of each phrase, shapes the jaw from the existing speech envelope with asymmetric attack/release and follows through at the wrists and fingers. Song, lighting and approved Feştek remain intact.
- Manual Visual QA accepts a stage input. Stage 22 records MATEN and checks both leaves and light before/after the scan and restore. Stage 25 records the normal opening from its authored story anchor. Syntax, local scope and YAML checks passed. Visual evidence and runtime regression pending.

### 2026-12-12 — V2.3 workshop and transit materials / QA compile recovery
- Four verified Poly Haven CC0 PBR sets now distinguish the route, vault, technical rooms and insulating floor. A Blender-reimported industrial microscope replaces workshop dummy hardware and desk clutter. Placement checks use the actual bench and installed mesh bounds. Sources and hashes are in THIRD_PARTY_ASSETS.md and Docs/V23_ART_SOURCES.json.
- Independent QA 49037607971 compiled C# and rebuilt the scene, then stopped in Inventory at VisualQABuild.cs:66 with MissingComponentException. Harput_Plaque_Lettering is a TextMesh renderer without a MeshFilter. Inventory uses guarded mesh lookup and continues to record text, line and particle renderers. No APK workflow changes.
- Source preview in Blender and local checks passed. No actual gameplay recording or on-device visual result. Continue with stage 25, stage 32, scanner and normal retirement evidence, then broaden the art and audio passes.

### 2026-12-12 — V2.3 early fall handoff and localized hardware foley
- ChapterFinale snapshots the evaluated humanoid pose before starting the fall clip and blends bones into the first .29 s of motion. The cinematic camera uses the eye frame through impact and blends back on gameplay handoff. No change to beat order, authored motion clips or Feştek recovery sequence.
- MetroJourney, MetroExpansion and SecurityAccessDoor use localized recordings at the moving carriage leaves, transfer panel and retirement lock. Three verified PDSounds recordings are documented in AUDIO_PROVENANCE.json, THIRD_PARTY_ASSETS.md and the shipped notice. Existing dialogue kept.
- Roslyn syntax/scope and audio decode/peak checks passed. The exact motion and sound sync requires gameplay capture. Stage 25 QA 49039054899 was dispatched from 1eac1bd; Android 49039046688 for that SHA remains in progress. See ledger.

### 2026-12-12 — V2.3 atmosphere after sector release
- RoomAtmosphere caches the authored entrance boundary before earlier scene roots can be destroyed. Interior lighting and camera clear settings are only written when crossing that boundary or a zone edge. The selected weak industrial dust practical is updated only in the relevant zone. Removed the unused geometric haze path.
- The atmosphere builder reduces reception fog density from .022 to .015 and the classroom corridor from .030 to .021, before the existing 1.4 multiplier. Exterior sky, lamp settings and singing freight cabin values are preserved.
- Source checks passed. Look for indoor sky flashes after Metro arrival and tunnel departure, compare silhouette contrast and record representative Android frame times. No measurement or visual acceptance yet.

### 2026-12-12 — V2.3 cable posture, station seal restore and window weight
- MetroExpansion adds bounded bend and stand recovery to the direct seating path. Uses existing close-contact body masking in first person and releases the camera and pose on restore or disable. Seating authority remains the connector position and valid interaction.
- ForgottenTransit persists the final portal lock only once closed. When restoring a save the confirmed platform crossing closes instantly in the saved pose. MetroCheckpoint clears the new key for New Game. Development overrides still retain the test world.
- MetroJourney.Window and TifasCrawl stagger the two reaching hands, shift shoulder load onto the braced side and roll the cabinet through each authored strike without changing the seven timestamps. Existing endpoint and closed glazing retained.
- The full gameplay sequence is not runtime-verified. Ten isolated .NET progression assertions passed against the production MetroProgress/HattesProgress/DeveloperTestSession sources with a PlayerPrefs stub. The tests cover single cable commit, connected checkpoint, charging, early fuse ordering, berth restore and test-save separation. Syntax/scope passed across five changed C# files. No device or visual claim.

### 2026-12-12 — V2.3 optical exit placement and arrival audio retirement
- MetroArt computes the downward practical emission point in fixture coordinates from imported renderer/submesh bounds. Transit pendants and twin tubes and Metro guide lamps use the measured optical surfaces. Stable model visibility and output are retained.
- Transit builder partitions exact dialogue references by arrival, departure and retained moving-cab use. MetroJourney unloads completed first-contact/corridor data at arrival and keeps station, cabin and incident lines for their content lifetime. ReleaseSpeechGradually logs actual requests, completed releases and object sizes. No memory savings claimed.
- Changed MetroArt/MetroExpansion/Transit builders and MetroJourney.Audio/MetroJourney. Roslyn syntax/scope and diff checks passed. Pending actual captures, memory logs and device coverage.

### 2026-12-12 — V2.3 new-game progression and portal evidence
- New Game clears the story keys that could retire completed corridors in a fresh run. This spans HATTES/classroom progress, MATEN activation and scan lines, transit guidance/authorization, Metro and the two documents. Settings including the FPS toggle are retained. Continue uses the saved keys.
- VisualQARunner stage 25 exports named closed, mid-travel and fully open PNGs in addition to the complete shot. All three samples and stable structure are required.
- Isolated .NET checks passed all 13 assertions, including the extracted New Game reset methods, scan/corridor keys and FPS preference. Actual scene reload, device and captured visuals remain to verify.

### 2026-12-12 — V2.3 transfer panel fallback and school material scale
- The Metro transfer panel preserves its ordinary two-hand path. If physical contact cannot start or approach fails, the real panel can be removed from a legitimate front-side stance with an unobstructed line. The authored panel motion still plays and only then does the existing state advance. Temporary hand, focus and flashlight state are restored on exit and checkpoint reset. The metro guide finishes dimming before station references are released.
- School interior long-wall faces use the licensed 1.5 m plaster scan with dimensions measured from the assigned renderer and quantized material reuse. The exterior façade, school proportions and scene layout are unchanged.
- Android run 49039784560 at a6bdad5 passed the Unity project validation gate and reached APK packaging. QA run 49039054899 at 1eac1bd successfully built its Linux player and reached stage 25 runtime capture. Final outcome of those runs and all changes in this checkpoint remain pending.

### 2026-12-13 — V2.3 actual door evidence and audio lifecycle
- Independent Unity QA run 49039054899 at 1eac1bd passed. Inspected the 6 s 1920×1080 recording from the player camera and 0.5 s frame samples. Reception jambs, walls and lintel stayed fixed as the leaf slid into its pocket. All 180 capture frames passed transform/bounds/visibility assertions. The build inventory confirmed the runtime seven-layer humanoid controller and IK flags. This was an isolated stage-25 test.
- The capture log also showed five inactive-source playback warnings during developer setup. AbandonedTelevisionController defers playback while inactive and resumes the powered static loop on reactivation. SecurityTerminalAudio checks emitter activity before firing a cue. Source checks only for these guards so far.
- Android 49039784560 at a6bdad5 succeeded and published APK artifact 16645680133. Neither predecessor run verifies the latest source tree or device performance. Continue with cable stage 32, physical locks and memory in the normal story route.

### 2026-12-13 — V2.3 closed portal indicators and idle lead
- After a permanent lock, SecurityAccessDoor disables insertion through the existing Feştek socket API. Builder wires it and keeps the socket housing visible. Retirement extinguishes the completed classroom guide and starts Test Lab reconstruction eligibility at permanent closure so an in-flight lock cannot corrupt a developer jump.
- MetroCable keeps exact endpoints on reset, skips physics and strip uploads once the lead settles, and resumes when either endpoint moves. The existing collision sweeps, connector motion and Feştek choreography remain intact.
- Independent Visual QA now opens a local ALSA null playback endpoint for the actual offline mix and puts Mesa cache files under the runner temp path. The previous Linux player's red console displayed missing-output FMOD errors. The recorded reception spot also showed a saturated white pool, so the existing fixture is retuned from 9.5 to 6.5 and 58 to 64 degrees after geometry was verified.
- Syntax/diff checks passed. ALSA's real libasound API opened the configured default device in a local smoke test. Need Unity retest for audio, scene wires and cable motion.

### 2026-12-13 — V2.3 safe door retreat, awakening audio release and QA capture
- SecurityAccessDoor and DoorInteractable now reverse a retirement closure if the player re-enters the threshold during closing. They commit the permanent lock only when their leaves reach the closed pose. The swing reuses its sampled collider sweep in both directions and a locked classroom door supplies a Turkish notice. SectorRetirement and ForgottenTransit distinguish an aborted close from a successful seal and retry once the player exits.
- ChapterFinale fades the temporary awakening room-tone loop over the existing player handoff and stops it when releasing the actor. MetroJourney releases the completed first finale director and its dedicated player-mounted audio emitter on station arrival. The shared caption, inventory, flashlight, movement and Metro owners remain live. Test Lab still reloads the scene to reconstruct retired areas.
- Independent Visual QA now uses quality-96 JPEG intermediate motion frames for a lighter encoding and storage path. Named stills and the first frame of each clip remain PNG; 1920×1080 framing, motion at 30 FPS, actual offline audio and all existing capture gates remain. The Android workflow is unchanged.
- Verified Roslyn syntax/scope, YAML and shell parsing, ten simulated conditions against the production SecurityAccessDoor source with stub Unity services, and a local 30-frame encoder smoke test using the earlier actual door capture. Unity physics, normal-story crossings, new clip capture, profiler memory, and Android acceptance remain open. No new media assets were acquired.

### 2026-12-13 — V2.3 teaching room, maintenance props and motion clearance
- Chapter1EnvironmentBuilder.Classrooms dresses only Derslik 02 with an aligned imported film projector and an imported tripod screen. Uses measured bounds to keep the tripod ahead of the rear wall and the projector and cable on the existing metal desk. MetroExpansion places imported screwdrivers within the separate fuse bench work area. The new common catalog is `Assets/Environment/External/TeachingAndMaintenance/Catalog.json`; source downloads and licenses are in Docs/V23_ART_SOURCES.json and THIRD_PARTY_ASSETS.md. Verified original hashes, Blender material slots, UVs, scale, ground contact and deployed triangle counts. Visual placement must still be checked in Unity.
- FirstPersonController uses a nonallocating top-cap sweep while standing up, including a new obstruction entered mid-rise, and aligns the camera height to the actual capsule height. CameraModeController preserves head roll near vertical during full-body override and restores the horizon progressively. Verified syntax/scope and patch integrity. Verify actual crouch geometry and camera transitions in Unity and on device.
- Existing Metro material audit identified 37 packed textures on 28 Poly Haven models with every pixel RGBA (0,0,0,255). The masks are rebuilt from the matching CC0 source maps and hashed originals, using metallic in R, AO in G and inverse roughness in A at 256–512 px. The PA horn's diffuse map matched the upstream Megaphone 01 UV layout and that mask is repaired too. Docs/V23_MATERIAL_REPAIRS.json records all matched sources. No texture or mesh synthesis was used for new visual assets.
- Android 49080264795 at ac1ba99 passed Unity validation and APK packaging with artifact 16661942971. Independent QA 49080264829 reached the real Linux runtime. This does not verify this checkpoint. For next validation compare station fixtures and the cable test in Unity, verify the projection room is clear at eye level, and measure the normal story retirement memory on Android.
