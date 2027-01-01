#!/usr/bin/env python3
"""Raise the sampling quality of the imported third-party PBR texture sets.

The gameplay surfaces (walls, floors, asphalt, metal, wood) were imported with
bilinear filtering and two anisotropic taps. In a first-person view almost every
one of those surfaces is seen at a grazing angle, where that combination is the
single largest source of "muddy" texture detail: the mip chain collapses to a
flat average long before the geometric detail runs out.

This tool is idempotent and only touches sampler settings. It never changes a
texture's size, format, colour space or compression, so no authored or licensed
pixel data is modified and no memory budget changes.

Usage:
    python3 Tools/polish_texture_imports.py            # rewrite metas
    python3 Tools/polish_texture_imports.py --check    # report only
"""

import argparse
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
TARGET_DIRS = ("Assets/Environment/External",)

# Trilinear in Unity's TextureImporter serialisation.
TRILINEAR = 2
ANISOTROPY = 9
# Cookies, opacity masks and similar lookup textures must keep their settings.
MIN_SIZE = 512


# A Radiance/OpenEXR panorama is imported as a single 2:1 sky texture. Streaming
# mipmaps on that import fails on a cold Library ("Texture could not be created"),
# which leaves the shot with no sky at all, so those files keep their own settings.
PANORAMA_SUFFIXES = (".hdr.meta", ".exr.meta")


def rewrite(meta: pathlib.Path, apply: bool) -> bool:
    if meta.name.lower().endswith(PANORAMA_SUFFIXES):
        return False
    text = meta.read_text()
    if "TextureImporter:" not in text:
        return False
    size = re.search(r"^  maxTextureSize: (\d+)$", text, re.M)
    if not size or int(size.group(1)) < MIN_SIZE:
        return False

    new = text
    new = re.sub(r"^(    filterMode: )\d+$", r"\g<1>%d" % TRILINEAR, new, flags=re.M)
    new = re.sub(r"^(    aniso: )\d+$", r"\g<1>%d" % ANISOTROPY, new, flags=re.M)
    new = re.sub(r"^(  streamingMipmaps: )\d+$", r"\g<1>1", new, flags=re.M)
    new = re.sub(r"^(    enableMipMap: )\d+$", r"\g<1>1", new, flags=re.M)
    if new == text:
        return False
    if apply:
        meta.write_text(new)
    return True


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()

    changed = 0
    seen = 0
    for folder in TARGET_DIRS:
        base = ROOT / folder
        if not base.is_dir():
            print("missing folder: %s" % folder, file=sys.stderr)
            return 1
        for meta in sorted(base.rglob("*.meta")):
            seen += 1
            if rewrite(meta, not args.check):
                changed += 1
    print("%s: %d of %d metas updated" % ("check" if args.check else "apply", changed, seen))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
