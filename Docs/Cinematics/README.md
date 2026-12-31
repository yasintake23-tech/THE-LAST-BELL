# THE LAST BELL — opening V0.2 production candidate

This is a **reproducible 3D production candidate**, not a finished film or an approved visual match. The supplied room and driver references are the required art targets. All evidence below is rendered from geometry, not from those reference images.

## Production

Blender 4.3.2, Cycles, AgX, 16:9, 30 fps. Hydrate the original LFS objects before production; the scripts intentionally reject pointer files. Run at repository root:

```sh
git lfs pull
python3 Tools/Cinematics/prepare_assets.py
blender -b -P Tools/Cinematics/build_opening.py -- --shot room --out /tmp/tlb/room --frames 1,390,655 --pack
blender -b -P Tools/Cinematics/build_opening.py -- --shot drive --out /tmp/tlb/drive --frames 1,450,870 --pack --details
# For a compatible GPU and sufficient offline rendering time:
# Full render only after motion and comparison approval:
TLB_OWNER_VISUAL_APPROVAL=APPROVED Tools/Cinematics/render_masters.sh /path/to/render/output OPTIX
python3 Tools/Cinematics/validate_masters.py /path/to/render/output/media
# Only after actual visual/motion approval:
python3 Tools/Cinematics/validate_masters.py /path/to/render/output/media --install
```

The generator writes editable room.blend, room_reduced.blend and drive.blend, named cameras, meshes, materials, armatures with baked joint curves and timeline markers. The independent [Blender Preview workflow](../../.github/workflows/opening-cinematic-preview.yml) generates packed editable projects and real 1080p frames. In V0.3 it also renders short actual motion previews, not full films. Use `--device CPU` instead of OPTIX without a suitable NVIDIA GPU; local Debian Blender is built without OIDN, so use `--no-denoise` for preview frames (not recommended for final delivery). Local packing checks removed unused legacy image references and successfully packed 26 room and 33 drive images. Master generation takes significant GPU time, storage and quality review. No generated recordings or soundtrack are used.

| Timeline | Frames | Planned duration | Details |
|---|---:|---:|---|
| Room | 1–1080 | 36 s | Stationary rear camera, seated game protagonist, rotary phone and deforming cord, restrained light variation |
| Room (reduced flash) | 1–1080 | 36 s | Same animation, no brightening pulse |
| Driving | 1–900 | 30 s | First-person driver eye, car along real sloping curved route, wheel and arm curves, gauges, wipers, final gate stop |

[Editable audio cue sheet](../../Tools/Cinematics/cues.json) and [Turkish subtitles](../../Tools/Cinematics/OpeningRoom.tr.srt) have exact three-second/four-second inter-line gaps. Dialogue takes are not recorded; placeholder timings require the owner's final recording. Audio tracks are separate markers, not generated audio. The encode currently outputs silent H.264, yuv420p, 1920×1080 at 30 fps; the validator rejects missing/truncated films. The MP4s belong under `Assets/StreamingAssets/Cinematics/`, committed as actual LFS media with Unity metadata. At this checkpoint they have **not** been rendered or installed.

## Unity integration

OpeningCinematic scene plays room (reduced lighting by default) then drive from StreamingAssets with one reusable 1080p texture. It no longer binds or plays the old AI video. The menu MP4 remains untouched. If the new media is absent or fails to prepare, this candidate proceeds to the original gameplay arrival; no fake cinematic or original AI fallback. The shared Windows/Android validation accepts a zero-master candidate with a diagnostic and rejects a partial bundle. This is not a release gate; final demo publication requires three fully reviewed masters. Save/Continue logic, gameplay scene, models and story levels are not changed. Device playback, frame timing, actual input restoration and arrival spatial continuity require runtime verification.

## Real visual evidence / comparison

