"""Licensed, textured vehicle meshes for the Academy approach street.

The procedural lofted bodies in `vehicle_models` were placeholders: every car was
assembled from boxes, cylinders and tubes. This module replaces them with real
authored vehicle meshes, downloaded from a pinned record and accepted only when
byte size and MD5 match. Sources outside Poly Haven are allowed here because the
owner authorised them; the integrity rule is not relaxed.

Material roles are re-authored on import from the project's CC0 PBR surface
library, so paint, glass, rubber, chrome and lamp lenses carry real albedo,
normal and roughness maps instead of flat colours, and the sills pick up a
textured road film.
"""
import hashlib
import json
import math
import shutil
import urllib.error
import urllib.parse
import urllib.request
import zipfile
from pathlib import Path

CACHE = Path(__file__).resolve().parent / '.asset-cache'

# Every record is a publisher URL plus the exact payload it must deliver. A
# substituted, truncated or re-hosted file fails verification and is discarded.
MANIFEST = {
    'vehicles_eracoon_v1': {
        'url': 'https://opengameart.org/sites/default/files/vehicle_asset_v1.zip',
        'md5': '81cd558de0f73f1ff6e166a7308677a8',
        'size': 3529075,
        'license': 'CC0 1.0',
        'author': 'eracoon (Racoon Media)',
        'page': 'https://opengameart.org/content/vehicles-assets-pt1',
    },
}

# The plan's body styles are matched to authored models rather than re-shaped,
# so proportions come from the artist and only the length is scaled to the slot.
STYLE_MODEL = {
    'coupe': 'coupe',
    'fastback': 'coupe',
    'saloon': 'normal',
    'hatch': 'hatchback',
    'hatch3': 'hatchback',
    'estate': 'station',
    'suv': 'mpv',
    'van': 'van',
    'boxvan': 'microcargo',
    'minibus': 'minibus',
    'pickup': 'pickup',
    'truck': 'pickup-small',
}

PALETTE = ('blue', 'red', 'green', 'silver', 'violet', 'orange', 'citrus')

# Imported material group -> project surface role. Anything unmatched is treated
# as dark trim so no slot can fall back to Blender's default grey.
ROLE_BY_GROUP = (
    ('carmaterial', 'paint'),
    ('paint', 'paint'),
    ('body', 'paint'),
    ('window', 'glass'),
    ('glass', 'glass'),
    ('tire', 'rubber'),
    ('wheel', 'rubber'),
    ('metal', 'chrome'),
    ('chrome', 'chrome'),
    ('light', 'lens'),
    ('lamp', 'lens'),
    ('plate', 'trim'),
)


class AssetUnavailable(RuntimeError):
    """Raised when the pinned payload cannot be fetched or verified."""


def digest(path):
    return hashlib.file_digest(path.open('rb'), 'md5').hexdigest()


def verify(path, record):
    return path.is_file() and path.stat().st_size == record['size'] and digest(path) == record['md5']


def fetch(url, target, timeout=180):
    request = urllib.request.Request(url, headers={'User-Agent': 'THE-LAST-BELL/0.3 cinematic production'})
    with urllib.request.urlopen(request, timeout=timeout) as response, target.open('wb') as out:
        shutil.copyfileobj(response, out, 1024 * 1024)


def ensure(key, cache=CACHE):
    """Extracted, checksum-verified source directory for one pinned archive."""
    record = MANIFEST[key]
    folder = cache / key
    stamp = folder / '.verified'
    if stamp.is_file() and stamp.read_text().strip() == record['md5']:
        return folder
    if urllib.parse.urlparse(record['url']).scheme != 'https':
        raise AssetUnavailable('Refusing non-HTTPS source: ' + record['url'])
    folder.mkdir(parents=True, exist_ok=True)
    archive = folder / 'source.zip'
    tmp = folder / 'source.zip.tmp'
    try:
        if not verify(archive, record):
            fetch(record['url'], tmp)
            if not verify(tmp, record):
                tmp.unlink(missing_ok=True)
                raise AssetUnavailable('Checksum mismatch for ' + record['url'])
            tmp.replace(archive)
        staging = folder / 'src.tmp'
        shutil.rmtree(staging, ignore_errors=True)
        with zipfile.ZipFile(archive) as bundle:
            for member in bundle.namelist():
                if member.startswith('/') or '..' in Path(member).parts:
                    raise AssetUnavailable('Unsafe archive member ' + member)
            bundle.extractall(staging)
        shutil.rmtree(folder / 'src', ignore_errors=True)
        staging.replace(folder / 'src')
    except (urllib.error.URLError, OSError, zipfile.BadZipFile) as error:
        raise AssetUnavailable(f'{key}: {error}') from error
    stamp.write_text(record['md5'])
    return folder


