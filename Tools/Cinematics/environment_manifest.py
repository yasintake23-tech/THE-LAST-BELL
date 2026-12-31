"""Generate the pinned CC0 environment manifests from the Poly Haven catalogue.

Writes district_nature.json (vegetation, deadwood and rocks), district_street.json
(street furniture, utilities and abandoned objects) and surfaces.json (distinct PBR
surface sets). Every file entry carries the publisher URL, MD5 and byte size, so
prepare_assets.py can reject any substituted or truncated download. Nothing is
written unless the whole request succeeds, and no entry is invented: each id is
resolved through the public catalogue first.
"""
import concurrent.futures, hashlib, json, os, sys, urllib.error, urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent
CACHE = ROOT / '.asset-cache' / 'api'
API = 'https://api.polyhaven.com'
USER_AGENT = 'THE-LAST-BELL/0.4 environment density production'

# Distinct tree species for the approach, verges, courtyards and distant slopes.
TREES = ['fir_tree_01', 'pine_tree_01', 'island_tree_01', 'island_tree_02',
         'island_tree_03', 'jacaranda_tree', 'quiver_tree_01', 'quiver_tree_02']
# Younger specimens, ground cover and understorey variation.
GROWTH = ['fir_sapling', 'shrub_01', 'shrub_02', 'shrub_03',
          'weed_plant_02', 'fern_02', 'periwinkle_plant', 'dandelion_01',
          'nettle_plant', 'moss_01', 'grass_bermuda_01']
DEADWOOD = ['dead_quiver_trunk', 'dead_tree_trunk_02', 'bark_debris_01',
            'tree_stump_01', 'tree_stump_02', 'pine_roots',
            'root_cluster_01', 'root_cluster_02', 'single_root']
ROCKS = ['namaqualand_boulder_02', 'namaqualand_boulder_04',
         'namaqualand_boulder_06', 'boulder_01', 'rock_07', 'rock_09',
         'rock_moss_set_02', 'namaqualand_stones_01']
NATURE = TREES + GROWTH + DEADWOOD + ROCKS

# Roadside infrastructure, utilities, signage and believable abandonment.
STREET = ['modular_electricity_poles', 'modular_chainlink_fence',
          'modular_street_seating', 'modular_pipes', 'fire_hydrant',
          'metal_trash_can', 'water_manhole_cover', 'street_lamp_02',
          'WetFloorSign_01', 'gate_latch_01', 'old_tyre',
          'rusted_wheel_rim_01', 'rusted_wheel_rim_02', 'trashbag',
          'cardboard_box_01', 'plastic_crate_02', 'plastic_crate_03',
          'hand_truck', 'industrial_storage_cart', 'painted_wooden_bench',
          'planter_box_01', 'planter_box_02', 'planter_box_03',
          'barrel_03', 'metal_toolbox', 'long_life_food', 'old_tyre']

# Surface sets by architectural role: (catalogue field, quota). Quotas keep every
# listed role present; catalogue order is stable, so regeneration is reproducible.
SURFACE_ROLES = {
    'asphalt': ('categories', 4), 'road': ('categories', 3),
    'concrete': ('categories', 5), 'plaster-concrete': ('categories', 4),
    'brick': ('categories', 6), 'rock': ('categories', 5),
    'sandstone': ('categories', 3), 'cobblestone': ('categories', 4),
    'paving': ('tags', 3), 'tiles': ('categories', 3),
    'roofing': ('categories', 3), 'wood': ('categories', 7),
    'raw wood': ('categories', 3), 'metal': ('categories', 5),
    'leather': ('categories', 2), 'fabric': ('categories', 5),
    'wool': ('categories', 2), 'terrain': ('categories', 6),
    'soil': ('tags', 3), 'sand': ('categories', 2),
    'gravel': ('tags', 2), 'bark': ('categories', 4),
    'moss': ('tags', 3), 'rust': ('tags', 2), 'painted': ('tags', 3),
    'dirty': ('categories', 4), 'aerial': ('categories', 2),
}
REQUIRED_IN_TEXTURE = ('Diffuse', 'nor_gl', 'arm')


def fetch(path):
    CACHE.mkdir(parents=True, exist_ok=True)
    name = CACHE / (path.strip('/').replace('/', '_') + '.json')
    if name.is_file():
        return json.loads(name.read_text())
    request = urllib.request.Request(API + path, headers={'User-Agent': USER_AGENT})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(request, timeout=120) as response:
                payload = response.read()
            break
        except (urllib.error.URLError, TimeoutError, ConnectionError):
            if attempt == 3:
                raise
    data = json.loads(payload)
    name.write_text(payload.decode())
    return data


