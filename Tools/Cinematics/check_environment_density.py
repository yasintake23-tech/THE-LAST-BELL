"""Assert the environment density rules against the pinned manifests and plans.

Runs without Blender or Unity: it replays the exact deterministic plans that
build_opening.py uses, so spacing, species mixing, role coverage and surface
variety are checked as data. Geometry/material presence inside the exported shot
is checked separately by validate_realtime.py from the real export manifest.
"""
import json
import math
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import district_density as DD  # noqa: E402

NATURE = json.loads((HERE / 'district_nature.json').read_text())
STREET = json.loads((HERE / 'district_street.json').read_text())
SURFACES = json.loads((HERE / 'surfaces.json').read_text())
TRUNCATED_READ = 64 << 20


def check_manifests():
    problems = []
    for name, manifest in (('nature', NATURE), ('street', STREET), ('surfaces', SURFACES)):
        for asset, record in manifest.items():
            if record.get('license') != 'CC0-1.0':
                problems.append(f'{name}:{asset} is not CC0')
            if not record.get('authors') or not record.get('source', '').startswith('https://polyhaven.com/a/'):
                problems.append(f'{name}:{asset} lacks author or source')
            files = record.get('files')
            if not isinstance(files, dict) or not files:
                # One pinned file record per download; a bare name list could not
                # carry the checksum prepare_assets needs to reject a bad file.
                problems.append(f'{name}:{asset} has no pinned file map')
                continue
            for relative, spec in files.items():
                if not (spec.get('url', '').startswith('https://dl.polyhaven.org/')
                        and spec.get('md5') and spec.get('size', 0) > 0):
                    problems.append(f'{name}:{asset}/{relative} has an unverified file entry')
                elif spec['size'] == TRUNCATED_READ:
                    # Signature of the old byte-capped download: a buffer larger
                    # than the cap was hashed only up to the cap and the wrong
                    # checksum was committed, failing on the real file.
                    problems.append(f'{name}:{asset}/{relative} pins exactly {TRUNCATED_READ} bytes')
            if name == 'surfaces':
                for channel in (('diff', 'albedo'), ('nor_gl',), ('arm',)):
                    if not any(f'{asset}_{c}_1k.jpg' in files for c in channel):
                        problems.append(f'surfaces:{asset} lacks the {channel[0]} map')
    if len(SURFACES) < 100:
        problems.append(f'Surface library has {len(SURFACES)} sets, need 100')
    roles = DD.surface_roles(SURFACES)
    for role in ('asphalt', 'road', 'concrete', 'plaster-concrete', 'brick', 'rock',
                 'roofing', 'wood', 'metal', 'leather', 'fabric', 'soil',
                 'terrain', 'bark', 'rust', 'moss', 'dirty', 'paving'):
        if role not in roles:
            problems.append('Missing surface role ' + role)
    if len(roles) < 20:
        problems.append(f'Only {len(roles)} surface roles')
    species = {record['id'] for record in DD.TREES}
    missing = species - set(NATURE) - DD.REUSED
    if missing:
        problems.append('Tree species absent from the pinned nature manifest: ' + ', '.join(sorted(missing)))
    if len(species) < 6:
        problems.append(f'Only {len(species)} tree species')
    for group, assets in (('understorey', [e['id'] for e in DD.UNDERSTOREY]),
                          ('debris', DD.DEBRIS), ('rocks', DD.ROCKS),
                          ('leaves', DD.LEAVES)):
        absent = [a for a in assets if a not in NATURE]
        if absent:
            problems.append(f'{group} assets missing from manifest: {absent}')
    if len(DD.WILDFLOWERS) < 5:
        problems.append(f'Only {len(DD.WILDFLOWERS)} wildflower species')
    if 'litter' not in roles:
        problems.append('No leaf-litter surface role in the library')
    for style in {v['style'] for v in DD.VEHICLES}:
        if style not in DD.PROFILES or style not in DD.CABINS:
            problems.append('No hull profile for vehicle style ' + style)
    for asset in set(DD.ROADSIDE):
        if asset not in STREET:
            problems.append('Street prop without a pinned model: ' + asset)
    return problems, roles


def straight_frame(s):
    return (0.0, -s, 18.0 - 17.7 * math.sin(min(s, 255.0) / 255.0 * math.pi / 2)), (1.0, 0.0, 0.0)


