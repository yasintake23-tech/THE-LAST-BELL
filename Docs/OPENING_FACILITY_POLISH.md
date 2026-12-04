# Harput exterior asset and geometry notes

The entrance load failure in Android run [47392172286](https://github.com/yasintake23-tech/THE-LAST-BELL/actions/runs/47392172286) occurred before scene serialization. Unity imported the previous broken window mesh at a 150-unit width and bounded calibration rejected it because there was no entry for either window variant. Both variants now have their measured 1.50 m source width before rescaling to the original 2.12 m bays. The exterior test also shares the sedan position with the builder because the approved rain redesign parked it off the center axis.

## Entrance and enclosure

- [Workshop Industrial Steel Door](https://www.innerscene.com/tools/library/3d-parts/workshop-industrial-steel-door-4773934f), Innerscene, CC0. The source assembly supplies the steel jambs, stops, lintel, threshold, wired glass, frame, hinges, latch, lever and kick plate. The moving assembly is mirrored to make a 2.01 m entrance, with one fixed frame and separate inward-opening hinge axes. The authored hardware assignments remain in use. The wired panes use the source normal with a muted translucent finish. The steel leaves use existing [Rusty Metal 02](https://polyhaven.com/a/rusty_metal_02), CC0.
- [Metro Wall Sign Frame](https://tevy.dev/models/metro-wall-sign-frame), Tevy, CC0, pinned [GLB v1](https://tevy.dev/models/metro-wall-sign-frame/v1/lod0.glb). The framed panel is mounted at 3.23 m with slotted plates from the sourced gate latch and weathered enamel using Rusty Metal 02. The lettering is printed as HARPUT and EĞİTİM TESİSİ using the project's existing licensed Roboto Bold font. The frames and plate surfaces are modeled assets.
- [Town Concrete Block Wall Kit](https://3d.freegameui.net/en/models/town-concrete-block-wall-kit), Free Game 3D Assets, CC0. BW8L opaque block, coping and foundation geometry and BWG pier geometry retain the source PBR atlases at up to 1K. The side and rear walls reach 3.42 m. Four exterior corners meet the building wall or overlap the rear return. Three contiguous box colliders close the courtyard.
- [Rollershutter Door](https://polyhaven.com/a/rollershutter_door), Poly Haven, CC0. Two closed shutter modules from the weathered non-graffiti variant fill the former rear gate bay. A source concrete pier screens the center seam. The old transparent-style perimeter and the placeholder neighborhood and grass geometry are removed from the build.
- [Leaves](https://grab3d.com/models/nature/leaf/), Grab3D, CC0. The curled leaves use their source texture set, with a reduced 2,250-triangle mesh. Placeable leaf patches remain close to the asphalt near runoff and joints.

## New placed courtyard objects

All Poly Haven entries are [CC0](https://polyhaven.com/license). The listed runtime counts are after selecting appropriate authored variants and applying mesh reductions, where needed. Small-object textures are capped at 512 px. Original packed maps are converted to Unity metallic, smoothness and occlusion slots.

| Asset | Author | Runtime triangles | Source |
| --- | --- | ---: | --- |
| Modular Street Seating | Stuart Attenborrow | 11,288 | [Asset](https://polyhaven.com/a/modular_street_seating) |
| Security Camera 01 | Alexander Otterbeck, Yann Kervran | 7,599 | [Asset](https://polyhaven.com/a/security_camera_01) |
| Planter Box 01 | James Ray Cock | 8,094 | [Asset](https://polyhaven.com/a/planter_box_01) |
| Planter Pot Clay | Amal Kumar | 3,080 | [Asset](https://polyhaven.com/a/planter_pot_clay) |
| Watering Can Metal 01 | Charles Nderitu | 11,837 | [Asset](https://polyhaven.com/a/watering_can_metal_01) |
| Dry Branches Medium 01 | Rico Cilliers | 5,933 | [Asset](https://polyhaven.com/a/dry_branches_medium_01) |
| Dead Quiver Branch 01 | Greg Zaal, Jenelle van Heerden | 3,499 | [Asset](https://polyhaven.com/a/dead_quiver_branch_01) |
| Shrub 02 | Rico Cilliers | 7,590 | [Asset](https://polyhaven.com/a/shrub_02) |
| Shrub 03 | Rico Cilliers | 2,134 | [Asset](https://polyhaven.com/a/shrub_03) |
| Barrel 03 | Serhii Khromov | 1,473 | [Asset](https://polyhaven.com/a/barrel_03) |
| Plastic Monobloc Chair 01 | Kuutti Siitonen | 3,356 | [Asset](https://polyhaven.com/a/plastic_monobloc_chair_01) |
| Tool Cart | Savva Zakharov | 13,500 | [Asset](https://polyhaven.com/a/tool_cart) |
| Fire Hydrant | Gonçalo Felício | 10,496 | [Asset](https://polyhaven.com/a/fire_hydrant) |
| Can Rusted | Rahul Chaudhary | 3,520 | [Asset](https://polyhaven.com/a/can_rusted) |
| Modular Industrial Pipes 01 | Jorge Camacho | 648 | [Asset](https://polyhaven.com/a/modular_industrial_pipes_01) |
| Modular Airduct Circular 01 | Riley Queen | 3,532 | [Asset](https://polyhaven.com/a/modular_airduct_circular_01) |
| Outdoor Table Chair Set 01 | James Ray Cock | 9,828 | [Asset](https://polyhaven.com/a/outdoor_table_chair_set_01) |
| Gate Latch 01 | Desktoy | 5,480 | [Asset](https://polyhaven.com/a/gate_latch_01) |
| Garden Hose Wall Mounted 01 | Kuutti Siitonen | 11,684 | [Asset](https://polyhaven.com/a/garden_hose_wall_mounted_01) |
| Metal Jug | Anzor Lezhava | 6,040 | [Asset](https://polyhaven.com/a/metal_jug) |
| Fallen leaves | Grab3D | 2,250 | [Asset](https://grab3d.com/models/nature/leaf/) |

The bench combines source seating, support and armrest pieces. The camera, service pipes, ventilation grille and hose are attached to the building. The planters and loose items are grounded in separate yard clusters. New growth adds 59 sourced grass tufts, seven ivy sections, five ferns, two bushes and ten leaf patches including the separately catalogued courtyard patch. The doorway, walking axis, beginning camera, chapter content, audio references and interior interactions keep the existing gameplay code.

The entrance practical uses the visible wall fixture. The window cavity keeps an opaque backdrop behind imported sash and glass. The wet asphalt retains the previous low-resolution planar reflection path and uses one local procedural normal perturbation for nearby rain rings on supported quality settings. No runtime textures are generated by the rain effect.

The two vestibule side doors use the original single-leaf version of the same CC0 Innerscene model and share its existing texture atlas. Each door is mounted in a fitted wall opening and remains a permanent physical boundary. The visible lever anchors on the exterior entrance drive hand placement even when Unity changes imported renderer names.
