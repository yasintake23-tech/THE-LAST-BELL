# V0.5 opening rendering — implemented changes and honest limits

This document lists what the V0.5 pass actually changed in the realtime opening,
with the concrete before/after technical values. It is not a visual approval:
acceptance requires the owner to look at the frames produced by a green CI run.

## Before / after (technical facts, not claims about art quality)

| Area | Before | After |
| --- | --- | --- |
| Colour space | Gamma (`m_ActiveColorSpace: 0`) | Linear (`1`), materials re-imported with linear sampling |
| Frame pipeline | single composite blit | 10-pass graph: surface setup, SSAO+contact, SSR, atmosphere, bloom prefilter, 2 downsample, 2 upsample, anamorphic streak, composite, edge reconstruction |
| Tone mapping | none | ACES fit (`_Tonemap` 0.78 desktop / 0.60 mobile) with exposure and filmic contrast |
| Reflections | none on the surface | screen-space reflections (desktop) plus two baked realtime reflection probes; mobile keeps puddle darkening and a wide glint lobe |
| Ambient occlusion | none | horizon-sampled SSAO at half res desktop / quarter res mobile, plus sun contact shadow march in the same pass |
| Atmosphere | flat fog colour | depth-marched volumetric fog with height falloff and sun in-scatter, quarter res |
| Anti-aliasing | none | chromatic-aware edge reconstruction on the finished frame |
| Wet ground | static tint | animated ripple normals, puddle darkening, sun glint, reflections displaced by the ripple field |
| Interior DOF | none | rack focus toward the phone receiver, desktop only |
| Sky | panorama sampled as a spheremap (radial streaks) | latitude-longitude mapping (`_Mapping = 1`) at full resolution, linear HDR |
| District textures | capped at 512/256 px, `Automatic` compression | 4096 px ceiling on desktop / 2048 on mobile, BC7 / ASTC 6x6 |
| Drive sky | courtyard overcast replaced the panorama at t=0 | pinned storm panorama for the whole drive, overcast only at `arrival > .55` |
| Reflection probes | baked before the authored t=0 sample | baked after it, so they capture authored intensities |
| Captures published | 8 (stale list, some frames never existed) | 15 real captures (room 0012/0030/0180/0390/0654/mobile, drive 0030/0150/0300/0450/0600/0708/0810/0897/mobile) |

## What is genuinely rasterised, and what is not

- Reflections are screen-space plus probe cubemaps. They are not hardware ray tracing.
- GI is an authored emissive contribution plus environment/trilight ambient, not a
  lightmapped bake of the generated scene.
- Soft shadows come from the built-in forward renderer's cascaded shadow maps with a
  scoped desktop/mobile budget; they are not ray-traced shadows.
- Volumetric fog is a screen-space depth march, not a froxel volume.
- Anti-aliasing is a post-process edge reconstruction, not TAA with motion vectors.
- Parallax uses the Standard shader's height-map offset; it is not a
  parallax-occlusion-mapping shader.

## Device status

- Android: the opening runs the reduced profile (no SSR, no anamorphic streak, 3 bloom
  mips, quarter-res AO/fog). The 60 FPS target on a Galaxy A56 has **not** been measured
  in this environment.
- Windows: the full profile is selected, but runtime input, settings and FPS have not
  been measured on a real machine in this environment.

## Validation that must pass before any of this is treated as working

1. Unity compile on both platforms.
2. `Validation PASSED with 0 issues` and `VerificationSuite PASSED with 0 failures`.
3. The 15 real PNG captures exist in the artifact (no synthesis, no editing).
4. The APK and the Windows archive are produced and contain the player files.