def flat_ground(x, y):
    return 18.0 - 17.7 * math.sin(min(-y, 255.0) / 255.0 * math.pi / 2)


def check_plans():
    problems = []
    plan = DD.vegetation_plan(straight_frame, -35.0, 300.0, 5.9, 103, flat_ground)
    trees = plan['trees']
    if len(trees) < 120:
        problems.append(f'Only {len(trees)} trees placed')
    used = {tree['asset'] for tree in trees}
    if len(used) < 6:
        problems.append(f'Only {len(used)} tree species placed')
    # Neighbouring trunks must not repeat a model; check the nearest neighbour.
    positions = sorted(((t['s'], t['lateral'], t['asset']) for t in trees))
    repeats = 0
    for index, (s, lateral, asset) in enumerate(positions):
        best, best_asset = 99.0, None
        for other_s, other_lateral, other in positions:
            distance = math.hypot(s - other_s, lateral - other_lateral)
            if other is asset and 0.01 < distance < best:
                best, best_asset = distance, other
        if best < 7.0:
            repeats += 1
    if repeats > len(trees) * .12:
        problems.append(f'{repeats} trees sit within 7 m of the same species')
    heights = [t['height'] for t in trees]
    if max(heights) / max(.0001, min(heights)) < 1.8:
        problems.append('Tree height variation is too uniform')
    if min(heights) < 3.5 or max(heights) > 21:
        problems.append(f'Tree heights leave a believable range: {min(heights)}-{max(heights)}')
    yaws = [t['yaw'] for t in trees]
    if len({round(y / 15) for y in yaws}) < 18:
        problems.append('Tree rotation is not distributed')
    for tree in trees:
        if abs(tree['lateral']) < 5.9 + 2.4:
            problems.append(f"Tree inside the road corridor at station {tree['s']:.1f}")
            break
    lods = {tree['lod'] for tree in trees}
    if lods != {'near', 'mid', 'far'}:
        problems.append(f'Missing vegetation LOD band: {sorted(lods)}')
    if len({e['id'] for e in DD.UNDERSTOREY} & {u['asset'] for u in plan['understorey']}) < 6:
        problems.append('Understorey uses fewer than six specimen types')
    if len(plan['understorey']) < 150:
        problems.append(f"Only {len(plan['understorey'])} understorey clumps")
    if any(u['height'] > 3.2 for u in plan['understorey']):
        problems.append('Understorey contains overgrown specimens')
    if len(plan['grass']) < 300:
        problems.append(f"Only {len(plan['grass'])} grass tufts on the verge")
    if any(not .12 <= tuft['height'] <= .40 for tuft in plan['grass']):
        problems.append('Grass tufts leave a believable height range')
    if len({round(tuft['yaw'] / 12) for tuft in plan['grass']}) < 20:
        problems.append('Grass tufts share too few rotations')
    if {tuft['asset'] for tuft in plan['grass']} - set(DD.GRASS):
        problems.append('Grass tufts use an unpinned model')
    if len({d['asset'] for d in plan['debris']}) < 5:
        problems.append('Too little deadwood variety')
    if len(plan['rocks']) < 35:
        problems.append('Too few rocks')
    covered = {d['tree'] for d in plan['debris']}
    if len(covered) < 4:
        problems.append('Deadwood is concentrated on too few species')

    planted = {u['asset'] for u in plan['understorey']}
    flowers = {entry['id'] for entry in DD.WILDFLOWERS} & planted
    if len(flowers) < 5:
        problems.append(f'Wildflowers in the verge: {sorted(flowers)}')
    if len(plan['litter']) < 60:
        problems.append(f"Only {len(plan['litter'])} leaf litter carpets")
    if len(plan['leaves']) < 180:
        problems.append(f"Only {len(plan['leaves'])} scattered fallen leaves")
    if {leaf['asset'] for leaf in plan['leaves']} - set(DD.LEAVES):
        problems.append('Scattered leaves use an unpinned model')
    if any(not 1.9 <= patch['size'] <= 5.8 for patch in plan['litter']):
        problems.append('Leaf litter carpets leave a believable size range')
    if len({round(patch['yaw'] / 12) for patch in plan['litter']}) < 12:
        problems.append('Leaf litter carpets are not rotated independently')
    if any(not .72 <= leaf['scale'] <= 1.45 for leaf in plan['leaves']):
        problems.append('Scattered leaf scale leaves a believable range')
    if len({round(leaf['yaw'] / 10) for leaf in plan['leaves']}) < 25:
        problems.append('Scattered leaves share too few rotations')
    if len(plan['moss']) < 45:
        problems.append(f"Only {len(plan['moss'])} moss patches")
    if any(not .85 <= patch['size'] <= 3.2 for patch in plan['moss']):
        problems.append('Moss patches leave a believable size range')
    if len({round(patch['yaw'] / 12) for patch in plan['moss']}) < 10:
        problems.append('Moss patches are not rotated independently')
    # Quantized tints keep the builder to one material per tint step instead of
    # one material per patch.
    litter_materials = {(i % 5, round(p['tint'], 3)) for i, p in enumerate(plan['litter'])}
    if len(litter_materials) > 30:
        problems.append(f"Litter carpets mint {len(litter_materials)} materials")
    moss_materials = {(i % 3, round(p['tint'], 3)) for i, p in enumerate(plan['moss'])}
    if len(moss_materials) > 18:
        problems.append(f"Moss patches mint {len(moss_materials)} materials")

    street = DD.street_plan(straight_frame, -35.0, 300.0, 5.9, 103, flat_ground)
    if len(street['poles']) < 10:
        problems.append(f"Only {len(street['poles'])} utility poles")
    if not street['spans'] or any(span['a'] is span['b'] for span in street['spans']):
        problems.append('Overhead cable spans are not paired')
    if len(street['drains']) < 30 or len(street['covers']) < 10:
        problems.append('Drainage or access covers are too sparse')
    if len({p['asset'] for p in street['props']}) < 14:
        problems.append('Roadside clutter uses too few distinct props')
    if len(street['props']) < 40:
        problems.append(f"Only {len(street['props'])} roadside props")
    # Props must not march down the street in a repeating catalogue order.
    placed = [prop['asset'] for prop in street['props']]
    window = DD.PROP_COOLDOWN
    for index in range(len(placed) - window):
        if len(set(placed[index:index + window])) < window:
            problems.append(f'Roadside props repeat within {window} placements '
                            f'at index {index}')
            break
    counts = {}
    for asset in placed:
        counts[asset] = counts.get(asset, 0) + 1
    if max(counts.values()) > max(2, len(placed) * .18):
        problems.append('One prop type dominates the roadside: '
                        + max(counts, key=counts.get))
    for asset in counts:
        spots = [(p['x'], p['y']) for p in street['props'] if p['asset'] == asset]
        for i, a in enumerate(spots):
            for b in spots[i + 1:]:
                if math.hypot(a[0] - b[0], a[1] - b[1]) < 20.0:
                    problems.append(f'{asset} repeats within 20 m of itself')
                    break
            else:
                continue
            break
    legacy = [DD.ROADSIDE[i % len(DD.ROADSIDE)] for i in range(len(placed))]
    if placed == legacy:
        problems.append('Roadside props still follow the fixed catalogue cycle')
    if placed != [prop['asset'] for prop in
                  DD.street_plan(straight_frame, -35.0, 300.0, 5.9, 103,
                                 flat_ground)['props']]:
        problems.append('Roadside prop sequence is not reproducible for one seed')

    kerb = lambda index, random_: (12.0 + index * 26.0, 6.6)
    court = lambda index, random_: (150.0 + index * 7.0, 16.5)
    vehicles = DD.vehicle_plan(straight_frame, 103, kerb, court)
    if len(vehicles) < 10 or len({v['id'] for v in vehicles}) != len(vehicles):
        problems.append('Vehicle set is not ten or more distinct models')
    if len({v['style'] for v in vehicles}) < 10:
        problems.append(f"Vehicle bodies lack silhouette variety: "
                        f"{len({v['style'] for v in vehicles})} styles")
    wear = [v['wear'] for v in vehicles]
    if max(wear) < .6 or max(wear) - min(wear) < .35:
        problems.append(f'Vehicle ages do not span cared-for to neglected: {min(wear)}-{max(wear)}')
    if len({tuple(v['colour']) for v in vehicles}) != len(vehicles):
        problems.append('Vehicle colours repeat')

    roles = DD.surface_roles(SURFACES)
    picks = DD.assign_surfaces(len(SURFACES) + 7, roles['plaster-concrete'], 103)
    if set(picks) != set(range(len(roles['plaster-concrete']))):
        problems.append('Surface assignment does not use every set')
    for count in (1, 3, len(SURFACES)):
        picks = DD.assign_surfaces(count, list(range(len(SURFACES))), 103)
        adjacent = sum(1 for a, b in zip(picks, picks[1:]) if a == b)
        if adjacent:
            problems.append('Surface assignment repeats a neighbouring set')
    return problems, plan, street, vehicles


