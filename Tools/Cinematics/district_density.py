"""Deterministic placement plans for the rainy Academy approach environment.

Pure standard library, no Blender. build_opening.py turns these plans into real
geometry, and check_environment_density.py replays the identical plans to prove
spacing, role coverage and variation hold. Keeping the decisions out of bpy code
is what makes the density rules testable without launching Blender.
"""
import math
import random

# Mature tree species. height is the authored specimen height in metres, canopy the
# crown radius spacing respects, tint the neutral per-instance leaf hue spread.
TREES = [
    dict(id='fir_tree_01', height=12.5, canopy=2.9, tint=.030),
    dict(id='pine_tree_01', height=10.5, canopy=3.1, tint=.050),
    dict(id='island_tree_01', height=8.2, canopy=3.6, tint=.070),
    dict(id='island_tree_02', height=7.0, canopy=3.2, tint=.060),
    dict(id='island_tree_03', height=9.0, canopy=3.8, tint=.080),
    dict(id='jacaranda_tree', height=7.6, canopy=3.4, tint=.090),
    dict(id='quiver_tree_01', height=6.2, canopy=2.1, tint=.040),
    dict(id='quiver_tree_02', height=5.4, canopy=1.9, tint=.050),
]
# Wildflowers seeded into the verge; kept apart so their count can be asserted.
WILDFLOWERS = [
    dict(id='flower_gazania', height=.26, canopy=.34), dict(id='flower_ursinia', height=.32, canopy=.36),
    dict(id='flower_empodium', height=.30, canopy=.30), dict(id='flower_heliophila', height=.36, canopy=.42),
    dict(id='flower_stinkkruid', height=.40, canopy=.34),
]
# Young growth, bushes, weeds, ferns, wildflowers and grass clumps.
UNDERSTOREY = [
    dict(id='fir_sapling', height=1.9, canopy=.8), dict(id='shrub_01', height=1.2, canopy=1.1),
    dict(id='shrub_02', height=1.0, canopy=1.0), dict(id='shrub_03', height=1.4, canopy=1.2),
    dict(id='weed_plant_02', height=.7, canopy=.6), dict(id='fern_02', height=.6, canopy=.7),
    dict(id='periwinkle_plant', height=.5, canopy=.7), dict(id='dandelion_01', height=.3, canopy=.3),
    dict(id='nettle_plant', height=.8, canopy=.6), dict(id='moss_01', height=.2, canopy=.5),
    dict(id='grass_bermuda_01', height=.25, canopy=.4),
] + WILDFLOWERS
# Individual fallen leaves scattered over the litter carpets.
LEAVES = ['dry_quiver_leaf']
# Ground-hugging tufts for the dense verge; pinned, not procedurally painted.
GRASS = ['grass_bermuda_01']
# Already licensed in the project before this pass; not re-downloaded.
REUSED = {'tree_small_02'}

# Deadwood, roots and leaf litter give the verges a lived-in history.
DEBRIS = ['dead_quiver_trunk', 'dead_tree_trunk_02', 'bark_debris_01',
          'tree_stump_01', 'tree_stump_02', 'pine_roots', 'root_cluster_01',
          'root_cluster_02', 'single_root']
ROCKS = ['namaqualand_boulder_02', 'namaqualand_boulder_04', 'namaqualand_boulder_06',
         'boulder_01', 'rock_07', 'rock_09', 'rock_moss_set_02', 'namaqualand_stones_01']

