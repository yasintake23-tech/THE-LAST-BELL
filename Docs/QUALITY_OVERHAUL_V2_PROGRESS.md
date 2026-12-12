# Quality Overhaul V2.1

Parent and baseline 1bb0aa20cdf6294eb7e297d84a9abc99f960f23b on codex/chapter1-android-polish. Owner brief dated 2026-12-12. Preserve the 90° Feştek sequence, route handshake, original Turkish story through the white “İyi misin?” card, saves, Android workflow and issue #2. Ordinary doors move without player choreography. Require licensed production assets, real captures and independent evidence.

| Tasks in dependency order | Status | Acceptance and next step |
| --- | --- | --- |
| B00 baseline, Q01 QA bootstrap | IN PROGRESS | Repair VisualQARunner.Start discovery, inspect real player captures and profile before changing gameplay |
| A01 rig, A02 protected sockets, A03 contacts, A04 doors | NOT STARTED | Compare generated animator, grip, hands and swept leaf evidence against baseline |
| S01–S04 opening through lift, S05–S08 song through locker, S09–S10 MATEN and transit, S11–S13 rooms, mechanisms and ride | NOT STARTED | Inspect each zone, play normal sequence, compare eye and observer captures and checkpoints |
| V01–V03 art, materials and placement, AU01 sound | NOT STARTED | Check mounts, clearances, light state and synchronized cues against licensed sources |
| P01–P02 mobile profile and retirement | NOT STARTED | Measure device frames, memory and safe restoration |
| Q01 coverage, Q02–Q04 route, evidence and release | NOT STARTED | Verify real interactions, PNG/MP4, exact SHA workflows and handoff |

2026-12-12 initial checkpoint. Read AGENTS.md and owner brief. git fetch origin codex/chapter1-android-polish and git merge --ff-only FETCH_HEAD advanced 2e4da35 to clean baseline. git log -6 --oneline confirmed ownership repair. gh run view 48982188981 --log-failed shows Unity launched but gameplay/menu/camera discovery failed. No images verified. APK 48976566497 passed on 30686ba. Docs only, no new assets or LFS.

### Q01 bootstrap — IMPLEMENTED UNVERIFIED
Parent 4e9ce0fc5f426295446e73c015a0de887e8e8173 confirmed by git ls-remote. Tools/VisualQA/VisualQARunner.cs Start temporarily activates the Linux-disabled touch root for MobileControlsUI.Start to install the real developer menu. Restore platform controls after discovery. Jump fails immediately if relocation fails while paused. Pickup requires ConnectCable availability. Roslyn Check.dll syntax Tools/VisualQA/*.cs returned 0 errors. git lfs fsck --pointers HEAD and git lfs fsck --objects HEAD both passed. No new assets. Check next independent QA report and player.log for Bootstrap and Ready, then review captured stages. No full route or device verification.

### B00 / A01 / AU01 inventory — IN PROGRESS
Parent bf17286d0ff787c185b05618675ab235d3b4ead3 confirmed remotely. Q01 run 48987890618 pending. Tools/VisualQA/VisualQABuild.cs Inventory emits scene bindings after regeneration to distinguish editor-generated assets from checked-in state. Docs/QUALITY_OVERHAUL_V2.md maps S01–13 and records ffprobe command and 210 readable headers. git diff --check and Check.dll syntax Tools/VisualQA/*.cs passed. No new assets or LFS. Next inspect bindings.tsv, report.txt and real captures, compare generated rig and inactive sectors. No Unity runtime or visual acceptance yet.

### Q01 / Q03 / AU01 isolated views and audio — IMPLEMENTED UNVERIFIED
Parent 602535300240552cb4a30bb7341ff7ff28d11b9a remotely verified. Run 48988320115 pending behind 48987890618, may be superseded. Retrieved baseline artifact 16620278982 via GitHub connector after CLI blob 403. qa-output/player.log confirms llvmpipe, FMOD emulation, missing bootstrap and no usable shots. VisualQARunner.Start supports single anchors 0–39, spawn, memory and partial progress diagnostics. RecordFrames uses Unity AudioRenderer. Independent visual-qa.yml encodes AAC and requires audio. No trigger or Android changes. No new assets. Check.dll syntax Tools/VisualQA/*.cs, git diff --check and bash -n on extracted encode step passed. FFmpeg fixture from Skeleton_Preview.png and Amb_RainOnPavement_CC0.ogg at 48 kHz stereo yielded six H264 frames and AAC both 0.200 s via ffprobe. Missing mix returned failure. This tests tooling only. Next inspect actual bootstrap log, bindings.tsv, audio duration and game frames. Full playthrough, device and runtime mix remain unverified.
