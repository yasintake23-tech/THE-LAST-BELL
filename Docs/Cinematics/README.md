# THE LAST BELL — opening V0.2 production candidate

This is a **reproducible 3D production candidate**, not a finished film or an approved visual match. The supplied room and driver references are the required art targets. All evidence below is rendered from geometry, not from those reference images.

## Production

Blender 4.3.2, Cycles, AgX, 16:9, 30 fps. Hydrate the original LFS objects before production; the scripts intentionally reject pointer files. Run at repository root:

```sh
git lfs pull
blender -b -P Tools/Cinematics/build_opening.py -- --shot room --out /tmp/tlb/room --frames 1,390,655 --pack
blender -b -P Tools/Cinematics/build_opening.py -- --shot drive --out /tmp/tlb/drive --frames 1,450,870 --pack --details
# For a compatible GPU and sufficient offline rendering time:
Tools/Cinematics/render_masters.sh /path/to/render/output OPTIX
python3 Tools/Cinematics/validate_masters.py /path/to/render/output/media
# Only after actual visual/motion approval:
python3 Tools/Cinematics/validate_masters.py /path/to/render/output/media --install
```

The generator writes editable room.blend, room_reduced.blend and drive.blend, named cameras, meshes, materials, armatures with baked joint curves and timeline markers. The independent [Blender Preview workflow](../../.github/workflows/opening-cinematic-preview.yml) generates packed editable projects and real 1080p frames. It is not an animation render job. Use `--device CPU` instead of OPTIX without a suitable NVIDIA GPU; local Debian Blender is built without OIDN, so use `--no-denoise` for preview frames (not recommended for final delivery). Local packing checks removed unused legacy image references and successfully packed 26 room and 33 drive images. Master generation takes significant GPU time, storage and quality review. No generated recordings or soundtrack are used.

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