# Ten distinct bodies: silhouette, proportions, colour, age and wear all differ.
VEHICLES = [
    dict(id='sedan_1990s', style='saloon', length=4.55, width=1.76, height=1.42,
         wheelbase=2.62, wheel=.31, colour=(.30, .32, .35), wear=.35),
    dict(id='hatchback_compact', style='hatch', length=3.86, width=1.66, height=1.46,
         wheelbase=2.44, wheel=.29, colour=(.62, .20, .18), wear=.55),
    dict(id='estate_wagon', style='estate', length=4.72, width=1.80, height=1.50,
         wheelbase=2.72, wheel=.31, colour=(.20, .26, .30), wear=.42),
    dict(id='coupe_80s', style='coupe', length=4.45, width=1.80, height=1.30,
         wheelbase=2.56, wheel=.30, colour=(.70, .66, .58), wear=.18),
    dict(id='panel_van', style='van', length=5.10, width=1.94, height=2.18,
         wheelbase=3.10, wheel=.33, colour=(.85, .85, .82), wear=.60),
    dict(id='box_truck', style='truck', length=6.60, width=2.10, height=2.95,
         wheelbase=3.60, wheel=.42, colour=(.28, .34, .30), wear=.72),
    dict(id='pickup_work', style='pickup', length=5.35, width=1.90, height=1.86,
         wheelbase=3.20, wheel=.36, colour=(.24, .28, .36), wear=.66),
    dict(id='minibus_shuttle', style='minibus', length=6.10, width=2.02, height=2.55,
         wheelbase=3.40, wheel=.34, colour=(.86, .82, .74), wear=.50),
    dict(id='suv_mid', style='suv', length=4.86, width=1.90, height=1.82,
         wheelbase=2.86, wheel=.35, colour=(.16, .18, .19), wear=.44),
    dict(id='sedan_taxi', style='saloon', length=4.62, width=1.78, height=1.48,
         wheelbase=2.68, wheel=.31, colour=(.72, .58, .10), wear=.58),
    dict(id='derelict_fastback', style='fastback', length=4.98, width=1.82, height=1.32,
         wheelbase=2.78, wheel=.30, colour=(.44, .40, .33), wear=.88),
    dict(id='hatch_3door', style='hatch3', length=3.78, width=1.64, height=1.40,
         wheelbase=2.40, wheel=.28, colour=(.16, .28, .22), wear=.62),
    dict(id='box_van_old', style='boxvan', length=5.40, width=1.98, height=2.30,
         wheelbase=3.05, wheel=.33, colour=(.55, .56, .52), wear=.78),
]

