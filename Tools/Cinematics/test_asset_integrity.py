"""Prove the pinned-asset gate rejects substituted/truncated payloads and that
manifest writes are all-or-nothing.

Runs the production verification code (prepare_assets.verify_file/download,
pin_manifest.write_atomic, environment_manifest.write_manifests) against a local
HTTP server and a temporary directory. Only the host/scheme
allowlist and the manifest root are redirected; no verification logic is replaced.
"""
import hashlib
import http.server
import json
import sys
import tempfile
import threading
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import environment_manifest as EM  # noqa: E402
import pin_manifest as PM  # noqa: E402
import prepare_assets as PA  # noqa: E402

GOOD = b'PK\x03\x04' + bytes(range(256)) * 40
SUBSTITUTED = GOOD[:-1] + b'\x00'          # same length, different content
TRUNCATED = GOOD[:len(GOOD) // 2]


PORT = [0]


def spec_for(payload):
    return {'url': f'http://127.0.0.1:{PORT[0]}/payload', 'size': len(GOOD),
            'md5': hashlib.md5(GOOD).hexdigest()}


class Handler(http.server.BaseHTTPRequestHandler):
    payload = GOOD

    def do_GET(self):
        body = self.server.payload
        self.send_response(200)
        self.send_header('Content-Length', str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *args):
        pass


def serve():
    server = http.server.ThreadingHTTPServer(('127.0.0.1', 0), Handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    return server, server.server_address[1]


def main():
    failures = []
    server, port = serve()
    PORT[0] = port
    if PA.ALLOWED_SCHEMES != ('https',):
        failures.append('production downloads must stay HTTPS only')
    original_hosts = PA.ALLOWED_HOSTS
    original_schemes = PA.ALLOWED_SCHEMES
    PA.ALLOWED_HOSTS = original_hosts + (f'127.0.0.1:{port}',)
    PA.ALLOWED_SCHEMES = ('http', 'https')
    try:
        with tempfile.TemporaryDirectory() as workspace:
            cache = Path(workspace) / 'cache'

            def attempt(payload, label):
                server.payload = payload
                job = ('fixture', 'payload.bin', spec_for(payload))
                try:
                    PA.download(job, cache=cache)
                    return 'accepted'
                except RuntimeError as error:
                    return 'rejected: ' + str(error)

            if PA.verify_file(Path(workspace) / 'missing', spec_for(GOOD)):
                failures.append('verify_file accepted a missing file')
            else:
                print('ok  verify_file rejects a missing file')

            result = attempt(SUBSTITUTED, 'substituted')
            if not result.startswith('rejected'):
                failures.append('substituted payload was not rejected: ' + result)
            else:
                print('ok  same-size substitution rejected')
            target = cache / 'fixture' / 'payload.bin'
            if target.exists():
                failures.append('a rejected payload still landed in the cache')
            if list(cache.rglob('*.tmp')):
                failures.append('a rejected payload left a temporary file behind')
            else:
                print('ok  rejected payload left the cache clean')

            result = attempt(TRUNCATED, 'truncated')
            if not result.startswith('rejected'):
                failures.append('truncated payload was not rejected: ' + result)
            else:
                print('ok  truncated payload rejected')

            result = attempt(GOOD, 'correct')
            if result != 'accepted':
                failures.append('the pinned payload was refused: ' + result)
            elif not PA.verify_file(target, spec_for(GOOD)):
                failures.append('accepted payload does not verify')
            else:
                print(f'ok  exact payload accepted ({len(GOOD)} bytes, md5 verified)')

            # Second call must not re-download: the cache already verifies.
            server.payload = SUBSTITUTED
            PA.download(('fixture', 'payload.bin', spec_for(GOOD)), cache=cache)
            if not PA.verify_file(target, spec_for(GOOD)):
                failures.append('cached payload was overwritten')
            else:
                print('ok  verified cache is reused without a new fetch')

            # --- atomic manifest writes -------------------------------------
            manifests = Path(workspace) / 'manifests'
            manifests.mkdir()
            (manifests / 'district.json').write_text('{"committed": true}\n')
            original_root = EM.ROOT
            EM.ROOT = manifests
            try:
                EM.write_manifests({'district.json': {'committed': 'new'}})
                if json.loads((manifests / 'district.json').read_text()) != {'committed': 'new'}:
                    failures.append('write_manifests did not commit a good payload')
                else:
                    print('ok  write_manifests commits a valid payload')

                (manifests / 'district.json').write_text('{"committed": true}\n')
                try:
                    EM.write_manifests({'district.json': {'bad': object()}})
                except TypeError:
                    pass
                else:
                    failures.append('write_manifests accepted an unserializable payload')
                if json.loads((manifests / 'district.json').read_text()) != {'committed': True}:
                    failures.append('a failed manifest write damaged the committed file')
                elif list(manifests.glob('*.tmp')):
                    failures.append('a failed manifest write left staging files behind')
                else:
                    print('ok  failed write leaves the committed manifest intact')
            finally:
                EM.ROOT = original_root

            pinned = Path(workspace) / 'pinned.json'
            pinned.write_text('{"committed": true}\n')
            PM.write_atomic(pinned, {'committed': 'new'})
            if json.loads(pinned.read_text()) != {'committed': 'new'}:
                failures.append('write_atomic did not commit')
            else:
                print('ok  pin_manifest.write_atomic commits')
            try:
                PM.write_atomic(pinned, {'bad': object()})
            except TypeError:
                pass
            if json.loads(pinned.read_text()) != {'committed': 'new'}:
                failures.append('a failed write_atomic damaged the manifest')
            elif list(pinned.parent.glob('.pin-*')):
                failures.append('a failed write_atomic left a temp file')
            else:
                print('ok  failed write_atomic leaves the manifest intact')
            # --- cross-manifest merge policy --------------------------------
            # A key pinned by two manifests must survive with every file it needs,
            # and a re-pin that changes the payload structure must be an error.
            merge_dir = Path(workspace) / 'merge'
            merge_dir.mkdir()
            spec = {'url': 'https://dl.polyhaven.org/model/x.bin', 'md5': '0' * 32, 'size': 4}
            (merge_dir / 'general.json').write_text(json.dumps(
                {'flower': {'display': 'floor', 'zone': 'bahce',
                            'files': {'a.gltf': spec}}}))
            (merge_dir / 'specific.json').write_text(json.dumps(
                {'flower': {'display': 'Flower Empodium', 'zone': 'nature',
                            'mesh_nodes': 5, 'files': {'a.gltf': spec}}}))
            original_pinned, original_manifest_root = PA.PINNED, PA.ROOT
            PA.PINNED = ('general.json', 'specific.json')
            PA.ROOT = merge_dir
            try:
                merged = PA.load_manifest()
                record = merged['flower']
                if set(record['files']) != {'a.gltf'}:
                    failures.append('a re-pinned asset lost its file list')
                elif record['display'] != 'floor' or record['mesh_nodes'] != 5:
                    failures.append('merge precedence is wrong: ' + repr(record))
                else:
                    print('ok  re-pinned asset keeps first display and gains mesh_nodes')

                (merge_dir / 'general.json').write_text(json.dumps(
                    {'flower': {'display': 'floor', 'mesh_nodes': 4,
                                'files': {'a.gltf': spec}}}))
                (merge_dir / 'specific.json').write_text(json.dumps(
                    {'flower': {'display': 'Flower Empodium', 'mesh_nodes': 3,
                                'files': {'a.gltf': spec}}}))
                try:
                    PA.load_manifest()
                except AssertionError:
                    print('ok  structural disagreement across manifests rejected')
                else:
                    failures.append('a different mesh_nodes re-pin was accepted silently')
            finally:
                PA.PINNED, PA.ROOT = original_pinned, original_manifest_root
    finally:
        PA.ALLOWED_HOSTS = original_hosts
        PA.ALLOWED_SCHEMES = original_schemes
        server.shutdown()

    if failures:
        print('ASSET INTEGRITY FAILED')
        for failure in failures:
            print(' -', failure)
        return 1
    print('ASSET INTEGRITY PASSED')
    return 0


if __name__ == '__main__':
    sys.exit(main())