def check_litter_geometry():
    """Ground cover must be draped, upward-facing and inside its footprint."""
    problems = []
    plan = DD.vegetation_plan(straight_frame, -35.0, 300.0, 5.9, 103, flat_ground)
    for group, expected in (('litter', plan['litter'][:24]), ('moss', plan['moss'][:24])):
        if not expected:
            return [f'No {group} ground cover to inspect']
        for patch in expected:
            verts, faces, uvs = DD.litter_mesh(patch, flat_ground)
            if len(uvs) != len(verts):
                problems.append(f'{group} cover has no per-vertex UVs')
                break
            span = max(u for u, _ in uvs)
            if abs(span - max(1., patch['size'] / 1.1)) > 1e-6:
                problems.append(f'{group} cover UV span does not match its size')
                break
            if len(verts) != 16 or len(faces) != 9:
                problems.append(f'{group} cover is not a 3x3 draped grid')
                break
            for x, y, z in verts:
                if max(abs(x - patch['x']), abs(y - patch['y'])) > patch['size'] / 2 + 1e-6:
                    problems.append(f'{group} cover spills past its planned footprint')
                    break
                if z - flat_ground(x, y) < .004:
                    problems.append(f'{group} cover sinks into the terrain')
                    break
            for a, b, c, _ in faces:
                (ax, ay, az), (bx, by, bz), (cx, cy, cz) = verts[a], verts[b], verts[c]
                if (bx - ax) * (cy - ay) - (by - ay) * (cx - ax) <= 0:
                    problems.append(f'{group} cover faces downward')
                    break
    return problems