# Side silhouette per body style in metres of (y along the car, z above ground).
# The hull is extruded across the width, so these points are the real profile.
PROFILES = {
    'saloon': [(-2.275, .34), (-2.24, .55), (-2.05, .72), (-1.35, .80), (-.30, .84),
               (.55, .82), (1.10, .78), (1.72, .70), (2.05, .58), (2.20, .38),
               (2.10, .26), (-2.10, .26), (-2.275, .34)],
    'hatch': [(-1.93, .34), (-1.90, .58), (-1.72, .74), (-1.20, .82), (-.10, .88),
              (.90, .86), (1.42, .78), (1.70, .60), (1.88, .36), (1.78, .26),
              (-1.80, .26), (-1.93, .34)],
    'estate': [(-2.36, .34), (-2.33, .58), (-2.14, .78), (-1.60, .86), (-.40, .90),
               (.70, .88), (1.30, .80), (1.86, .66), (2.10, .44), (2.02, .26),
               (-2.30, .26), (-2.36, .34)],
    'coupe': [(-2.22, .30), (-2.19, .48), (-1.98, .62), (-1.10, .68), (-.05, .72),
              (.90, .70), (1.45, .62), (1.92, .50), (2.05, .32), (1.96, .22),
              (-2.16, .22), (-2.22, .30)],
    'van': [(-2.55, .36), (-2.52, .85), (-2.35, 1.55), (-1.60, 2.02), (.90, 2.06),
            (1.90, 1.95), (2.35, 1.60), (2.52, .80), (2.40, .30), (-2.42, .30), (-2.55, .36)],
    'truck': [(-3.30, .40), (-3.27, 1.05), (-3.10, 2.55), (-1.70, 2.90), (.60, 2.92),
              (1.55, 2.86), (2.55, 2.55), (3.05, 1.55), (3.25, .80), (3.10, .34),
              (-3.18, .34), (-3.30, .40)],
    'pickup': [(-2.68, .38), (-2.62, .95), (-1.10, 1.02), (-1.02, 1.72), (.05, 1.80),
               (1.05, 1.74), (1.12, 1.05), (2.42, 1.00), (2.62, .82), (2.55, .32),
               (-2.60, .32), (-2.68, .38)],
    'minibus': [(-3.05, .40), (-3.02, .95), (-2.92, 2.10), (-2.20, 2.42), (1.80, 2.44),
                (2.60, 2.28), (2.95, 1.70), (3.05, .90), (2.94, .34), (-2.95, .34), (-3.05, .40)],
    'suv': [(-2.43, .40), (-2.40, .72), (-2.24, 1.05), (-1.55, 1.14), (-.30, 1.18),
            (.80, 1.16), (1.42, 1.10), (1.92, .96), (2.28, .70), (2.38, .42),
            (2.26, .30), (-2.30, .30), (-2.43, .40)],
    'fastback': [(-2.48, .32), (-2.46, .52), (-2.30, .70), (-1.70, .80), (-.60, .86),
                 (.35, .84), (1.20, .76), (1.90, .62), (2.30, .44), (2.28, .26),
                 (-2.40, .26), (-2.48, .32)],
    'hatch3': [(-1.88, .32), (-1.85, .56), (-1.70, .70), (-1.10, .78), (-.10, .84),
               (.85, .82), (1.30, .74), (1.60, .58), (1.78, .34), (1.70, .24),
               (-1.76, .24), (-1.88, .32)],
    'boxvan': [(-2.70, .36), (-2.68, .92), (-2.60, 1.70), (-2.10, 2.06), (1.05, 2.08),
               (1.95, 1.94), (2.35, 1.50), (2.55, .86), (2.44, .30), (-2.58, .30),
               (-2.70, .36)],
}
# Cabin (greenhouse) bands per style: y front, y rear, roof height, tumblehome.
CABINS = {
    'saloon': (-.42, 1.42, 1.36, .11), 'hatch': (-1.06, 1.28, 1.42, .10),
    'estate': (-1.30, 1.80, 1.44, .10), 'coupe': (-.10, 1.42, 1.24, .12),
    'van': (-2.10, .40, 2.12, .05), 'truck': (-2.95, -1.72, 2.78, .08),
    'pickup': (-1.05, .30, 1.80, .09), 'minibus': (-2.60, 1.30, 2.42, .06),
    'suv': (-1.16, .86, 1.78, .09), 'fastback': (-.55, .95, 1.26, .13),
    'hatch3': (-1.18, 1.02, 1.36, .10), 'boxvan': (-2.05, 1.15, 2.26, .05),
}


def rng(seed):
    return random.Random(seed)


GOLDEN_ANGLE = 2.399963229728653
TAU = 6.283185307179586


def wind_phase(index, offset=0.0, jitter=0.0):
    """Spread wind phases by the golden angle instead of drawing them freely.

    Independent uniform draws occasionally land two adjacent plants within a
    hundredth of a radian and they visibly breathe in lockstep. A golden-angle
    sequence keeps every neighbour's phase apart while staying irregular.
    """
    return (offset + index * GOLDEN_ANGLE + jitter) % TAU


def bands(start, end, spacing, seed):
    """One jittered position per band: no run of evenly spaced objects survives."""
    random_ = rng(seed)
    count = max(1, int(round((end - start) / spacing)))
    step = (end - start) / count
    return [start + (index + .5) * step + random_.uniform(-.26, .26) * step
            for index in range(count)]


def species_cycle(seed):
    """Interleaved species order so neighbouring trunks are never the same model."""
    random_ = rng(seed)
    order = []
    while len(order) < 600:
        block = list(TREES)
        random_.shuffle(block)
        order.extend(block)
    return order


def frame_point(frame, s, lateral):
    """frame(s) -> ((x, y, z), (nx, ny, nz)) with plain numeric tuples."""
    point, normal = frame(s)
    length = math.hypot(normal[0], normal[1]) or 1.0
    return (point[0] + normal[0] / length * lateral,
            point[1] + normal[1] / length * lateral,
            point[2])


