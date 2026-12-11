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
