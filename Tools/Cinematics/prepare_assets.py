"""Hydrate pinned production models, HDRIs, surfaces and vehicles outside Unity Assets.

Sources are no longer restricted to Poly Haven: the owner authorised other
publishers, so an explicit HTTPS host allowlist is used instead. The integrity
rule is unchanged - every file is accepted only when its byte size and MD5 match
the pinned record, so a substituted or truncated download can never reach the
cinematic cache. Records are written atomically and extraction is staged.
"""
import time, urllib.error, hashlib, json, concurrent.futures, urllib.request, urllib.parse
from pathlib import Path

ROOT = Path(__file__).resolve().parent
CACHE = ROOT / '.asset-cache'
PINNED = ('assets_v03.json', 'district.json', 'district_nature.json',
          'district_street.json', 'surfaces.json')
# Publisher hosts the owner authorised. Only HTTPS is accepted.
ALLOWED_HOSTS = (
    'dl.polyhaven.org',
    'opengameart.org',
    'www.opengameart.org',
    'raw.githubusercontent.com',
    'github.com',
    'codeload.github.com',
)
# Production downloads are HTTPS only; the offline integrity test widens this to
# reach its loopback fixture server and restores it immediately afterwards.
ALLOWED_SCHEMES = ('https',)
# Fields that describe the payload itself. Descriptive fields may differ between a
# general and a specific manifest; these may not, because the two files would then
# be different models sharing one cache key.
STRUCTURAL = ('mesh_nodes', 'bytes')


def load_manifest():
    """Merge the pinned records, rejecting malformed or duplicated entries.

    A silent ``dict.update`` would let one manifest shadow another, and a record
    without URL, MD5 or size can never be verified, so both are hard errors.

    Precedence for a key that appears in several manifests: the first manifest in
    ``PINNED`` order owns the descriptive fields, later ones may only add files.
    That order runs general to specific, and the fields are not interchangeable -
    ``display`` is a role ("floor", "counter") in ``district.json`` but a proper
    name ("Flower Empodium") in ``district_nature.json``. Overwriting it with the
    later name would shatter role grouping in the density pass, so the first
    record keeps its value and ``audit_manifests`` reports the disagreement
    instead of hiding it. Payload identity (MD5 + size) is still a hard error.
    """
    manifest = {}
    for name in PINNED:
        path = ROOT / name
        if not path.is_file():
            continue
        for key, record in json.loads(path.read_text()).items():
            files = record.get('files')
            assert isinstance(files, dict) and files, f'{name}:{key} has no pinned files'
            for relative, spec in files.items():
                where = f'{name}:{key}:{relative}'
                assert spec.get('url', '').startswith('https://'), where + ' missing HTTPS URL'
                assert len(spec.get('md5', '')) == 32, where + ' missing MD5'
                assert isinstance(spec.get('size'), int) and spec['size'] > 0, where + ' missing byte size'
            prior = manifest.get(key)
            if prior is None:
                manifest[key] = record
                continue
            # Nature and street manifests re-pin some district assets, sometimes
            # pointing at another texture-resolution folder. The payload itself
            # must be identical, otherwise one source would silently drop out of
            # hydration; the first record keeps its URL.
            for relative, spec in record['files'].items():
                old = prior['files'].get(relative)
                if old is None:
                    prior['files'][relative] = spec
                    continue
                assert (old['md5'], old['size']) == (spec['md5'], spec['size']), \
                    f'Conflicting payload for {key}:{relative} ({name})'
            for field, value in record.items():
                if field == 'files':
                    continue
                if field in STRUCTURAL and prior.get(field) not in (None, value):
                    raise AssertionError(
                        f'{key}:{field} disagrees between manifests ({prior[field]} vs {value}); '
                        'a different mesh count means a different model, not a re-pin')
                prior.setdefault(field, value)
    return manifest


def audit_manifests():
    """Report cross-manifest duplicates and field disagreements without fetching."""
    owner, duplicates, conflicts = {}, {}, {}
    for name in PINNED:
        path = ROOT / name
        if not path.is_file():
            continue
        for key, record in json.loads(path.read_text()).items():
            if key in owner:
                duplicates.setdefault(key, [owner[key]]).append(name)
                for field, value in record.items():
                    if field == 'files':
                        continue
                    kept = next(
                        (r[field] for r in (json.loads((ROOT / owner[key]).read_text()).get(key, {}),)
                         if field in r), None)
                    if kept != value:
                        conflicts.setdefault(key, {})[field] = (owner[key], name)
            else:
                owner[key] = name
    print(f'{len(owner)} unique assets from {len(PINNED)} pinned manifests')
    for key, names in sorted(duplicates.items()):
        detail = ', '.join(f'{f}: {a}->{b}' for f, (a, b) in sorted(conflicts.get(key, {}).items()))
        print(f'  re-pinned {key}: {names[0]} -> {", ".join(names[1:])}' + (f' [{detail}]' if detail else ''))
    print(f'{len(duplicates)} re-pinned assets, {len(conflicts)} with differing descriptive fields')
    return 0


def verify_file(path, spec):
    """True only for the exact pinned payload: same length and same MD5."""
    if not path.is_file() or path.stat().st_size != spec['size']:
        return False
    with path.open('rb') as handle:
        return hashlib.file_digest(handle, 'md5').hexdigest() == spec['md5']


def fetch_to(url, tmp):
    request = urllib.request.Request(
        url, headers={'User-Agent': 'THE-LAST-BELL/0.3 cinematic production'})
    with urllib.request.urlopen(request, timeout=180) as response, tmp.open('wb') as out:
        while chunk := response.read(1024 * 1024):
            out.write(chunk)


def download(job, cache=CACHE):
    name, relative, spec = job
    path = cache / name / relative
    assert path.resolve().is_relative_to(cache.resolve()), relative
    parsed = urllib.parse.urlparse(spec['url'])
    assert parsed.scheme in ALLOWED_SCHEMES, spec['url']
    assert parsed.netloc in ALLOWED_HOSTS, spec['url']
    if verify_file(path, spec):
        return
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_suffix(path.suffix + '.tmp')
    fetch_to(spec['url'], tmp)
    if not verify_file(tmp, spec):
        tmp.unlink(missing_ok=True)
        raise RuntimeError('Publisher checksum mismatch: ' + relative)
    tmp.replace(path)
    print(f'{name}/{relative}: verified {spec["size"]} bytes', flush=True)


def retry(job):
    for attempt in range(4):
        try:
            return download(job)
        except (urllib.error.URLError, TimeoutError, ConnectionError):
            if attempt == 3:
                raise
            time.sleep(2 ** attempt)


def jobs(manifest):
    out = []
    for name, asset in manifest.items():
        files = asset['files']
        assert isinstance(files, dict), 'Unpinned file list for ' + name
        out.extend((name, path, spec) for path, spec in files.items())
    return out


def vehicle_archives():
    """Pinned vehicle payloads are verified and extracted by their own module."""
    import vehicle_assets
    for key in vehicle_assets.MANIFEST:
        vehicle_assets.ensure(key)
        print('vehicles/' + key + ': verified and extracted', flush=True)


def main(argv=None):
    import sys
    if '--audit' in (sys.argv[1:] if argv is None else argv):
        return audit_manifests()
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        list(pool.map(retry, jobs(load_manifest())))
    vehicle_archives()
    print('All offline cinematic sources verified.')
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
