"""Write correctly encoded Unity Built-in texture maps from the original GLB."""
from io import BytesIO
from pathlib import Path
import json
import struct
from PIL import Image

root = Path(__file__).resolve().parents[2]
raw = (Path(__file__).parent / 'tifas-original.glb').read_bytes()
json_size, = struct.unpack_from('<I', raw, 12)
glb = json.loads(raw[20:20 + json_size])
start = 28 + json_size
target = root / 'Assets/Environment/Original/Facility/Mascot'

def image(index):
    view = glb['bufferViews'][glb['images'][index]['bufferView']]
    offset = start + view.get('byteOffset', 0)
    return Image.open(BytesIO(raw[offset:offset + view['byteLength']])).convert('RGB')

image(0).save(target / 'Mascot_Albedo.png')
_, roughness, source_metal = image(1).split()
# The reconstruction's almost uniform high metal values desaturate the fabric.
# Retain its variation but keep the Standard metallic workflow mostly dielectric.
metal = source_metal.point(lambda value: round(value * .40))
smooth = roughness.point(lambda value: round(max(21, min(154, (255-value) * .70))))
Image.merge('RGBA', (metal, metal, metal, smooth)).save(target / 'Mascot_MetallicSmoothness.png')