def vegetation_plan(frame, start, end, road_half, seed, ground=None, keep_out=None,
                    sides=(-1, 1)):
    """Trees, understorey, deadwood, rocks and leaf litter either side of the road."""
    random_ = rng(seed ^ 0x5EED)
    species = species_cycle(seed)
    trees, understorey, debris, rocks = [], [], [], []
    cursor = 0
    # One shared counter keeps tree, shrub and grass wind phases from colliding.
    wind_index = 0
    # (lateral offset from the kerb, spacing, acceptance, scale bias, lod)
    lanes = ((road_half + 3.0, 9.5, 5.4, .72, 1.00, 'near'),
             (road_half + 9.5, 27.0, 7.6, .80, 1.10, 'mid'),
             (road_half + 27.0, 92.0, 14.0, .90, 1.30, 'far'))
    for side in sides:
        for low, high, spacing, accept, bias, lod in lanes:
            for base in bands(start, end, spacing, seed + int(low * 7) + side * 13):
                s = base + random_.uniform(-3.2, 3.2)
                lane = random_.uniform(low, high) * side
                x, y, z = frame_point(frame, s, lane)
                if ground is not None:
                    z = ground(x, y)
                    if z is None:
                        continue
                if keep_out and keep_out(x, y):
                    continue
                if random_.random() > accept:
                    continue
                entry = species[cursor]
                cursor += 1
                trees.append(dict(asset=entry['id'], x=x, y=y, z=z, s=s, lateral=lane,
                                  yaw=random_.uniform(0., 360.),
                                  lean=random_.uniform(-4.5, 4.5),
                                  height=round(min(20.0, entry['height'] * bias *
                                                   random_.uniform(.82, 1.19)), 3),
                                  tint=round(random_.uniform(-entry['tint'], entry['tint']), 4),
                                  wind=dict(phase=round(wind_phase(wind_index,
                                                                  jitter=random_.uniform(-.02, .02)), 3),
                                            amplitude=round(random_.uniform(.45, 1.1) / bias, 3),
                                            frequency=round(random_.uniform(.5, .95), 3)),
                                  lod=lod))
                wind_index += 1
    for side in sides:
        # Clumped understorey along the shoulder and under the tree line.
        for base in bands(start, end, 6.4, seed + 91 + side):
            for _ in range(random_.randint(1, 2)):
                lane = random_.uniform(road_half + .5, road_half + 12.0) * side
                x, y, z = frame_point(frame, base + random_.uniform(-1.5, 1.5), lane)
                if ground is not None:
                    z = ground(x, y)
                    if z is None:
                        continue
                if keep_out and keep_out(x, y):
                    continue
                entry = random_.choice(UNDERSTOREY)
                understorey.append(dict(asset=entry['id'], x=x, y=y, z=z,
                                        yaw=random_.uniform(0., 360.),
                                        height=round(entry['height'] * random_.uniform(.7, 1.4), 3),
                                        tint=round(random_.uniform(-.09, .09), 4),
                                        wind=dict(phase=round(wind_phase(wind_index, 1.1,
                                                                        random_.uniform(-.02, .02)), 3),
                                                  amplitude=round(random_.uniform(.5, 1.2), 3),
                                                  frequency=round(random_.uniform(.8, 1.4), 3))))
                wind_index += 1
    # Dense grass tufts along both shoulders. Hundreds of separate clumps read as
    # a broken verge at walking distance; one stretched carpet never does.
    grass = []
    for side in sides:
        for base in bands(start, end, 1.30, seed + 313 + side):
            if random_.random() > .86:
                continue
            lane = random_.uniform(road_half + .12, road_half + 5.2) * side
            x, y, z = frame_point(frame, base + random_.uniform(-.42, .42), lane)
            if ground is not None:
                z = ground(x, y)
                if z is None:
                    continue
            if keep_out and keep_out(x, y):
                continue
            grass.append(dict(asset=GRASS[0], x=x, y=y, z=z,
                              yaw=random_.uniform(0., 360.),
                              height=round(random_.uniform(.16, .36), 3),
                              tint=round(random_.uniform(-.12, .12), 4),
                              wind=dict(phase=round(wind_phase(wind_index, 2.3,
                                                              random_.uniform(-.02, .02)), 3),
                                        amplitude=round(random_.uniform(.6, 1.3), 3),
                                        frequency=round(random_.uniform(1.1, 1.9), 3))))
            wind_index += 1
    for tree in trees:
        if random_.random() > .30:
            continue
        # Under every third mature tree: roots, a torn branch and leaf litter.
        for asset in random_.sample(DEBRIS, random_.randint(1, 2)):
            x = tree['x'] + random_.uniform(-2.4, 2.4)
            y = tree['y'] + random_.uniform(-2.4, 2.4)
            z = ground(x, y) if ground else tree['z']
            if z is None:
                continue
            debris.append(dict(asset=asset, x=x, y=y, z=z, yaw=random_.uniform(0., 360.),
                               scale=round(random_.uniform(.5, 1.25), 4), tree=tree['asset']))
        if random_.random() > .30:
            x = tree['x'] + random_.uniform(-1.6, 1.6)
            y = tree['y'] + random_.uniform(-1.6, 1.6)
            z = ground(x, y) if ground else tree['z']
            if z is not None:
                rocks.append(dict(asset=random_.choice(ROCKS), x=x, y=y, z=z,
                                  yaw=random_.uniform(0., 360.),
                                  scale=round(random_.uniform(.35, 1.2), 4)))
    litter, leaves = [], []
    for tree in trees:
        # Roughly half the crowns drop a carpet, so the verge is patchy rather
        # than one continuous mat of leaves.
        if random_.random() > .58:
            continue
        radius = random_.uniform(1.05, 2.85)
        x = tree['x'] + random_.uniform(-.9, .9)
        y = tree['y'] + random_.uniform(-.9, .9)
        z = ground(x, y) if ground else tree['z']
        if z is None:
            continue
        # Tints are quantized so the builder reuses one material per tint step
        # instead of minting a material per patch.
        litter.append(dict(x=x, y=y, z=z, yaw=random_.uniform(0., 360.),
                           size=round(radius * 2, 3),
                           tint=round(random_.uniform(-.14, .10) * 20) / 20,
                           tree=tree['asset']))
        for _ in range(random_.randint(2, 5)):
            lx = x + random_.uniform(-radius, radius)
            ly = y + random_.uniform(-radius, radius)
            lz = ground(lx, ly) if ground else z
            if lz is None:
                continue
            leaves.append(dict(asset=random_.choice(LEAVES), x=lx, y=ly, z=lz,
                               yaw=random_.uniform(0., 360.),
                               tilt=round(random_.uniform(-14., 14.), 2),
                               roll=round(random_.uniform(-14., 14.), 2),
                               scale=round(random_.uniform(.72, 1.45), 3)))
    # Moss grows where the canopy keeps the ground damp: a patch at the trunk
    # base, plus a few patches on the shaded side of the verge.
    moss = []
    for tree in trees:
        if random_.random() > .62:
            continue
        radius = random_.uniform(.45, 1.55)
        x = tree['x'] + random_.uniform(-.35, .35)
        y = tree['y'] + random_.uniform(-.35, .35)
        z = ground(x, y) if ground else tree['z']
        if z is None:
            continue
        moss.append(dict(x=x, y=y, z=z, yaw=random_.uniform(0., 360.),
                         size=round(radius * 2, 3),
                         tint=round(random_.uniform(-.10, .12) * 20) / 20,
                         tree=tree['asset']))
    return dict(trees=trees, understorey=understorey, grass=grass, debris=debris, rocks=rocks,
                litter=litter, leaves=leaves, moss=moss)