def model_path(style, spec_id, folder):
    model = STYLE_MODEL.get(style, 'normal')
    index = int(hashlib.md5(str(spec_id).encode()).hexdigest()[:6], 16)
    source = folder / 'src' / 'obj'
    if not source.is_dir():
        raise AssetUnavailable('Missing obj/ in ' + str(folder))
    for attempt in range(len(PALETTE)):
        colour = PALETTE[(index + attempt) % len(PALETTE)]
        candidate = source / f'car-{model}-{colour}.obj'
        if candidate.is_file():
            return candidate
    raise AssetUnavailable(f'No authored model for style {style} ({model})')


def role_of(group_name):
    lowered = group_name.lower()
    for token, role in ROLE_BY_GROUP:
        if token in lowered:
            return role
    return 'trim'


def _paint(ctx, spec, material):
    """Automotive paint: authored base colour, clearcoat fading with age."""
    bsdf = material.node_tree.nodes.get('Principled BSDF') if material.use_nodes else None
    if bsdf:
        bsdf.inputs['Base Color'].default_value = tuple(spec['colour']) + (1,)
        bsdf.inputs['Coat Weight'].default_value = max(.12, .58 - spec['wear'] * .46)
        bsdf.inputs['Coat Roughness'].default_value = .18 + spec['wear'] * .55
        bsdf.inputs['Roughness'].default_value = .28 + spec['wear'] * .34
    return material


def _glass(ctx, spec):
    return ctx['glass_variants'][int(abs(spec['x'] * 13 + spec['y'] * 7)) % len(ctx['glass_variants'])]


def material_for(ctx, spec, slot_name, cache):
    role = role_of(slot_name)
    key = (role, slot_name)
    if key in cache:
        return cache[key]
    if role == 'paint':
        material = _paint(ctx, spec, ctx['surface']('painted', 0, (2.2, 2.2, 2.2),
                                                   tuple(spec['colour']),
                                                   'Vehicle paint ' + spec['id']))
    elif role == 'glass':
        material = _glass(ctx, spec)
    elif role == 'rubber':
        material = ctx['surface']('dirty', 2, (3.4, 3.4, 3.4), (.30, .29, .28),
                                  'Road-worn tyre rubber ' + spec['id'])
    elif role == 'chrome':
        material = ctx['surface']('metal', int(abs(spec['x'] * 7)) % 2, (2.6, 2.6, 2.6),
                                  (.72, .73, .74), 'Chromed trim ' + spec['id'])
    elif role == 'lens':
        material = ctx['lens']
    else:
        material = ctx['trim']
    cache[key] = material
    return material


def _unwrap(bpy, obj):
    """The source meshes ship without UVs, so each body is projected once."""
    try:
        bpy.context.view_layer.objects.active = obj
        for other in bpy.context.selected_objects:
            other.select_set(False)
        obj.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.uv.smart_project(angle_limit=1.152, island_margin=.02)
        bpy.ops.object.mode_set(mode='OBJECT')
        return True
    except Exception:
        if bpy.context.object and bpy.context.object.mode != 'OBJECT':
            bpy.ops.object.mode_set(mode='OBJECT')
        return False