- [Telephone frame 390](Previews/room-telephone.jpg), [lighting frame 655](Previews/room-lightning.jpg): 1920×1080 actual Cycles render, JPEG copies of output. The composition follows the reference's left-hand aged door, coat hooks and clock, filing cabinet, table with lamp and receiver, large divided rainy window above radiator, right shelf and parquet. Compared with the target, lighting, architecture proportions, realistic damp glass highlights, clothing folds, desk scuffs, bookshelf variation and fine material detail are weaker. The reflected diagonal shape on the glazing is visible and needs art correction. The spine, arm and receiver poses must be inspected over the full shot.
- [Starting car (pass 2)](Previews/drive-start-pass2.jpg), [midpoint (pass 2)](Previews/drive-midpoint-pass2.jpg), [arrival (pass 2)](Previews/gate-arrival-pass2.jpg): actual 960×540 frames from an earlier geometry iteration. Reference shows denser weathered residential streets, much more realistic hand and dashboard materials, naturally layered landscape, glass and wet road detail. Pass 2 exhibited duplicate steering-wheel geometry, short hand reach and framing deficiencies; [pass 3 starting frame, 1920×1080](Previews/drive-start-1080.jpg) verifies duplicate wheel removal, revised camera and dashboard visibility, denser foliage and hand reach. Left fingers are still splayed and the right-hand grip needs contact polish; full motion remains unverified. The latest [midpoint](Previews/drive-midpoint-pass3.jpg) and [closed gate arrival](Previews/gate-arrival-pass3.jpg) verify the changed surroundings in actual 960×540 renders, but the sign is partly out of the driver-eye frame and the environment has insufficient visual detail.
- [Damaged signage (pass 2)](Previews/damaged-sign-pass2.jpg), [fallen letters (pass 2)](Previews/fallen-letters-pass2.jpg): 960×540 actual renders. Independent extruded E and dotted İ, missing mounting positions and wet mud are visible. Crop on the first sign image does not show the whole board; the [widened pass 3 sign QA render](Previews/damaged-sign-pass3.jpg) shows the full plaque and both missing mounting points. Mud irregularity, worn edges, readable typography, and facility continuity need final art work.
- Studio, both warnings, main menu and credits are included in the Unity menu screenshot QA. No local Unity editor/device was available, so actual screenshots for these are pending CI, not fabricated.

Remaining release requirements: professional character/facial performance and finger contact corrections, refinements to surface maps, condensation, rain/wiper clearing, vehicle/mirror/wheel and road motion review, depth and detail pass for city environment, signage/arrival continuity, normal and reduced-light master renders (all 3,060 frames), actual video decode tests on Windows and Android, playback/transition/save regression and Android memory profiling. Owner audio recordings are not supplied. Do not market this checkpoint as photorealistic/AAA complete.

## V0.3 visual revision — owner review required