def litter_mesh(patch, ground=None, steps=3):
    """World-space vertices, faces and UVs for one ground-cover carpet.

    The carpet is a coarse grid draped over the terrain, with a rounded, gently
    undulating outline and a few millimetres of surface relief, so it reads as an
    accumulation of wet leaves instead of a flat decal rectangle. Winding is
    upward so the single-sided Standard shader keeps the surface visible. UVs
    repeat once per ~1.1 m so the scanned leaf/moss maps do not stretch.
    """
    half = patch['size'] / 2
    repeat = max(1., patch['size'] / 1.1)
    verts, faces, uvs = [], [], []
    for row in range(steps + 1):
        for col in range(steps + 1):
            u = -1 + 2 * col / steps
            v = -1 + 2 * row / steps
            shrink = 1 - .22 * (u * u * v * v)
            x = patch['x'] + u * half * shrink
            y = patch['y'] + v * half * .82 * shrink
            z = ground(x, y) if ground else patch['z']
            z = patch['z'] if z is None else z
            verts.append((x, y, z + .010 + .0035 * math.sin(4.1 * x + 2.3 * y + patch['yaw'])))
            uvs.append((col / steps * repeat, row / steps * repeat))
    for row in range(steps):
        for col in range(steps):
            a = row * (steps + 1) + col
            faces.append((a, a + 1, a + steps + 2, a + steps + 1))
    return verts, faces, uvs