def _normalise(bpy, obj, spec, length_axis):
    """Scale the authored body into the planned slot, then sit it on the road.

    The scale and the recentring are baked into the mesh data so the parent
    empty can own the parked position without fighting an object offset.
    """
    bpy.context.view_layer.update()
    coords = [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]
    span = [max(c[i] for c in coords) - min(c[i] for c in coords) for i in range(3)]
    if span[length_axis] <= 1e-6:
        raise AssetUnavailable('Degenerate vehicle mesh for ' + spec['id'])
    factor = spec['length'] / span[length_axis]
    obj.scale = (factor, factor, factor)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    coords = [vertex.co for vertex in obj.data.vertices]
    centre_x = (max(c.x for c in coords) + min(c.x for c in coords)) / 2
    centre_y = (max(c.y for c in coords) + min(c.y for c in coords)) / 2
    lowest = min(c.z for c in coords)
    for vertex in obj.data.vertices:
        vertex.co.x -= centre_x
        vertex.co.y -= centre_y
        vertex.co.z -= lowest
    obj.data.update()
    obj.location = (0, 0, 0)
    obj['tlb_length'] = spec['length']
    obj['tlb_width'] = spec['width']
    obj['tlb_height'] = spec['height']


def _road_film(bpy, obj, ctx, spec):
    """Low polygons take a textured road film, exactly as the reference cars do."""
    if not obj.data.materials:
        return
    film = ctx['surface']('dirty', 0, (2.8, 2.8, 2.8), (.34, .32, .29),
                          'Road film on sills ' + spec['id'])
    obj.data.materials.append(film)
    slot = len(obj.data.materials) - 1
    floor = min(v.co.z for v in obj.data.vertices) + spec['height'] * .17
    touched = 0
    for polygon in obj.data.polygons:
        if all(obj.data.vertices[i].co.z <= floor for i in polygon.vertices):
            polygon.material_index = slot
            touched += 1
    return touched


def build(ctx, spec):
    """Import one authored vehicle and return its root empty."""
    bpy = ctx['bpy']
    folder = ensure('vehicles_eracoon_v1')
    path = model_path(spec['style'], spec['id'], folder)
    before = set(bpy.context.scene.objects)
    bpy.ops.wm.obj_import(filepath=str(path), forward_axis='NEGATIVE_Z', up_axis='Y')
    imported = [o for o in bpy.context.scene.objects if o not in before and o.type == 'MESH']
    if not imported:
        raise AssetUnavailable('Import produced no mesh for ' + spec['id'])

    for other in list(imported[1:]):
        other.select_set(True)
    bpy.context.view_layer.objects.active = imported[0]
    if len(imported) > 1:
        bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active or imported[0]
    body.name = 'Vehicle body ' + spec['id']

    coords = [body.matrix_world @ v.co for v in body.data.vertices]
    span_x = max(c.x for c in coords) - min(c.x for c in coords)
    span_y = max(c.y for c in coords) - min(c.y for c in coords)
    length_axis = 1 if span_y >= span_x else 0
    if length_axis == 0:
        body.rotation_euler.z += math.radians(90)
        bpy.context.view_layer.update()
    _normalise(bpy, body, spec, length_axis)

    if not body.data.uv_layers:
        _unwrap(bpy, body)

    cache = {}
    for index, material in enumerate(list(body.data.materials)):
        body.data.materials[index] = material_for(ctx, spec, material.name if material else 'trim', cache)
    _road_film(bpy, body, ctx, spec)

    root = ctx['empty']('Parked vehicle ' + spec['id'], (spec['x'], spec['y'], spec['z']))
    root.rotation_euler.z = math.radians(spec['yaw'])
    body.parent = root
    root['tlb_vehicle'] = spec['style']
    root['tlb_asset'] = path.name
    root['tlb_license'] = MANIFEST['vehicles_eracoon_v1']['license']
    root['tlb_source'] = MANIFEST['vehicles_eracoon_v1']['page']
    return root


def report():
    """Manifest and coverage summary for the offline checks."""
    return dict(
        sources={key: dict(url=record['url'], md5=record['md5'], size=record['size'],
                           license=record['license'], author=record['author'],
                           page=record['page']) for key, record in MANIFEST.items()},
        styles=len(STYLE_MODEL),
        models=sorted(set(STYLE_MODEL.values())),
    )


if __name__ == '__main__':
    print(json.dumps(report(), indent=2))
