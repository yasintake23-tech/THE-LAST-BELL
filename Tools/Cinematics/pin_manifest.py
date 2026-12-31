"""Pin CC0 Poly Haven assets into a manifest with verified file records.

Every file at the pinned 1k resolution is downloaded and checked against the
publisher MD5 and byte size before the manifest is touched, so a substituted or
truncated download can never be recorded. The manifest is rewritten atomically
(temp file + replace), so an interrupted run leaves the previous file intact.

    python pin_manifest.py --kind model --zone nature --display "Flower" \
        --manifest district_nature.json --ids flower_gazania dry_quiver_leaf
    python pin_manifest.py --kind texture --zone surface --display litter \
        --manifest surfaces.json --ids forest_leaves_03
"""
import argparse
import hashlib
import json
import os
import tempfile
import urllib.request

API = 'https://api.polyhaven.com/'
CACHE = os.environ.get('TLB_CACHE') or os.path.join(tempfile.gettempdir(), 'tlb-pin-cache')
LICENSE = 'CC0-1.0'


def fetch(url):
    request = urllib.request.Request(url, headers={'User-Agent': 'TLB-pin/1.0'})
    with urllib.request.urlopen(request, timeout=180) as response:
        return response.read()


def fetch_json(url):
    return json.loads(fetch(url))


def channel(meta, prefix):
    """Poly Haven keeps capitalised and lower-case channel keys; match either."""
    for key, value in meta.items():
        if key.lower().startswith(prefix) and isinstance(value, dict):
            return value
    raise KeyError(prefix)


def files_for(kind, asset, resolution='1k'):
    meta = fetch_json(API + 'files/' + asset)
    records = {}
    if kind == 'model':
        gltf = channel(meta, 'gltf')[resolution]['gltf']
        records[asset + '_' + resolution + '.gltf'] = gltf
        records.update(gltf.get('include', {}))
    else:
        for prefix, suffix in (('diff', 'diff'), ('nor_gl', 'nor_gl'), ('arm', 'arm')):
            spec = channel(meta, prefix)[resolution]['jpg']
            records[asset + '_' + suffix + '_' + resolution + '.jpg'] = spec
        for prefix in ('disp',):
            try:
                spec = channel(meta, prefix)[resolution]['jpg']
            except (KeyError, TypeError):
                continue
            records[asset + '_' + prefix + '_' + resolution + '.jpg'] = spec
    return records


def verify(asset, name, spec):
    folder = os.path.join(CACHE, asset)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, name.replace('/', '__'))
    if os.path.exists(path) and os.path.getsize(path) == spec['size']:
        with open(path, 'rb') as handle:
            digest = hashlib.md5(handle.read()).hexdigest()
        if digest == spec['md5']:
            return path
    data = fetch(spec['url'])
    if len(data) != spec['size']:
        raise RuntimeError(f'{asset}/{name}: got {len(data)} bytes, pinned {spec["size"]}')
    digest = hashlib.md5(data).hexdigest()
    if digest != spec['md5']:
        raise RuntimeError(f'{asset}/{name}: md5 {digest} does not match {spec["md5"]}')
    with open(path, 'wb') as handle:
        handle.write(data)
    return path


def mesh_nodes(gltf_path):
    with open(gltf_path, 'rb') as handle:
        data = json.loads(handle.read())
    return sum(1 for node in data.get('nodes', []) if 'mesh' in node)


def build(kind, zone, display, asset):
    info = fetch_json(API + 'info/' + asset)
    if info.get('authors') is None:
        raise RuntimeError(asset + ' has no author record')
    files = {}
    gltf_path = None
    for name, spec in sorted(files_for(kind, asset).items()):
        path = verify(asset, name, spec)
        files[name] = {'url': spec['url'], 'md5': spec['md5'], 'size': spec['size']}
        if name.endswith('.gltf'):
            gltf_path = path
    record = {
        'authors': info['authors'],
        'display': info.get('name', asset) if kind == 'model' else display,
        'files': files,
        'license': LICENSE,
        'source': 'https://polyhaven.com/a/' + asset,
        'zone': zone,
    }
    if kind == 'model':
        record['mesh_nodes'] = mesh_nodes(gltf_path)
    return record


def write_atomic(path, payload):
    folder = os.path.dirname(os.path.abspath(path))
    handle, temp = tempfile.mkstemp(dir=folder, prefix='.pin-', suffix='.json')
    try:
        with os.fdopen(handle, 'w') as stream:
            json.dump(payload, stream, indent=1, sort_keys=True)
            stream.write('\n')
            stream.flush()
            os.fsync(stream.fileno())
        os.replace(temp, path)
    except BaseException:
        if os.path.exists(temp):
            os.remove(temp)
        raise


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--manifest', required=True)
    parser.add_argument('--kind', choices=('model', 'texture'), required=True)
    parser.add_argument('--zone', required=True)
    parser.add_argument('--display', required=True)
    parser.add_argument('--ids', nargs='+', required=True)
    args = parser.parse_args()

    manifest = json.load(open(args.manifest))
    added = {}
    for asset in args.ids:
        record = build(args.kind, args.zone, args.display, asset)
        added[asset] = record
        print(f'verified {asset}: {len(record["files"])} files, '
              f'{sum(f["size"] for f in record["files"].values())} bytes')
    manifest.update(added)
    write_atomic(args.manifest, manifest)
    print(f'{args.manifest}: {len(manifest)} entries')


if __name__ == '__main__':
    main()