ROADSIDE = ['fire_hydrant', 'metal_trash_can', 'modular_street_seating',
            'modular_chainlink_fence', 'WetFloorSign_01', 'gate_latch_01',
            'trashbag', 'cardboard_box_01', 'plastic_crate_02', 'plastic_crate_03',
            'hand_truck', 'industrial_storage_cart', 'painted_wooden_bench',
            'planter_box_01', 'planter_box_02', 'planter_box_03', 'barrel_03',
            'metal_toolbox', 'long_life_food', 'modular_pipes', 'street_lamp_02',
            'old_tyre', 'rusted_wheel_rim_01', 'rusted_wheel_rim_02']


PROP_COOLDOWN = 5


def prop_sequence(count, seed, catalogue=ROADSIDE, cooldown=PROP_COOLDOWN):
    """Shuffled catalogue passes with a cooldown, so props never form a cycle.

    A plain ``index % len(catalogue)`` order repeats the same short sequence
    along the whole street and every prop always follows the same predecessor,
    which reads as a placed row. Each pass here is reshuffled and any prop still
    inside the cooldown window is deferred to the next pass.
    """
    items = sorted(catalogue)
    if not items or count <= 0:
        return []
    cooldown = max(0, min(cooldown, len(items) - 1))
    random_ = rng(seed ^ 0x9E3779B9)
    picks, recent = [], []
    while len(picks) < count:
        bag = items[:]
        random_.shuffle(bag)
        for asset in bag:
            if len(picks) >= count:
                break
            if asset in recent:
                continue
            picks.append(asset)
            recent.append(asset)
            del recent[:max(0, len(recent) - cooldown)]
    return picks


def street_plan(frame, start, end, road_half, seed, ground=None, keep_out=None):
    """Poles with sagging spans, kerb drainage, covers and roadside clutter."""
    random_ = rng(seed ^ 0x5717E)
    poles, spans, covers, drains, props = [], [], [], [], []
    previous = None
    for s in bands(start, end, 26.0, seed + 5):
        side = -1 if random_.random() < .55 else 1
        x, y, z = frame_point(frame, s, (road_half + .8) * side)
        if ground:
            z = ground(x, y)
            if z is None:
                continue
        pole = dict(asset='modular_electricity_poles', x=x, y=y, z=z,
                    yaw=random_.uniform(-5, 5) + (0 if side < 0 else 180),
                    scale=round(random_.uniform(.96, 1.06), 4),
                    transformer=random_.random() < .4)
        poles.append(pole)
        if previous and abs(previous['x'] - pole['x']) + abs(previous['y'] - pole['y']) < 40:
            spans.append(dict(a=previous, b=pole, sag=round(random_.uniform(1.1, 2.1), 3),
                              cables=random_.randint(2, 4)))
        previous = pole
    for s in bands(start, end, 17.0, seed + 77):
        for side in (-1, 1):
            x, y, z = frame_point(frame, s + random_.uniform(-2, 2), (road_half - .18) * side)
            if ground:
                z = ground(x, y)
                if z is None:
                    continue
            drains.append(dict(asset='water_manhole_cover', x=x, y=y, z=z + .01,
                               yaw=round(random_.uniform(0, 360), 2), scale=.62))
    for s in bands(start, end, 23.0, seed + 177):
        x, y, z = frame_point(frame, s, random_.uniform(-road_half * .45, road_half * .45))
        if ground:
            z = ground(x, y)
            if z is None:
                continue
        covers.append(dict(asset='water_manhole_cover', x=x, y=y, z=z + .012,
                           yaw=round(random_.uniform(0, 360), 2), scale=1.0))
    bands_ = bands(start, end, 6.5, seed + 311)
    sequence = iter(prop_sequence(len(bands_), seed))
    for s in bands_:
        if random_.random() > .74:
            continue
        side = -1 if random_.random() < .5 else 1
        lane = random_.uniform(road_half + .6, road_half + 3.2) * side
        x, y, z = frame_point(frame, s, lane)
        if ground:
            z = ground(x, y)
            if z is None:
                continue
        if keep_out and keep_out(x, y):
            continue
        props.append(dict(asset=next(sequence), x=x, y=y, z=z,
                          yaw=round(random_.uniform(0, 360), 2),
                          scale=round(random_.uniform(.88, 1.12), 4)))
    return dict(poles=poles, spans=spans, drains=drains, covers=covers, props=props)