def layer_source():
    """The environment layer is two files; every scan must read the same pair."""
    return ((HERE / 'environment_scene.py').read_text()
            + (HERE / 'vehicle_models.py').read_text())


def drawn_roles(builder, layer):
    """Roles that actually reach the shot, by role lookup or by a direct pinned scan."""
    by_asset = {asset: role for role, assets in DD.surface_roles(SURFACES).items()
                for asset in assets}
    sources = {}
    for role in re.findall(r"(?:ctx\[['\"]surface['\"]\]|\bsurface)\(\s*'([a-z\- ]+)'",
                           builder + layer):
        sources.setdefault(role, set()).add('role lookup')
    for asset in re.findall(r"(?:poly_scan|texture_set)\([^,]+,\s*'([A-Za-z0-9_]+)'",
                            builder + layer):
        if asset in by_asset:
            sources.setdefault(by_asset[asset], set()).add(asset)
    return sources


def check_builder():
    """The plans only matter if the shot builder actually calls them."""
    problems = []
    builder = (HERE / 'build_opening.py').read_text()
    # Scan both files, otherwise a role drawn only by a vehicle looks undrawn.
    layer = layer_source()
    for required in ('import district_density as DD',
                     'by_role=DD.surface_roles(SURFACES)',
                     'density=environment_scene.build(',
                     "S['tlb_density']=json.dumps(",
                     "wall=surface('brick'", "surface('roofing'", "surface('plaster-concrete'"):
        if required not in builder:
            problems.append('build_opening.py is missing: ' + required)
    for role in ('rust', 'soil', 'painted', 'metal', 'concrete', 'litter', 'moss'):
        if "('%s'," % role not in layer:
            problems.append('environment_scene.py does not draw the %s surface role' % role)
    drawn = set(re.findall(r"(?:ctx\[['\"]surface['\"]\]|\bsurface)\(\s*'([a-z\- ]+)'",
                           builder + layer))
    known = set(DD.surface_roles(SURFACES))
    unknown = drawn - known
    if unknown:
        problems.append(f'Drawn surface roles are not in the pinned library: {sorted(unknown)}')
    reached = drawn_roles(builder, layer)
    if len(reached) < 11:
        problems.append(f'Only {len(reached)} surface roles reach the shot: {sorted(reached)}')
    for role in reached:
        if role not in known:
            problems.append(f'Role {role} is drawn but not pinned')
    for glazing in ('Laminated car glazing', 'Factory tinted glazing', 'Sun hazed glazing'):
        if glazing not in layer:
            problems.append('Vehicle glazing family is missing: ' + glazing)
    for module, required in (('environment_scene.py', 'import vehicle_models as VM'),
                             ('environment_scene.py', 'VM.build(vehicle_ctx, spec)'),
                             ('vehicle_models.py', 'def body_geometry('),
                             ('vehicle_models.py', 'def cabin_geometry('),
                             ('vehicle_models.py', 'arch_lift(')):
        if required not in (HERE / module).read_text():
            problems.append(f'{module} is missing: ' + required)
    for call in ("plant(item, 'grass', 'grass')", "density['grass'].append("):
        if call not in layer:
            problems.append('environment_scene.py is missing: ' + call)
    for detail in ('Leaf litter carpet', 'Fallen leaf ', 'Moss patch '):
        if detail not in layer:
            problems.append('environment_scene.py does not place ' + detail.strip())
    for removed in ('Roadside broadleaf left', 'Valley broadleaf right',
                    'Scanned moss rock roadside'):
        if removed in builder:
            problems.append('Duplicated prototype row still present: ' + removed)
    for key in ('load_mesh', 'street_z', 'occupied', 'surface', 'frame', 'tangent'):
        if "ctx['%s']" % key not in layer:
            problems.append('environment_scene.py does not consume ctx[%r]' % key)
    return problems


