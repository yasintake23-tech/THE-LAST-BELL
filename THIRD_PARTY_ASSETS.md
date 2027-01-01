# Third-party assets · Metro Expansion V1.0

The files below are new to this expansion. The existing licensed station train, furniture, interior hardware, CCTV, acoustic beds and surface sets remain covered by [the existing art manifest](Docs/FORGOTTEN_TRANSIT_METRO_ASSETS.md), [the transit manifest](Docs/FORGOTTEN_TRANSIT_ASSETS.md) and the existing project asset notices where applicable.

## Downloaded and adapted models

All eight KiCad model derivatives carry [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) under the [upstream KiCad license and exception](https://github.com/KiCad/kicad-packages3D/blob/master/LICENSE.md). Commercial use and redistribution are permitted. Attribution and the same license apply to redistribution of the adapted meshes. The exception for electronic designs is not relied on here. The unmodified upstream notice is included at `Assets/Environment/External/MetroExpansion/CAD/KiCad-LICENSE.md`.

The STEP files were downloaded and inspected in FreeCAD. FreeCAD tessellated each model at 0.115 mm linear deflection. The OBJ files are centred and converted from millimetres to metres. Unity applies scene-specific scale and shared materials. CAD models have no source texture maps.

| Asset and station role | Creator or credited upstream team | Original STEP download | Local OBJ | Triangles |
| --- | --- | --- | --- | ---: |
| BelFuse 0ZRE cartridge, faulty and spare fuses | KiCad StepUp | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Fuse.3dshapes/Fuse_BelFuse_0ZRE_0ZRE0200FF_L24.9mm_W6.1mm.step) | `CAD/Fuse.obj` | 11,888 |
| AMASS XT60-F, tethered charging connector | KiCad libraries contributors | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Connector_AMASS.3dshapes/AMASS_XT60-F_1x02_P7.2mm_Vertical.step) | `CAD/Plug.obj` | 3,212 |
| AMASS XT60-M, charging-device socket | KiCad libraries contributors | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Connector_AMASS.3dshapes/AMASS_XT60-M_1x02_P7.2mm_Vertical.step) | `CAD/Receptacle.obj` | 4,640 |
| Schurter 0031-8002, fuse access assembly | KiCad StepUp | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Fuse.3dshapes/Fuseholder_Cylinder-6.3x32mm_Schurter_0031-8002_Horizontal_Open.step) | `CAD/Schurter.obj` | 1,688 |
| Phoenix Contact MCV, connection terminals | Rene Pöschl, with CadQuery work attributed by KiCad to maurice and hyOzd | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Connector_Phoenix_MC.3dshapes/PhoenixContact_MCV_1%2C5_10-GF-3.81_1x10_P3.81mm_Vertical_ThreadedFlange.step) | `CAD/Terminal.obj` | 2,900 |
| Lumberg 2486 Mini-B, data-module port | KiCad libraries contributors | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Connector_USB.3dshapes/USB_Mini-B_Lumberg_2486_01_Horizontal.step) | `CAD/DataPort.obj` | 13,258 |
| Wemos D1 mini light, removable data module | KiCad libraries contributors | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Module.3dshapes/wemos_d1_mini_light.step) | `CAD/DataModule.obj` | 4,160 |
| NKK BB15AH, physical control switches | KiCad Button Switch THT contributors | [STEP](https://raw.githubusercontent.com/KiCad/kicad-packages3D/master/Button_Switch_THT.3dshapes/SW_NKK_BB15AH.step) | `CAD/Button.obj` | 1,524 |

The paths in the table are relative to `Assets/Environment/External/MetroExpansion/`. KiCad source attribution appears in the table and the APK's `Metro_Third_Party_Notice.txt`.

| Asset | Creator | License and redistribution | Original | Local files and adaptation |
| --- | --- | --- | --- | --- |
| Modular Industrial Pipes 01, pipe08 valve | Jorge Camacho / Poly Haven | [CC0](https://polyhaven.com/license), commercial use and redistribution allowed, attribution optional | [Model](https://polyhaven.com/a/modular_industrial_pipes_01), [download API](https://api.polyhaven.com/files/modular_industrial_pipes_01) | `Valve/ValveBody.fbx`, `Valve/ValveWheel.fbx`. The 5,788-triangle source is split into the stationary casing and a wheel with a corrected pivot. |
| Modular Industrial Pipes 01 group02 surface maps | Jorge Camacho / Poly Haven | [CC0](https://polyhaven.com/license), commercial use and redistribution allowed, attribution optional | [1K glTF set and maps](https://api.polyhaven.com/files/modular_industrial_pipes_01) | `Valve/Albedo.jpg`, `Valve/Normal.jpg`, `Valve/Occlusion.jpg`, `Valve/MetalSmooth.png`. Download checksums matched the catalog. AO and metal channels are extracted from the combined map. Alpha stores inverted roughness. |

The charging ventilation rotor and housing are editable splits of the repository's approved `TR_ExtractTurbine.fbx`. They are not additional third-party acquisitions.

## Downloaded and adapted sound

- **Taiwan railways EP727 train cars sounds**, Jidanni. The [source and license record](https://commons.wikimedia.org/wiki/File:Taiwan_railways_EP727_train_cars_sounds.ogg) release the original [OGG](https://upload.wikimedia.org/wikipedia/commons/8/83/Taiwan_railways_EP727_train_cars_sounds.ogg) under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Commercial use and redistribution are allowed. Two filtered, trimmed, mono 24 kHz Vorbis adaptations are included at `Assets/Audio/Chapter2/Metro/Rail_Carriage_Rumble_CC0.ogg` and `Rail_Metal_Scrape_CC0.ogg`. The excerpts are 34–50 and 132–136 seconds respectively.
- Other mechanical contacts, electrical feedback, PA speakers and ventilation use previously approved project resources.

## Temporary generated dialogue · owner-approved exception

`Assets/Audio/Chapter2/Maten/Metro/Metro_01.ogg` through `Metro_51.ogg` contain individual owner-authorized Turkish temporary recordings, including two station announcements. They were rendered locally with Supertonic 3, using F3 for MATEN, M2 for the protagonist and band-limited F2 for the station PA. The project uses the clips offline. [Model license and use conditions](https://huggingface.co/Supertone/supertonic-3/blob/main/LICENSE). The UI discloses temporary AI voice generation. No model weights are shipped.

`Dialogue.json` identifies the speaker, exact subtitle string, cue, and clip basename. Replace a recording at the same path and preserve its `.meta` file to retain the reference. The first arrival question retains the previously recorded `TRANSIT_PLAYER_09.ogg`.

## Metro environmental dressing

The 36 additional Poly Haven models and their source textures are listed with authors, download references, usage and optimisation in [Metro çevre donanımı ve kaynakları](Docs/METRO_DRESSING_ASSETS.md). All are CC0.

## Metro room, station and carriage follow-up

The following BlenderKit downloads are individually marked [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) in the asset records. The license permits commercial modification and redistribution with the project and APK. Attribution is optional and retained here. The local paths are under `Assets/Environment/External/MetroHardware/`. The Unity FBX files were exported from the downloaded GLB geometry. Image maps are capped at 1024 px and PBR channels are packed for the existing Unity material pipeline. Original asset IDs and measured source/runtime triangle counts are also in that directory's catalog.

| Local asset | Original asset and creator | Adaptation and placement |
| --- | --- | --- |
| `metro_breaker_cabinet` | [Electrical control panel](https://www.blenderkit.com/asset-gallery-detail/014eedf5-987a-4dd2-952e-ce4822fdf1a9/), ALEX SAMUSENKO | Reoriented the imported assembly upright. Replaces the handmade cabinet at each of the three distribution controls. 7,489 triangles. |
| `metro_control_enclosure` | [White Electric box](https://www.blenderkit.com/asset-gallery-detail/8073f8a9-e553-452f-9253-993dbba7f782/), Free poly | Simplified the scanned mesh to 9,000 triangles. Used at the energy device, route terminals and removable control-room cover. |
| `metro_pa_horn` | [Megaphone 01](https://www.blenderkit.com/asset-gallery-detail/5f3031fd-bf36-4770-a848-0f55f67281cd/), Poly Haven | Isolated the source horn geometry from the portable assembly and mounted it on walls, columns and the passenger carriage. 5,422 triangles. |

The following Poly Haven texture sets carry [CC0 1.0](https://polyhaven.com/license). Color, normal, displacement and ARM maps were downloaded in 1K, checked against source MD5 checksums, and copied to the listed Unity directories. Roughness was inverted to smoothness and combined with metallic and occlusion. The displacement maps are archived with the set. The runtime materials use color, normal and packed maps.

| Surface path below `Assets/Environment/External/Metro/Surfaces/` | Source | Usage |
| --- | --- | --- |
| `concrete_wall_008/` | [Concrete Wall 007](https://polyhaven.com/a/concrete_wall_007), Dario Barresi, Rico Cilliers, Charlotte Baglioni | Retaining walls, room walls and soffits |
| `concrete_floor_02/` | [Brushed Concrete 03](https://polyhaven.com/a/brushed_concrete_03), Amal Kumar | Guidance corridor and technical room floors |
| `concrete_floor_painted/` | [Concrete Floor 01](https://polyhaven.com/a/concrete_floor_01), Rob Tuytel | Station platform |

The middle carriage remains a derivative of [vinish.dev's Subway Trains](https://vinish.dev/free-3d-models/subway-trains), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The four aisle-center poles were removed from the existing source while the side handrails, door hierarchy and LOD slots were retained. See the original [download](https://vinish-models.pages.dev/subway-trains/metro-middle-car.glb).

`Assets/Audio/Chapter2/Maten/Metro/WakeConcern.ogg` and `WakeUp.ogg` come from a single volunteer in Mozilla Common Voice 17 Turkish, sourced from the [_tr/train_ dataset mirror](https://huggingface.co/datasets/fixie-ai/common_voice_17_0) (Parquet shard `0001`, source files `common_voice_tr_30459233.mp3` and `common_voice_tr_30439138.mp3`). Common Voice distributes the dataset under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). See [Mozilla's dataset terms](https://commonvoice.mozilla.org/en/terms). The recordings are human-performed excerpts converted to mono 24 kHz Vorbis with level and high-pass adjustment. The carriage ending applies its low-pass effect at runtime.

## V2.1 S13 — carriage window audio

Both sources are individually marked [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) on Freesound. Commercial distribution, modification and repository redistribution permitted, attribution optional. Used the public high-quality MP3 previews, not the login-only original downloads. Converted excerpts to mono PCM16 44.1 kHz WAV, 45 Hz high-pass, peak scale to 0.76 and 70 ms tail fade. Local prefix `Assets/Audio/Chapter2/`. LFS required.

- [Robotic Creature Vocalizations](https://freesound.org/people/ItsThatRoboGuy/sounds/839335/) by ItsThatRoboGuy, human vocal performance processed in Ableton. [MP3](https://cdn.freesound.org/previews/839/839335_8175042-hq.mp3) 6.760–9.540 s → `Tifas_Window_Growl.wav`.
- [Knocking Then Pounding on Cabin Window](https://freesound.org/people/lukiacostello/sounds/446253/) by lukiacostello. [MP3](https://cdn.freesound.org/previews/446/446253_932203-hq.mp3) 18.338–18.818 s → `Tifas_Window_Hit_A.wav`, 22.084–22.684 s → `Tifas_Window_Hit_B.wav`.

Existing Tifas_Classroom_Roar, Tifas_Crawl_Palm and Tifas_Kick_Recoil clips retain the credits in Docs/FacilitySources/README.md.

## V2.3 transit surfaces and HATTES workshop

All five packages below are [Poly Haven CC0](https://polyhaven.com/license). Commercial use, modification and redistribution are allowed without required attribution. Exact 1K download paths and MD5 values are in [V23_ART_SOURCES.json](Docs/V23_ART_SOURCES.json). Base color and OpenGL normals are kept as JPEGs. ARM was repacked to Unity metallic in R, AO in G and inverse roughness in A. The existing import pass selects Android ASTC and linear mask/normal settings.

| Source | Author | Use | Runtime raster size |
| --- | --- | --- | --- |
| [Concrete Wall 007](https://polyhaven.com/a/concrete_wall_007) | Dario Barresi, Rico Cilliers, Charlotte Baglioni | Transit board-formed walls | 1024×1024 |
| [Concrete Wall 009](https://polyhaven.com/a/concrete_wall_009) | Charlotte Baglioni | Station walls and columns | 1024×1024 |
| [Plaster Grey 04](https://polyhaven.com/a/plaster_grey_04) | Rob Tuytel | Technical room walls | 1024×1024 |
| [Rubber Tiles](https://polyhaven.com/a/rubber_tiles) | Amal Kumar | Energy room floor | 512×512 |
| [Industrial Microscope](https://polyhaven.com/a/industrial_microscope) | Lukas Walzer | HATTES inspection bench | 512×512 |

Surface maps are under `Assets/Environment/External/Metro/Surfaces/<source ID>/`. The microscope is under `Assets/Environment/External/MetroDressing/industrial_microscope/`. It was imported from the verified glTF package and exported as FBX 7.4 with its original UVs and a single material. Blender reported 16,598 source triangles and 7,857 exported triangles with 8,621 vertices across both meshes. The cable mesh is preserved. Reimported bounds measured 0.215 × 0.498 × 0.462 m in Blender. The builder fits the instrument on the measured tabletop and the prop uses the existing LOD and shared material path.

V2.3 adds three natural mechanical recordings released into the public domain by their PDSounds authors. Permission is documented on each individual Commons file page, including commercial modification and redistribution. No attribution is required. [AUDIO_PROVENANCE.json](AUDIO_PROVENANCE.json) contains original download paths, SHA-1 values, trim points and processing.

- stephan, **Rusty metal door clasp**, for the administration and station bolts at the end of closure. [Source](https://commons.wikimedia.org/wiki/File:Rusty_metal_door_clasp.ogg)
- stephan, **Metal cabinet door jarring**, for the transfer panel release. [Source](https://commons.wikimedia.org/wiki/File:Metal_cabinet_door_jarring.ogg)
- ezwa, **Train doors closing**, for the sliding leaves on the passenger carriage. [Source](https://commons.wikimedia.org/wiki/File:Train_doors_closing.ogg)

### V2.3 Teaching and maintenance equipment

The individually listed models are [Poly Haven CC0](https://polyhaven.com/license), which permits commercial use, modification and redistribution. No attribution is required. Authors are credited below. Downloaded 1K glTF, buffer and image file URLs and MD5s are recorded in [V23_ART_SOURCES.json](Docs/V23_ART_SOURCES.json). Unity FBXs, 1K base color and OpenGL normal maps, and packed metallic/AO/smoothness maps are in `Assets/Environment/External/TeachingAndMaintenance/`. Reimport in Blender verified UVs, material slots, triangle counts, grounding and dimensions. Unity applies the existing normal, linear mask, mipmap and Android ASTC import settings.

| Asset | Author and source | Area and adaptation |
|---|---|---|
| Filmstrip Projector 8mm | PeterM, [source](https://polyhaven.com/a/filmstrip_projector_8mm) | Derslik 02, centered on the metal media desk facing the screen. Reduced from 32,697 to 15,989 triangles. The authored spools, lens housing, controls and cable geometry remain. 0.254 × 0.345 × 0.603 m at source scale (width × height × depth). |
| Projector Screen | PeterM, [source](https://polyhaven.com/a/projector_screen) | Derslik 02, tripod grounded in front of the teaching wall facing the projector. 8,727 triangles. 1.094 × 1.799 × 0.916 m. |
| Screwdrivers 02 | BKS, [source](https://polyhaven.com/a/screwdrivers_02) | Metro distribution fuse bench, laid to the side of the quest item and report. 3,548 triangles. 0.100 × 0.027 × 0.270 m. |

The supplied 1K color and normal maps are retained. Masks are packed from the downloaded source ARM images at 256–512 px. Identical maps share the same texture path within the projector asset.

### V2.3 corrections to existing Metro material maps

The previous generated masks for 28 Metro models were identical flat RGBA files. Repacked 37 Unity masks from their original, individually matched and checksum-verified [Poly Haven CC0 sources](https://polyhaven.com/license). This includes ventilation, practical fixtures, track-side equipment, generators, cabinets used as props, and tools. The blender-imported PA horn also uses its matching original [Megaphone 01](https://polyhaven.com/a/Megaphone_01) surface channels. These are mask repairs on licensed existing geometry. Exact source URLs, creators, resolutions and hashes are recorded in [V23_MATERIAL_REPAIRS.json](Docs/V23_MATERIAL_REPAIRS.json).

The distribution breaker cabinet and white control enclosure are also restored from the corresponding BlenderKit CC0 GLB source masks. The original embedded base-color and metal/roughness hashes and original package SHA-256 values are in [V23_MATERIAL_REPAIRS.json](Docs/V23_MATERIAL_REPAIRS.json). The source provides metal and roughness without a separate occlusion map. The packed 512px texture therefore uses a neutral occlusion channel for both cabinet surfaces.

## Opening V0.2 Blender production candidate (2026-12-23)

No newly downloaded third-party assets or synthesized audio. Production generator reuses the repository's existing LFS assets and preserves their attribution and license terms:

- Protagonist `Assets/Characters/Protagonist/exported-model.fbx` and existing Avatar material maps (established game model, no new character asset redistribution outside the existing project).
- Graphite four-door sedan (Innerscene, CC0 1.0), existing sedan textures/retouch, wall_clock (PierreB3D, Poly Haven CC0), fern_02 (Rob Tuytel/Rico Cilliers, Poly Haven CC0), and existing first-party Radiator_CastIron: see [environment asset provenance](Assets/Environment/ASSET_PROVENANCE.md) and [interaction assets](CHAPTER1_INTERACTION_ASSETS.md).
- Existing Asphalt025C PBR maps (ambientCG CC0), Cracked Concrete Wall maps (Dimitrios Savva, Poly Haven CC0), and existing facility steel entrance: see [opening rain asset sources](Docs/OPENING_RAIN_ASSETS.md).
- Existing renamed MenuSans font subset and its OFL notice: `Assets/Resources/PremiumMenu/Barlow-OFL.txt`. Turkish sign characters are converted to individual 3D mesh objects, not images.
- New procedural materials, geometry, animation keyframes, cue sheet and render pipeline are project-authored; preview renders derive from these sources. No reference image is used as footage, texture or implementation screenshot.

## Opening V0.3 offline art revision (2026-12-23)

These newly acquired [Poly Haven CC0 1.0](https://polyhaven.com/license) assets may be used commercially, modified and redistributed. The exact publisher file URLs, sizes and MD5 checksums (including glTF buffers and original PBR textures) are pinned in [assets_v03.json](Tools/Cinematics/assets_v03.json); `prepare_assets.py` verified every local file. They reside only in the ignored offline production cache, not the Unity project or Android player.

| Asset | Author | Production use |
| --- | --- | --- |
| [Tree Small 02](https://polyhaven.com/a/tree_small_02) | Rico Cilliers | Original high-detail tree geometry and albedo/normal/ARM maps; shared mesh instances along the route. |
| [Mid Century Lounge Chair](https://polyhaven.com/a/mid_century_lounge_chair) | Kuutti Siitonen | Genuine upholstered wood chair mesh, original PBR maps; fitted to protagonist seating. |
| [Evening Road 01 Pure Sky](https://polyhaven.com/a/evening_road_01_puresky) | Sergej Majboroda (original), Jarod Guest (sky edits) | Real HDR sky and indirect illumination, not a background motion plate. |

Reused existing licensed project assets including the worn wooden bookshelf, encyclopedia set, scanned Wood035, Plaster007, Bricks097 and PavingStones141 surfaces, sedan, protagonist and facility models. Existing provenance remains authoritative. The owner-provided reference images are reproduced solely in clearly labeled comparison evidence; none is applied to scene geometry, used as a video, or distributed as a third-party model. No audio assets added. Bespoke interior, architecture and prop meshes are still project-authored, not newly acquired detailed commercial car or Turkish building scans.

### Academy gate V1
- Independent extruded glyph geometry generated from the project's existing renamed MenuSans (Barlow, SIL OFL) font; see `Assets/Resources/PremiumMenu/Barlow-OFL.txt`. Reproducible script: `Tools/Cinematics/generate_academy_glyphs.py`. Existing ambientCG masonry/road/metal surfaces and already documented courtyard shrubs/foliage and Poly Haven Tree Small 02 are reused. No additional proprietary or third-party downloads were added for this gate update.

### Generated cinematic ambience
- The original generated source latent is retained in `Assets/Audio/Chapter1/Cinematic/`. Commit 7410cac replaced the unavailable generated WAV with a valid 30-second procedural rain-only PCM fallback (8 kHz mono), mirrored in Resources. No voice or music was generated. The higher-quality Sound output is not included in that commit.

### Realtime opening — scanned environment revision (2026-12-28)

Additional commercial-use and redistribution-permitted [Poly Haven CC0](https://polyhaven.com/license) sources, downloaded and verified against the publisher MD5 and file size manifest. No copyrighted game assets or owner reference images are used as textures. The exact URLs, original source creators and pinned file hashes are in [assets_v03.json](Tools/Cinematics/assets_v03.json).

| Source | Author | Use |
| --- | --- | --- |
| [modular_urban_apartments_facade](https://polyhaven.com/a/modular_urban_apartments_facade) | James Ray Cock | Actual paired masonry/window/door assemblies on all four faces of nearby houses |
| [street_lamp_01](https://polyhaven.com/a/street_lamp_01) | Josh Dean | Modeled weathered street fixtures |
| [rock_moss_set_01](https://polyhaven.com/a/rock_moss_set_01) | Kless Gyzen | Scanned moss-covered roadside rocks |
| [wooden_table_02](https://polyhaven.com/a/wooden_table_02) | Serhii Khromov | Actual textured table mesh |
| [potted_plant_02](https://polyhaven.com/a/potted_plant_02) | Rico Cilliers | Room plant |
| [grass_ground](https://polyhaven.com/a/grass_ground) | Charlotte Baglioni | Terrain color/normal/ARM/height |
| [brown_mud_leaves_01](https://polyhaven.com/a/brown_mud_leaves_01) | Rob Tuytel | Wet soil |
| [clay_roof_tiles_02](https://polyhaven.com/a/clay_roof_tiles_02) | Amal Kumar | Roof surface |
| [brown_leather](https://polyhaven.com/a/brown_leather) | Rob Tuytel | Steering rim and worn leather |
| [herringbone_parquet](https://polyhaven.com/a/herringbone_parquet) | Jenelle van Heerden, Sergej Majboroda | Room floor |
| [old_stone_wall_02](https://polyhaven.com/a/old_stone_wall_02) | Charlotte Baglioni | Retaining masonry |
| [asphalt_02](https://polyhaven.com/a/asphalt_02) | Rob Tuytel | Wet asphalt |
| [fabric_leather_01](https://polyhaven.com/a/fabric_leather_01) | Rob Tuytel | Dashboard grain |
| [damaged_plaster](https://polyhaven.com/a/damaged_plaster) | Amal Kumar | Wall plaster |

### 2026-12-31 — Hillside shops, roadside and study

[District inventory](Tools/Cinematics/district.json) lists 222 distinct model IDs with the original Poly Haven asset links, artists, file URLs, sizes, publisher MD5 values and placement groups. All 222 are [CC0 1.0](https://polyhaven.com/license). The ten entries marked existing are excluded from the new-source count. A second instance of the same plant outside the study window adds no new ID. Source archives stay in the ignored cache. The build processes meshes, UVs and PBR maps for redistribution with the game. The SHA of a game commit pins the inventory. Downloaded content is checked before Blender opens it. These counts describe sources and do not certify artistic quality or camera visibility.

AfterHours.ogg is original instrumental menu music generated with OpenAI Sound for this project, edited for a continuous 44-second loop. It contains no imported game soundtrack. The pre-existing menu background movie and story recordings retain their original credits.

### 2026-12-31 — Environmental density sources (requirement 8)

The density pass adds three pinned inventories beside `district.json`, all
[CC0 1.0](https://polyhaven.com/license) Poly Haven sources recorded with author,
asset link, per-file download URL, publisher MD5 and byte size:

| Inventory | Assets | Files | Pinned |
| --- | --- | --- | --- |
| `Tools/Cinematics/district_nature.json` | 42 | 261 | 2.03 GB |
| `Tools/Cinematics/district_street.json` | 26 | 154 | 87 MB |
| `Tools/Cinematics/surfaces.json` | 121 | 369 | 254 MB |

`Tools/Cinematics/pin_manifest.py` is the only writer. It verifies every file
against the publisher MD5 and size before recording it and replaces the manifest
atomically. `prepare_assets.py` re-verifies the same records before Blender opens
anything, so a substituted or truncated download is rejected rather than used.
All 42 nature assets are referenced by the shot planner; `tree_small_02` is
reused from `district.json` instead of being pinned twice. The 121 surface sets
form a role-keyed library, and the driving shot draws 17 of them across 11
roles; the rest are reserved for indoor and gameplay zones rather than forced
onto the street.
Cache archives stay outside `Assets/` and are not redistributed; the build
processes meshes, UVs and PBR maps into the game. These counts describe verified
sources, not artistic quality, camera visibility or device performance.

### 2026-12-31 — Drive-shot storm HDRI

| Asset | Author | License | Source | Local file |
| --- | --- | --- | --- | --- |
| [approaching_storm](https://polyhaven.com/a/approaching_storm) 2K HDR | Greg Zaal / Poly Haven | [CC0 1.0](https://polyhaven.com/license), commercial use and redistribution allowed | [download](https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/2k/approaching_storm_2k.hdr) | `Assets/Environment/External/Opening/approaching_storm_2k.hdr` |

Byte-identical to the publisher file: 6,388,690 bytes, MD5
`ba38ced7364a37bdf46235b2d76011b0`, Radiance `-Y 1024 +X 2048`. Verified against
`https://api.polyhaven.com/files/approaching_storm` on 2026-12-31. It replaces the
clear-evening `kloppenheim_07_puresky` panorama **for the drive shot only**; the
room keeps its authored evening sky. The committed `.meta` imports it as a linear
2D latlong panorama (sRGB off, clamp, 4096 cap) because `Skybox/Panoramic` samples
it with `_Mapping = 1`. `RealtimeOpeningBuilder` now fails the build when the drive
shot cannot load it, instead of silently shipping the tinted grey stand-in.

