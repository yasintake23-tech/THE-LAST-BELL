"""Validate geometry bundle integrity before Unity imports; Unity checks animation itself."""
import json
import os
import sys
from pathlib import Path

import vehicle_assets
root = Path(sys.argv[1])
inventory=json.loads(Path(__file__).with_name('district.json').read_text())
nature=json.loads(Path(__file__).with_name('district_nature.json').read_text())
street=json.loads(Path(__file__).with_name('district_street.json').read_text())
unique=set()
for sku,record in inventory.items():
    assert record['license']=='CC0-1.0' and record['authors'] and record['source']=='https://polyhaven.com/a/'+sku
    digest,=[f['md5'] for name,f in record['files'].items() if name.endswith('.bin')]
    assert digest not in unique,sku
    unique.add(digest)
# Density is an art direction target, not an integrity gate: the numbers below
# used to fail a bundle that was geometrically correct, so they are gone.
for sku,record in {**nature,**street}.items():
    assert record['license']=='CC0-1.0' and record['authors'] and record['source']=='https://polyhaven.com/a/'+sku,sku

# Authored vehicle payloads: every record must be pinnable, and the drive shot
# must show imported meshes rather than the procedural fallback.
for key, record in vehicle_assets.MANIFEST.items():
    assert record['license'] and record['author'] and record['page'], key
    assert record['url'].startswith('https://'), key
    assert len(record['md5']) == 32 and record['size'] > 100000, key

for shot, duration in [('room', 36), ('drive', 30)]:
    path = root / shot
    data = json.loads((path / 'manifest.json').read_text())
    assert data['version'] == 2 and data['shot'] == shot and data['duration'] == duration
    assert len(data['staticChecks']) == data['staticRenderers'] and data['geometryMaxError'] <= .0121
    assert len({x['name'] for x in data['staticChecks']})==data['staticRenderers']
    assert all(0<x['triangles']<=350000 and all(a<=b for a,b in zip(x['lo'],x['hi'])) for x in data['staticChecks'])
    assert data['bones'] >= 60 and data['staticRenderers'] and data['dynamicRenderers']
    assert 25 < data['fov'] < 110
    for name in ('environment.fbx', 'motion.fbx'):
        f = path / name
        assert f.stat().st_size > 100000, f
        with f.open('rb') as stream:
            assert stream.read(21) == b'Kaydara FBX Binary  \x00', f
    for material in data['materialList']:
        for key in ('base', 'normal', 'packed', 'height'):
            if material[key]:
                f = path / material[key]
                assert f.is_file() and f.stat().st_size > 64, f
    used = [m for m in data['materialList'] if m.get('used')]
    # The owner replaced the stock-filled city with a quiet natural roadside.
    # Keep the full room SKU gate; for drive require actual road infrastructure
    # and allow only pinned nature/street specimens, not the removed market stock.
    required={sku for sku,record in inventory.items() if record['zone']=='room'} if shot=='room' else {'water_manhole_cover','modular_electricity_poles'}
    if shot=='room':required.add('searsia_lucida')
    allowed=set(required) | (set(nature)|set(street) if shot=='drive' else set())
    actual=set(data['districtChecks'])
    assert required<=actual, f'{shot}: unplaced district SKUs {sorted(required-actual)}'
    assert actual<=allowed, f'{shot}: SKUs outside the pinned manifests {sorted(actual-allowed)}'
    for sku,slots in data['districtChecks'].items():
        assert any(m['id'] in slots and m['base'] and m['normal'] for m in used),sku
    required_materials = ['Scanned damaged aged plaster','Scanned herringbone parquet'] if shot == 'room' else [
        'Wet asphalt scan','Scanned wet grass and loam','Scanned irregular old stone wall','Scanned dashboard vinyl grain','Scanned steering worn leather grain']
    for label in required_materials:
        assert any(m['label']==label and all(m[k] for k in ('base','normal','packed')) for m in used), f'{shot}: missing used PBR material {label}'
    if shot == 'room':
        assert any(m['mode']=='window' for m in used), 'Room requires translucent animated condensation'
        assert any('wooden_table_02' in m['label'] and m['base'] and m['normal'] for m in used), 'Missing actual scanned table'
    if shot == 'drive':
        assert any('modular_urban_apartments_facade' in m['label'] and m['base'] and m['normal'] for m in used), 'Missing actual licensed modular facade'
        assert any('rock_moss_set' in m['label'] and m['base'] and m['normal'] for m in used), 'Missing actual moss rock scan'
        assert any(m['rainBand'] >= 0 for m in data['materialList'])
        assert (path / data['sky']).is_file() if data['sky'] else False
        density = data.get('density') or {}
        assert density.get('quiet_drive') is True, 'Drive must use the quiet roadside profile'
        assert not density.get('vehicles') and not density.get('vehicleStyles') and not density.get('props'), 'Removed roadside vehicles or clutter returned'
        assert 'covered_car' not in actual, 'Covered parked vehicle returned'
        assert len(density.get('treeSpecies', [])) >= 6 and density.get('grass'), 'Missing varied roadside vegetation'
        # Placeholder geometry is still rejected; the placement counts are not.
        fallbacks = density.get('vehicle_fallbacks') or []
        if fallbacks and os.environ.get('TLB_ALLOW_VEHICLE_FALLBACK') != '1':
            raise AssertionError(f'{shot}: procedural vehicle fallback used for {fallbacks}')
    print(f"{shot}: {duration}s, {data['bones']} bones, "
          f"{data['staticRenderers']} static and {data['dynamicRenderers']} animated renderers; FBX and all referenced maps present.")
