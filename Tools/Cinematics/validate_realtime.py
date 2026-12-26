"""Validate geometry bundle integrity before Unity imports; Unity checks animation itself."""
import json
import sys
from pathlib import Path
root = Path(sys.argv[1])
for shot, duration in [('room', 36), ('drive', 30)]:
    path = root / shot
    data = json.loads((path / 'manifest.json').read_text())
    assert data['version'] == 1 and data['shot'] == shot and data['duration'] == duration
    assert data['bones'] >= 60 and data['staticRenderers'] and data['dynamicRenderers']
    assert 25 < data['fov'] < 110
    for name in ('environment.fbx', 'motion.fbx'):
        f = path / name
        assert f.stat().st_size > 100000, f
        with f.open('rb') as stream:
            assert stream.read(21) == b'Kaydara FBX Binary  \x00', f
    for material in data['materialList']:
        for key in ('base', 'normal', 'packed'):
            if material[key]:
                f = path / material[key]
                assert f.is_file() and f.stat().st_size > 64, f
    if shot == 'drive':
        assert any(m['rainBand'] >= 0 for m in data['materialList'])
        assert (path / data['sky']).is_file() if data['sky'] else False
    print(f"{shot}: {duration}s, {data['bones']} bones, "
          f"{data['staticRenderers']} static and {data['dynamicRenderers']} animated renderers; FBX and all referenced maps present.")