def check_runtime():
    """Density only reads as natural if the leaves move and the cost stays bounded."""
    problems = []
    root = HERE.parents[1]
    shader = (root / 'Assets/OpeningCourtyardFoliage.shader').read_text()
    for required in ('vertex:vert', '#pragma multi_compile_instancing',
                     '_WindStrength', '_WindSpeed', '_WindGround', '_WindHeight',
                     'unity_WorldToObject'):
        if required not in shader:
            problems.append('Foliage shader is missing wind/instancing support: ' + required)
    builder = (root / 'Assets/Editor/RealtimeOpeningBuilder.cs').read_text()
    for required in ('m.SetFloat("_WindStrength"', 'm.SetFloat("_WindSpeed"',
                     'Shader foliageShader=Shader.Find("TheLastBell/Opening Courtyard Foliage")',
                     'm.shader==foliageShader', 'imp.streamingMipmaps=!sky'):
        if required not in builder:
            problems.append('RealtimeOpeningBuilder.cs is missing: ' + required)
    shot = (root / 'Assets/Scripts/Cinematics/RealtimeOpeningShot.cs').read_text()
    for required in ('bool groundCover=r.bounds.size.y<1.6f',
                     'float range=groundCover?(mobile?36:55):(mobile?105:220)'):
        if required not in shot:
            problems.append('RealtimeOpeningShot.cs lacks distance vegetation policy: ' + required)
    return problems


def check_timing():
    """Ground cover is static geometry: it must not touch the authored timeline."""
    problems = []
    for name in ('district_density.py', 'environment_scene.py'):
        text = (HERE / name).read_text()
        for banned in ('frame_set', 'keyframe_insert', 'marker(', 'pose_keys'):
            if banned in text:
                problems.append(f'{name} touches shot timing via {banned}')
    builder = (HERE / 'build_opening.py').read_text()
    for marker in ("'GATE_STOP',28.5", "'HANDOFF',30"):
        if marker not in builder:
            problems.append('Drive shot marker changed: ' + marker)
    if '1081' not in builder:
        problems.append('Room shot no longer authored at 36 s / 30 fps')
    return problems