def vehicle_plan(frame, seed, kerb, court):
    """Ten distinct bodies: kerbside, a works truck and an overgrown side court."""
    random_ = rng(seed ^ 0xCA45)
    slots = [kerb, court, kerb, kerb, court, kerb, court, kerb, court, court, court,
             kerb, court]
    vehicles = []
    for index, style in enumerate(VEHICLES):
        s, lane = slots[index](index, random_)
        x, y, z = frame_point(frame, s, lane)
        wear = min(.95, style['wear'] * random_.uniform(.75, 1.25))
        ahead = frame_point(frame, s + .6, lane)
        behind = frame_point(frame, s - .6, lane)
        heading = math.degrees(math.atan2(ahead[0] - behind[0], ahead[1] - behind[1]))
        # The authored silhouette is rescaled once here so the lofted body, its
        # greenhouse and every fitted part share one metre space.
        profile = PROFILES[style['style']]
        native_length = max(p[0] for p in profile) - min(p[0] for p in profile)
        cabin = CABINS[style['style']]
        fy = style['length'] / native_length
        fz = style['height'] / cabin[2]
        scaled_profile = [(y * fy, z * fz) for y, z in profile]
        vehicles.append(dict(id=style['id'], style=style['style'],
                             length=style['length'], width=style['width'],
                             height=style['height'], wheelbase=style['wheelbase'],
                             wheel=style['wheel'],
                             profile=scaled_profile,
                             cabin=(cabin[0] * fy, cabin[1] * fy, cabin[2] * fz, cabin[3]),
                             sill=round(min(z for _, z in scaled_profile), 4),
                             tyre_width=round(.19 + style['wheel'] * .12, 3),
                             length_scale=1.0, height_scale=1.0,
                             x=x, y=y, z=z,
                             yaw=round(heading + random_.uniform(-4.5, 4.5), 2),
                             colour=[round(c * random_.uniform(.86, 1.12), 3)
                                     for c in style['colour']],
                             wear=round(wear, 3),
                             dirt=round(min(1., wear * random_.uniform(.7, 1.3)), 3),
                             rust=round(min(.8, wear ** 1.4 * random_.uniform(.6, 1.4)), 3),
                             wheel_turn=round(random_.uniform(-12, 12), 2),
                             lights=random_.random() < .25))
    # Ten-plus visibly different bodies: never ship two identical colours.
    seen=set()
    for v in vehicles:
        while tuple(v['colour']) in seen:
            v['colour']=[round(min(1,c*1.06),3) for c in v['colour']]
        seen.add(tuple(v['colour']))
    return vehicles


def surface_roles(manifest):
    """Role -> [asset ids], sorted so assignment is reproducible."""
    roles = {}
    for asset in sorted(manifest):
        roles.setdefault(manifest[asset].get('display', 'surface'), []).append(asset)
    return roles


def assign_surfaces(count, sets, seed):
    """One set per element, cycling a shuffled order so every set is used."""
    if count <= 0 or not sets:
        return []
    order = list(range(len(sets)))
    rng(seed ^ 0x5A4FACE).shuffle(order)
    picks = []
    while len(picks) < count:
        picks.extend(order)
    picks = picks[:count]
    if count > len(sets) and picks[0] == picks[-1]:
        picks[-1] = next((i for i in order if i not in (picks[-2], picks[0])), picks[-1])
    return picks