def entry(catalogue, asset, zone, display):
    info = catalogue[asset]
    return dict(license='CC0-1.0',
                source=f'https://polyhaven.com/a/{asset}',
                authors=info['authors'], zone=zone, display=display, files={})


def download(url):
    request = urllib.request.Request(url, headers={'User-Agent': USER_AGENT})
    with urllib.request.urlopen(request, timeout=300) as response:
        return response.read()


def spec_of(url):
    """Hash a file without buffering it, so a large buffer is pinned correctly.

    Reading with a byte cap used to hash only the first 64 MiB of a bigger
    buffer and commit that truncated checksum, which then failed verification
    against the real publisher file.
    """
    digest, size = hashlib.md5(), 0
    request = urllib.request.Request(url, headers={'User-Agent': USER_AGENT})
    with urllib.request.urlopen(request, timeout=300) as response:
        for chunk in iter(lambda: response.read(1 << 20), b''):
            digest.update(chunk)
            size += len(chunk)
    return dict(url=url, md5=digest.hexdigest(), size=size)


def includes(spec):
    """Publisher file map for the glTF's own buffers and textures.

    The catalogue nests it as gltf -> 1k -> gltf -> include; reading
    gltf -> 1k -> include yielded nothing and every buffer fell through to the
    (previously truncating) download path.
    """
    level = spec.get('gltf', {}).get('1k', {})
    return (level.get('gltf') or {}).get('include') or level.get('include') or {}


def model_manifest(assets, catalogue):
    """Resolve the exact file set each glTF needs so Blender can import it offline."""
    manifest = {}
    for asset in assets:
        spec = fetch(f'/files/{asset}')
        gltf = spec['gltf']['1k']['gltf']
        record = entry(catalogue, asset, 'nature' if asset in NATURE else 'street',
                       info_name(catalogue, asset))
        record['files'][asset + '_1k.gltf'] = {k: gltf[k] for k in ('url', 'md5', 'size')}
        # channel maps the API lists at the top level, e.g. Diffuse/nor_gl/arm
        channel = {}
        for name, value in spec.items():
            if isinstance(value, dict) and isinstance(value.get('1k'), dict):
                for ext, item in value['1k'].items():
                    if isinstance(item, dict) and 'url' in item:
                        channel[item['url'].rsplit('/', 1)[1]] = item
        document = json.loads(download(gltf['url']))
        uris = [i.get('uri') for i in document.get('images', [])]
        uris += [b.get('uri') for b in document.get('buffers', [])]
        include = includes(spec)
        for uri in filter(None, uris):
            if uri.startswith('data:'):
                continue
            name = uri.rsplit('/', 1)[-1]
            if uri in include:
                item = include[uri]
            elif name in include:
                item = include[name]
            elif name in channel:
                item = channel[name]
            else:
                url = f'https://dl.polyhaven.org/file/ph-assets/Models/gltf/1k/{asset}/{name}'
                item = spec_of(url)
            record['files'][uri] = {k: item[k] for k in ('url', 'md5', 'size')}
        record['mesh_nodes'] = len(document.get('meshes', []))
        manifest[asset] = record
    return manifest


def info_name(catalogue, asset):
    return catalogue[asset]['name']


def usable(spec):
    return all(c in spec and '1k' in spec[c] and 'jpg' in spec[c]['1k']
               for c in REQUIRED_IN_TEXTURE)


def surface_manifest(catalogue):
    existing = set(json.loads((ROOT / 'assets_v03.json').read_text()))
    chosen, used = [], set(existing)
    for role, (field, quota) in SURFACE_ROLES.items():
        pool = sorted(a for a, v in catalogue.items()
                      if role in v.get(field, []) and a not in used)
        picked = 0
        for asset in pool:
            if picked == quota:
                break
            # Collection/atlas textures ship c1..cN maps instead of a single set.
            if usable(fetch(f'/files/{asset}')):
                chosen.append((asset, role))
                used.add(asset)
                picked += 1
        if picked < quota:
            raise RuntimeError(f'Only {picked} usable CC0 sets for role {role}')
    manifest = {}
    for asset, role in chosen:
        spec = fetch(f'/files/{asset}')
        record = entry(catalogue, asset, 'surface', role)
        # Displacement is optional upstream; pin it when present so the height
        # detail survives regeneration instead of silently dropping to flat PBR.
        for channel in ('Diffuse', 'nor_gl', 'arm', 'disp'):
            jpg = (spec.get(channel) or {}).get('1k', {}).get('jpg')
            if not jpg:
                continue
            # Keep the publisher file name: a few sets ship _albedo_ instead of _diff_.
            record['files'][jpg['url'].rsplit('/', 1)[1]] = {k: jpg[k] for k in ('url', 'md5', 'size')}
        manifest[asset] = record
    return manifest


