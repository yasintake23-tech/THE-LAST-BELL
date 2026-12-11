"""Replace the Metro environment surface sets with aged CC0 Poly Haven sets.

Usage:
  python3 Tools/metro_textures.py probe
  python3 Tools/metro_textures.py apply

The Unity project expects three files per surface folder:
  Diffuse.jpg                    albedo
  surface_nor_gl.jpg             tangent space normal map
  MetallicSmoothness.png         R = metallic, G = ambient occlusion, A = smoothness
The script keeps the existing .meta files so GUIDs and import settings survive.
"""

import io
import json
import os
import sys
import urllib.request

from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SURFACES = os.path.join(ROOT, "Assets/Environment/External/Metro/Surfaces")

# local folder -> (Poly Haven id, author)
TARGETS = {
    "concrete_wall_008": ("dirty_concrete", "aged stained retaining walls"),
    "concrete_floor_02": ("concrete_layers", "worn corridor floor"),
    "rusty_metal_02": ("green_metal_rust", "aged painted structural steel"),
    "metal_plate": ("metal_plate_02", "worn track steel"),
    "gravel_floor_02": ("gravel_concrete_03", "dirty ballast bed"),
    "rusty_painted_metal": ("painted_metal_shutter", "chipped enamel panels"),
    "concrete_floor_painted": ("dirty_tiles", "aged platform tiles"),
}

BASE = "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/{0}/{0}_{1}_1k.jpg"


def fetch(url):
    request = urllib.request.Request(url, headers={"User-Agent": "THE-LAST-BELL-asset-import/1.0"})
    with urllib.request.urlopen(request, timeout=120) as response:
        return response.read()


def files_of(asset):
    raw = fetch("https://api.polyhaven.com/files/" + asset)
    return json.loads(raw.decode("utf-8"))


def probe():
    for folder, (asset, note) in TARGETS.items():
        data = files_of(asset)
        maps = {}
        for key in ("Diffuse", "nor_gl", "arm", "Displacement", "Rough", "AO", "Metal"):
            try:
                maps[key] = data[key]["1k"]["jpg"]["url"]
            except Exception:
                maps[key] = None
        print(folder, "->", asset, "|", note)
        for key, url in maps.items():
            print("   ", key, url)


def pack_arm(arm_image):
    """Poly Haven ARM: R = AO, G = roughness, B = metallic. Unity wants R/G/A."""
    arm = arm_image.convert("RGB")
    out = Image.new("RGBA", arm.size)
    ao, rough, metal = arm.split()
    out.putalpha(rough.point(lambda v: 255 - v))
    out.paste(Image.merge("RGB", (metal, ao, ao)), (0, 0))
    return out


def apply():
    for folder, (asset, note) in TARGETS.items():
        target = os.path.normpath(os.path.join(SURFACES, folder))
        if not os.path.isdir(target):
            print("skip, missing folder:", target)
            continue
        data = files_of(asset)
        url = lambda key: data[key]["1k"]["jpg"]["url"]
        diffuse = Image.open(io.BytesIO(fetch(url("Diffuse")))).convert("RGB")
        normal = Image.open(io.BytesIO(fetch(url("nor_gl")))).convert("RGB")
        arm = Image.open(io.BytesIO(fetch(url("arm"))))
        diffuse.save(os.path.join(target, "Diffuse.jpg"), quality=90, optimize=True)
        normal.save(os.path.join(target, "surface_nor_gl.jpg"), quality=90, optimize=True)
        pack_arm(arm).save(os.path.join(target, "MetallicSmoothness.png"), optimize=True)
        try:
            height = Image.open(io.BytesIO(fetch(url("Displacement")))).convert("L")
            height.save(os.path.join(target, "Height.jpg"), quality=88, optimize=True)
        except Exception:
            pass
        print("updated", folder, "<-", asset, diffuse.size)


if __name__ == "__main__":
    action = sys.argv[1] if len(sys.argv) > 1 else "probe"
    probe() if action == "probe" else apply()