V0.3 continues from `ae514318` after the Windows shared-memory repair. The offline generator now hydrates three pinned Poly Haven CC0 assets (see [licenses](../../THIRD_PARTY_ASSETS.md#opening-v03-offline-art-revision-2026-12-23)), applies existing PBR scans and correct per-mesh texture assignments, replaces the visible room chair and many road trees with licensed original geometry, adjusts desk/window/door/shelf proportions, and adds genuine individual books, binders and upholstery. Updated rain has rounded bead geometry and mapped vertical diffusion rather than the previous broad diagonal reflected light. The hand rig uses a full wrist basis, positive flexion on both sides, analytically placed elbows, a smoothed reach and release, and hand targets relative to the moving steering rim. The car has a curved dashboard, detailed vents, gauge numerals, real route elevation and corrected pitch; the wipers sweep and clear sectors of beads; sign and muddy letters are separate meshes with worn surfaces.

**Approval gate**: full master generation now refuses to run unless `TLB_OWNER_VISUAL_APPROVAL=APPROVED` is explicitly supplied after the owner approves both comparison frames and motion. No master is installed or active in this revision. Preview workflow produces packed editable scenes, three actual full-resolution stills per shot, and 54 separately rendered timeline frames encoded to 3.6 seconds per shot. Unity game code, menu, existing game media and audio cues are unchanged.

Reproduce the review (Blender 4.3.2, LFS data required):

```sh
git lfs pull
python3 Tools/Cinematics/prepare_assets.py
blender -b -P Tools/Cinematics/build_opening.py -- --shot room --out /tmp/tlb-v03/room --frames 1,390,655 --resolution 1920 --pack
blender -b -P Tools/Cinematics/build_opening.py -- --shot drive --out /tmp/tlb-v03/drive --frames 1,450,870 --resolution 1920 --details --pack
blender -b /tmp/tlb-v03/room/room.blend -P Tools/Cinematics/render_review.py -- --shot room --out /tmp/tlb-v03/room-motion
Tools/Cinematics/encode_review.sh room /tmp/tlb-v03/room-motion /tmp/tlb-v03/room-review.mp4
blender -b /tmp/tlb-v03/drive/drive.blend -P Tools/Cinematics/render_review.py -- --shot drive --out /tmp/tlb-v03/drive-motion
Tools/Cinematics/encode_review.sh drive /tmp/tlb-v03/drive-motion /tmp/tlb-v03/drive-review.mp4
# Only AFTER explicit visual approval:
# TLB_OWNER_VISUAL_APPROVAL=APPROVED Tools/Cinematics/render_masters.sh /path/to/output OPTIX
```

Local evidence (not a photorealism claim):
- [Room 1920×1080](Previews/v03-room-1080.jpg), [reference alongside actual render](Previews/v03-room-comparison.jpg), [real pickup/body-motion timeline sample](Previews/v03-room-motion.mp4).
- [Driver 1920×1080](Previews/v03-drive-1080.jpg), [reference alongside actual render](Previews/v03-drive-comparison.jpg), [actual moving car/wiper/grip timeline sample](Previews/v03-drive-motion.mp4).
- [Midpoint](Previews/v03-drive-midpoint.jpg), [arrival](Previews/v03-arrival.jpg), [sign](Previews/v03-sign.jpg) and [fallen letters](Previews/v03-fallen-letters.jpg).

The 3.6-second samples are deliberately low-resolution CPU review clips (480×270, 15 fps), not completed films. This CPU Blender lacks OpenImageDenoise; the frames are noisy. The source timelines are still 36 and 30 seconds at 30 fps. Keyframed contact is improved but is not collision-solved skin or proven exact contact for every digit. Vehicle interior remains custom geometry fitted to the established sedan, rather than a verified new photoreal interior asset; roof/windshield framing, hand anatomy, mirror optics, wiper/clearing alignment, architectural detail, leaf variation, atmospheric depth, glazing optical realism, and source/gameplay gate continuity remain areas for professional art review. The reference silhouettes and lighting are substantially more nuanced than this render. Do not approve on the basis of source changes or numerical render settings.

Actual pose inspection: [room](Previews/v03-room-pose-check.json) and [drive](Previews/v03-drive-pose-check.json), generated by `Tools/Cinematics/inspect_motion.py`. At room frame 91 the thumb-tip bone is still 0.098 m from the receiver grip centerline (grip radius 0.030 m); at frame 166 it is 0.036 m. Driving thumb-tip bones stay about 0.057–0.058 m from the steering rim centerline (tube radius 0.023 m), and other fingers are closer. These distances are not skin contact measurements, and do not justify approval. The automatic car progresses from y=0 to -265 m, z=18.0 to 0.3 m and remains stopped at both frames 870/900; wiper curves vary at the inspected frames. Duplicate static imported wipers were removed in the offline scene only, and fallen letters are now both visible in the detail frame.

Windows repair [run 51412237366](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/51412237366) completed successfully at 40f7c70; Windows build/validation, packaging and upload all green. [Artifact 17698465627](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/51412237366/artifacts/17698465627) is 1,820,736,409 bytes. Base Android [run 51408887114](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/51408887114) green at ae514318. This offline visual-source-only revision does not rebuild Unity by design (no Assets, Packages, ProjectSettings or runtime/workflow change); no device runtime test was performed.

### V0.4 steering correction and Android playback path
- Actual [driver frame](Previews/v04-steering-grip.jpg), [cropped grip detail](Previews/v04-steering-grip-detail.jpg), [eight-frame measurements](Previews/v04-steering-pose-check.json). Limited CCD fits the 10 finger chain tips to the real 23 mm wheel tube, preserving the wrist/arm trajectory. The measured thumb-tip distances are around 23–25 mm instead of 57–58 mm. Skin collision/appearance still requires owner approval.
- Opening now extracts seekable Android APK media one segment at a time and requires explicit retry or skip when missing/failing instead of entering gameplay automatically. No master media exists yet; preview is not a substitute. Full production guard remains.

### V0.5 steering release/regrasp
- Angled the wrist, staggered individual digits and animated a real slightly opened-to-closed grasp, with subtle alternating regrips later. The left index interphalangeal bend changes from 46.93° to 72.62° between frames 1 and 37; left middle tip goes from 66 mm to 26 mm from wheel centerline. See [pose audit](Previews/v05-steering-pose-check.json). Bone measurements are not skin collision tests.
- [Open/closed comparison](Previews/v05-steering-comparison.jpg) and [3-second actual motion review](Previews/v05-steering-motion.mp4) are noisy CPU render evidence from the real drive scene, not full-resolution masters. Reproduce with `render_grip_review.py` on generated drive.blend. Owner review still required.
- [Reverse-angle grip inspection](Previews/v05-steering-grip-qa.jpg) is an additional diagnostic camera, not a change to the cinematic camera. It reveals the curled fingers behind the rim. Actual motion preview decoded 30 distinct rendered frames, 10 fps, 3.0 s (748×258).

### V0.6 whole-finger steering grasp
- Replaced tip-only fitting with a 3-phalanx clearance/flexion search against the modeled 23 mm tube, separately opposing the thumb and orienting the wrists diagonally. [Baked pose audit](Previews/v06-steering-pose-check.json) samples ten frames; minimum four-finger phalanx centerline distance 26.9 mm, with the startup grasp closing from a larger clearance. This is not a skin-mesh collision test.
- [Dashboard-side open and closed grip](Previews/v06-steering-grip-qa.jpg), [actual driver angle](Previews/v06-steering-driver.jpg), [3-second dashboard-side motion review](Previews/v06-steering-motion.mp4). The inspection camera is not used in-game. Existing low-poly skin and noisy CPU preview rendering remain limitations; owner approval is required before master videos.

### Full cinematic Android test APK
On the authorized branch, Android APK Build & Validation has an explicit `render_opening` manual option (or push marker `[render-opening]`). This renders the entire current 36s normal room, 36s reduced-flash room and 30s driving shot at 1080p/30fps using 24-sample denoised Cycles, divided into six non-overlapping frame ranges per variant. It builds the APK after the full movies pass frame/duration checks, then compares the bytes of all three packaged movies to the same-commit render manifest. The render media artifact is separate from Git LFS until the owner reviews and installs it. This is a test candidate, not the approved master-quality release.

## Realtime opening (supersedes the offline master requirement)

New Game now plays the 36-second phone conversation and 30-second automatic
drive as animated Unity 3D geometry, not MP4s. The original **main-menu** MP4
still loops unchanged. The old Blender master/preview commands remain optional
art-review tools, not dependencies of an APK or Windows build.

From a hydrated checkout (Blender 4.3.2 available on PATH):

    bash Tools/Cinematics/prepare_realtime.sh
    python3 Tools/Cinematics/validate_realtime.py OpeningRuntimeInput

Open Unity 6000.6.7f1, select **The Last Bell > Cinematics > Import Realtime
Opening**, then enter through New Game. Both build workflows generate the input
on a cache miss and reuse the exact-source geometry cache on subsequent builds.
The Unity importer creates the mandatory Resources prefabs with a baked
skeletal/rigid Legacy animation clip, miniature camera basis transforms,
translated PBR textures/materials, light bindings and live phone cord. No
rendered images or cinematic MP4s are required. A build fails closed if either
scene or required motion is missing. There is no fallback to the old AI clip.

Android uses capped textures, distance-limited vegetation and street lights,
no per-vegetation shadows and a shorter far plane. PC retains the full scene
distance, desktop texture limit and normal quality settings. Both load only one
shot at a time. There is no generated voice or soundtrack. Subtitles retain
the approved timings; owner recordings remain outstanding. Cycles glass,
indirect light and material nodes are approximated in built-in Unity rendering;
the result needs actual Unity visual and device performance review. No claim
of reference-equivalent look is made.

## Environmental density (requirement 8)

The driving shot's environment is generated from three pinned manifests under
`Tools/Cinematics/`, all Poly Haven CC0 with source URL, MD5 and byte size:

| File | Content |
| --- | --- |
| `district_nature.json` | 42 assets, 261 files: trees, understorey, wildflowers, deadwood, rocks, ground cover |
| `district_street.json` | 26 assets, 154 files: poles, cables, drains, covers, clutter props |
| `surfaces.json` | 121 PBR surface sets across 28 roles, 369 files |

Every record carries `authors`, `source`, `license`, `zone` and a `files` map of
`url` / `md5` / `size` per download. `pin_manifest.py` is the only writer: it
verifies each file against the publisher MD5 and byte size before touching the
manifest and replaces it atomically (temp file + `os.replace`), so an
interrupted pin leaves the previous file intact and a substituted or truncated
download can never be recorded.

`prepare_assets.py` hydrates the cache and rejects a file whose bytes or size do
not match its record; `python3 Tools/Cinematics/prepare_assets.py --audit` prints
the cross-manifest merge without downloading, so a key pinned by two manifests
and its differing descriptive fields are visible instead of silently resolved; both `environment_manifest.py --check` (via
`assert_consistent`) and the manifest writer are all-or-nothing, so a partial
manifest set can never be committed. No asset is invented or substituted.

Authored content per shot: 8 tree species (fir, pine, three island species,
jacaranda, two quiver trees) with per-instance rotation, height, foliage tint
variant and grounded lean; 11 understorey species including 5 wildflowers; 6
deadwood/root types; 8 rock types; 124 leaf-litter carpets; 121 moss patches;
408 individually placed fallen leaves; 13 utility poles with 11 catenary spans;
40 kerb drains; 15 access covers; 43 roadside props of 24 kinds; 11 vehicles
across 10 distinguishable body styles spanning wear 0.16–0.91 with unique
colours.

Surface usage is audited, not assumed. 121 sets are pinned as the material
library; 17 sets across 11 roles are drawn by this layer (brick,
plaster-concrete, roofing, concrete, metal, painted, rust, soil, litter, moss and
leather). The road, terrain, façade plaster, paving, roof tile and wood surfaces
in the shot come from the pre-existing licensed project sets documented earlier
in `THIRD_PARTY_ASSETS.md` (`asphalt_02`, `grass_ground`, `Plaster007`,
`PavingStones141`, `clay_roof_tiles_02`, `Wood035`, …), not from the new
library. The remaining library roles — `aerial`, `sand`, `sandstone`, `wool`,
`fabric`, `gravel` and similar — belong to the indoor and gameplay zones; forcing
them onto a rainy street would be invented usage, so the checker enforces a floor
on the roles that reach the shot and prints the ones that do not, instead of
pretending every pinned set is visible.

The ground-cover planner is static geometry only. `check_environment_density.py`
rejects any `frame_set`, `keyframe_insert`, marker or pose call inside
`district_density.py` and `environment_scene.py` and re-checks the 36 s / 30 s
shot markers, so added density cannot silently retime the authored shots.

Static gates, no Unity or Blender required:

    python3 Tools/Cinematics/check_environment_density.py   # rules, spacing, wiring
    python3 Tools/Cinematics/test_density_offline.py        # builds the scene graph headless
    python3 Tools/Cinematics/environment_manifest.py --check    # manifests self-consistent
    python3 Tools/Cinematics/environment_manifest.py --verify   # pins match the publisher

`--verify` re-reads the catalogue metadata and compares every committed MD5 and
byte size without downloading any payload, so a stale or truncated record is
caught before a 2 GB CI hydrate. The density checker also rejects a pinned size
of exactly 64 MiB, the signature of the old byte-capped download that once
committed a truncated `fir_tree_01.bin` checksum.

`check_environment_density.py` also verifies the performance and motion wiring
below, so a regression there fails the same gate as a density regression.

Performance and motion:

- Wind is a vertex-shader term in `Assets/OpeningCourtyardFoliage.shader`:
  a three-band gust scaled by world height, so crowns travel further than the
  base of the same mesh. The material is only assigned to foliage batches, so
  kerbs and street furniture are unaffected. It costs no CPU and works on
  batched and instanced geometry. There is no baked wind keyframe animation and
  no simulation.
- Generated materials already enable GPU instancing; the shader now declares
  `multi_compile_instancing` so it is actually honoured.
- Cinematic textures use mip streaming; district maps stay at 512 px on PC and
  256 px on Android.
- Vegetation renderers are resolved by foliage material rather than by name, so
  the generated density batches are covered. Ground cover under 1.6 m drops out
  at 55 m (PC) / 36 m (Android); canopies at 220 m / 105 m. Street units use the
  existing per-cell distance and shadow switch.

Limits: distance-based enable/disable is not authored LOD meshes, and the
cleanup of unused assets between shots is what bounds memory — there is no
per-object LOD group chain. The shader wind is an approximation of leaf flutter,
not a foliage simulation. Nothing here has been measured on a device: FPS,
memory and the visual balance of the new density still require the real Unity
build, the desktop/mobile captures and a Galaxy A56 run. This is an authored
production candidate, not a claim of reference-equivalent AAA art.