def assert_consistent(payloads):
    """A reused catalogue id must keep every file the earlier manifest pinned.

    prepare_assets merges the manifests in order, so a later record that omits a
    map would quietly stop verifying that download.
    """
    merged = {}
    for name in ('assets_v03.json', 'district.json', 'district_nature.json',
                 'district_street.json', 'surfaces.json'):
        data = payloads.get(name) or json.loads((ROOT / name).read_text())
        for asset, record in data.items():
            previous = merged.setdefault(asset, {'files': {}, 'source': record['source']})
            if previous['source'] != record['source']:
                raise RuntimeError(f'{asset} resolves to two catalogue ids')
            for relative, spec in record['files'].items():
                earlier = previous['files'].get(relative)
                # Poly Haven serves the same geometry buffer from every resolution
                # path, so a differing URL is fine as long as the bytes agree.
                if earlier and (earlier['md5'], earlier['size']) != (spec['md5'], spec['size']):
                    raise RuntimeError(f'{asset}/{relative} pinned twice with different checksums')
                previous['files'][relative] = spec


def write_manifests(payloads):
    """Stage every manifest next to its target, then swap them in together.

    A failed generation or write leaves the previously committed manifests
    untouched instead of a half-new library.
    """
    staged = {}
    try:
        for name, data in payloads.items():
            temporary = ROOT / (name + '.tmp')
            temporary.write_text(json.dumps(data, indent=1, sort_keys=True) + '\n')
            staged[name] = temporary
        for name, temporary in staged.items():
            os.replace(temporary, ROOT / name)
        staged.clear()
    finally:
        for temporary in staged.values():
            temporary.unlink(missing_ok=True)


def publisher_files(asset):
    """Every file record the catalogue publishes for one asset, keyed by name."""
    found = {}

    def walk(node):
        if isinstance(node, dict):
            url = node.get('url')
            if isinstance(url, str) and node.get('md5') and node.get('size'):
                found.setdefault(url.rsplit('/', 1)[-1], node)
            for value in node.values():
                walk(value)

    walk(fetch(f'/files/{asset}'))
    return found


def verify_pins():
    """Re-check the committed checksums against the publisher, without downloads."""
    problems = []
    for name in ('district_nature.json', 'district_street.json', 'surfaces.json'):
        data = json.loads((ROOT / name).read_text())
        for asset, record in data.items():
            published = publisher_files(asset)
            for relative, pin in record['files'].items():
                remote = published.get(relative.rsplit('/', 1)[-1])
                if remote is None:
                    # A few sets ship _diffuse_/_albedo_ where the manifest keeps
                    # the historical _diff_ name; identical bytes are fine.
                    remote = next((r for r in published.values()
                                   if (r['md5'], r['size']) == (pin['md5'], pin['size'])), None)
                if remote is None:
                    problems.append(f'{name}:{asset}/{relative} is not offered by the publisher')
                elif (remote['md5'], remote['size']) != (pin['md5'], pin['size']):
                    problems.append(f"{name}:{asset}/{relative} pins {pin['size']} bytes but the "
                                    f"publisher serves {remote['size']}")
    if problems:
        raise SystemExit('\n'.join(problems))
    print('committed pins match the publisher')


def main():
    models = fetch('/assets?t=models')
    textures = fetch('/assets?t=textures')
    unknown = [a for a in NATURE + STREET if a not in models]
    if unknown:
        raise SystemExit('Unknown model ids: ' + ', '.join(unknown))
    nature = model_manifest(TREES + GROWTH + DEADWOOD + ROCKS, models)
    street = model_manifest([a for a in dict.fromkeys(STREET)], models)
    surfaces = surface_manifest(textures)
    if len(surfaces) < 90:
        raise SystemExit(f'Only {len(surfaces)} new surface sets')
    payloads = {'district_nature.json': nature, 'district_street.json': street,
                'surfaces.json': surfaces}
    assert_consistent(payloads)
    write_manifests(payloads)
    for name, data in payloads.items():
        size = sum(f['size'] for a in data.values() for f in a['files'].values())
        print(f'{name}: {len(data)} assets, {size / 1e6:.1f} MB, '
              f'{sum(len(a["files"]) for a in data.values())} files')
    existing = len(json.loads((ROOT / 'assets_v03.json').read_text()))
    print('tree species:', len(TREES), 'new surface sets:', len(surfaces),
          'total library:', existing + len(surfaces))


if __name__ == '__main__':
    if '--check' in sys.argv:
        assert_consistent({})
        print('committed manifests consistent')
        sys.exit(0)
    if '--verify' in sys.argv:
        verify_pins()
        sys.exit(0)
    sys.exit(main())
