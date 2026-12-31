"""Assert the environment density rules against the pinned manifests and plans.

Runs without Blender or Unity: it replays the exact deterministic plans that
build_opening.py uses, so spacing, species mixing, role coverage and surface
variety are checked as data. Geometry/material presence inside the exported shot
is checked separately by validate_realtime.py from the real export manifest.
"""
import json
import math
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
                          ('debris', DD.DEBRIS), ('rocks', DD.ROCKS)):
        absent = [a for a in assets if a not in NATURE]
        if absent:
            problems.append(f'{group} assets missing from manifest: {absent}')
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
    if len({d['asset'] for d in plan['debris']}) < 5:
        problems.append('Too little deadwood variety')
    if len(plan['rocks']) < 35:
        problems.append('Too few rocks')
    covered = {d['tree'] for d in plan['debris']}
    if len(covered) < 4:
        problems.append('Deadwood is concentrated on too few species')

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


def check_builder():
    """The plans only matter if the shot builder actually calls them."""
    problems = []
    builder = (HERE / 'build_opening.py').read_text()
    layer = (HERE / 'environment_scene.py').read_text()
    for required in ('import district_density as DD',
                     'by_role=DD.surface_roles(SURFACES)',
                     'density=environment_scene.build(',
                     "S['tlb_density']=json.dumps(",
                     "wall=surface('brick'", "surface('roofing'", "surface('plaster-concrete'"):
        if required not in builder:
            problems.append('build_opening.py is missing: ' + required)
    for role in ('rust', 'soil', 'painted', 'metal', 'concrete'):
        if "('%s'," % role not in layer:
            problems.append('environment_scene.py does not draw the %s surface role' % role)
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
                     'm.shader==foliageShader', 'imp.streamingMipmaps=true'):
        if required not in builder:
            problems.append('RealtimeOpeningBuilder.cs is missing: ' + required)
    shot = (root / 'Assets/Scripts/Cinematics/RealtimeOpeningShot.cs').read_text()
    for required in ('bool groundCover=r.bounds.size.y<1.6f',
                     'float range=groundCover?(mobile?36:55):(mobile?105:220)'):
        if required not in shot:
            problems.append('RealtimeOpeningShot.cs lacks distance vegetation policy: ' + required)
    return problems


def main():
    problems, roles = check_manifests()
    problems += check_plans()[0]
    problems += check_builder()
    problems += check_runtime()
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
          f'{len(plan["rocks"])} rocks')
    print(f'street: {len(street["poles"])} poles, {len(street["spans"])} cable spans, '
          f'{len(street["drains"])} kerb drains, {len(street["covers"])} covers, '
          f'{len(street["props"])} props of {len({p["asset"] for p in street["props"]})} kinds')
    print(f'vehicles: {len(vehicles)} bodies, styles '
          f'{sorted({v["style"] for v in vehicles})}, wear {min(v["wear"] for v in vehicles):.2f}-'
          f'{max(v["wear"] for v in vehicles):.2f}')
    print('ENVIRONMENT DENSITY PASSED')
    return 0


if __name__ == '__main__':
    sys.exit(main())