def check_wind():
    """Wind is only natural if every plant carries its own phase and the envelope
    matches the plant's own span instead of one shared tree-sized number."""
    problems = []
    plan, _, _ = check_plans()[1:]
    for group, low, high in (('trees', .3, 1.2), ('understorey', .3, 1.3), ('grass', .3, 1.3)):
        items = plan[group]
        if not items:
            problems.append(f'{group} has no wind-animated instances')
            continue
        phases = []
        for item in items:
            wind = item.get('wind')
            if not isinstance(wind, dict) or set(wind) < {'phase', 'amplitude', 'frequency'}:
                problems.append(f'{group} instance lacks authored wind data')
                break
            if not 0 <= wind['phase'] < 2 * math.pi:
                problems.append(f'{group} wind phase outside one cycle: {wind["phase"]}')
            if not low <= wind['amplitude'] <= high:
                problems.append(f'{group} wind amplitude out of range: {wind["amplitude"]}')
            if not .25 <= wind['frequency'] <= 2.2:
                problems.append(f'{group} wind frequency out of range: {wind["frequency"]}')
            phases.append(wind['phase'])
        else:
            bins = [0] * 12
            for phase in phases:
                bins[int(phase / (2 * math.pi) * 12) % 12] += 1
            if sum(1 for b in bins if b) < 10:
                problems.append(f'{group} wind phases cluster into {bins}')
            if len({round(p, 3) for p in phases}) < len(phases) * .9:
                problems.append(f'{group} wind phases are not individually varied')
            # Neighbours within 1.5 m must not breathe in lockstep.
            for i, a in enumerate(items):
                for b in items[i + 1:i + 6]:
                    if math.hypot(a['x'] - b['x'], a['y'] - b['y']) < 1.5:
                        if abs(a['wind']['phase'] - b['wind']['phase']) < .02:
                            problems.append(f'{group} neighbours share a wind phase')
                            break
    root = HERE.parents[1]
    builder = (root / 'Assets/Editor/RealtimeOpeningBuilder.cs').read_text()
    for required in ('private static int PlantClass(string label)',
                     'RigidTokens', 'GroundTokens', 'ShrubTokens', 'CanopyTokens',
                     'int plant=PlantClass(s.label)',
                     'float span=plant==1?.55f:plant==2?1.7f:11f'):
        if required not in builder:
            problems.append('RealtimeOpeningBuilder.cs lacks the plant-scaled wind envelope: ' + required)
    if 'has no wind-animated vegetation' not in builder:
        problems.append('Drive shot does not fail the build when no plant reaches the wind shader')
    shader = (root / 'Assets/OpeningCourtyardFoliage.shader').read_text()
    if '(v.vertex.y - _WindGround)' not in shader:
        problems.append('Foliage wind weight is not measured from the plant base')
    if '(world.y - _WindGround)' in shader:
        problems.append('Foliage wind weight still uses absolute world height')
    return problems


def main():
    problems, roles = check_manifests()
    problems += check_plans()[0]
    problems += check_builder()
    problems += check_litter_geometry()
    problems += check_timing()
    problems += check_runtime()
    problems += check_wind()
    if problems:
        print('ENVIRONMENT DENSITY FAILED')
        for problem in problems:
            print(' -', problem)
        return 1
    plan, street, vehicles = check_plans()[1:]
    print(f'surfaces: {len(SURFACES)} CC0 sets across {len(roles)} roles '
          f'({", ".join(f"{k}={len(v)}" for k, v in sorted(roles.items()))})')
    print(f'vegetation: {len(plan["trees"])} trees of {len({t["asset"] for t in plan["trees"]})} species, '
          f'{len(plan["understorey"])} understorey clumps, {len(plan["debris"])} deadwood, '
          f'{len(plan["rocks"])} rocks, '
          f'{len(plan["litter"])} litter carpets, {len(plan["moss"])} moss patches, '
          f'{len(plan["leaves"])} fallen leaves')
    flowers = sorted({u['asset'] for u in plan['understorey']} & {e['id'] for e in DD.WILDFLOWERS})
    print(f'wildflowers: {flowers}')
    print(f'street: {len(street["poles"])} poles, {len(street["spans"])} cable spans, '
          f'{len(street["drains"])} kerb drains, {len(street["covers"])} covers, '
          f'{len(street["props"])} props of {len({p["asset"] for p in street["props"]})} kinds')
    layer = layer_source()
    builder = (HERE / 'build_opening.py').read_text()
    reached = drawn_roles(builder, layer)
    print('surface roles reaching the shot: '
          + ', '.join(f'{role}({len(assets)})' for role, assets in sorted(reached.items())))
    print('library roles not drawn by this layer: '
          + ', '.join(sorted(set(roles) - set(reached))))
    print(f'vehicles: {len(vehicles)} bodies, styles '
          f'{sorted({v["style"] for v in vehicles})}, wear {min(v["wear"] for v in vehicles):.2f}-'
          f'{max(v["wear"] for v in vehicles):.2f} '
          '(project-authored primitive bodies, not licensed car models)')
    print('ENVIRONMENT DENSITY PASSED')
    return 0


if __name__ == '__main__':
    sys.exit(main())
