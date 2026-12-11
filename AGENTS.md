# THE LAST BELL — Shared Agent Instructions and Project Memory

Last updated: 2026-12-11. Initial baseline; verify against current HEAD before implementation.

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
- Unity 6 (verify exact editor version in ProjectSettings/ProjectVersion.txt); Android is the established APK testing target. PC/iOS are intended targets, not verified release builds.
- Scenes: Assets/Scenes/MainMenu.unity, OpeningCinematic.unity, AbandonedSchool.unity.
- Key systems to inspect: FirstPersonController, ProtagonistAnimationController, OpeningCinematicManager, SeamlessIntroManager, MobileControlsUI, MobileControlManager, MainMenuManager, PlayerHUD, TouchLookZone, MobileHoldButton.
- Git LFS stores large assets. Ensure actual LFS objects are available for Unity imports/builds; pointer-only inspection is not asset validation.
- Story first, then comprehensive visual quality, audio, optimization and bug-fix pass. Preserve mobile controls and existing gameplay.

## Story and gameplay context (user-approved historical baseline; verify current implementation)
- Facility name: Harput Eğitim Tesisi.
- Father returns five years after child's disappearance. Feştek is an electrical interaction device.
- Underground elevator/gas sequence, security puzzles, service corridor, singing animatronic Tıfas, reception/HATTES, maintenance room, flashlight and electrical keycard, classrooms, chase/hiding, Maten activation/conversation, transit corridor and metro station.
- Last known approved story checkpoint: Maten and the player reach the metro station; dialogue: “Pekâlâ, metroyu nasıl çalışacağız?” Await the user's current scenario before extending the story.
- Preserve reception PC progress and exit behavior, Feştek sockets, one-use keycard, elevator interactions, Tıfas presentation and developer/test tools. Historical bugs must be rechecked rather than assumed open or fixed.

## Latest verified technical review
Static GitHub inspection on 2026-12-11, not a Unity runtime test:
- Assets/Characters/Protagonist/Protagonist_AnimatorController.controller: one Base Layer, 12 parameters, IK Pass disabled; turn-in-place states absent.
- Assets/Editor/ProtagonistAnimationSetup.cs: SetupAll builds a seven-layer controller, four masks, registry, imports 52 specified clips and wires scene components. Whether CI invokes it remains unverified.
- Assets/Resources/AnimationLibraryRegistry.asset: not found on inspected branch.
- Assets/Scenes/AbandonedSchool.unity: Character_Model Animator prefab overrides do not include m_Controller; effective runtime assignment remains unverified.
- Assets/Editor/AnimationImportPipeline.cs uses ModelImporterClipAnimation.events and CreateFromThisModel. Do not blindly convert normalized importer event times to seconds or change avatars without checking API and rig compatibility.
- Assets/Scripts/Player/ProtagonistAnimationController.cs uses broad groundLayers and scaled delta time for grip smoothing. FirstPersonController has two footstep paths with a shared 0.17-second guard. Actual behavior needs testing.
- Priority when animation work is authorized: verify CI setup invocation, generated controller/masks/registry, scene binding, real LFS clips, IK and APK behavior. Do not silently expand story tasks into an animation overhaul.

## Current build/test status
No new APK, Unity runtime test or CI result verified by this documentation change. Check latest workflow runs before reporting status.

## Handoff log
### 2026-12-11 — Shared memory initialization
- Added this root AGENTS.md to coordinate Codex and Freebuff.
- No gameplay code or Unity assets changed.
- Next: await user scenario, verify latest source and implement only approved scope.
