#!/usr/bin/env python3
"""Measure real Unity opening frames so art changes are compared with numbers.

Two things went wrong repeatedly on this project: a "fixed" grade was claimed
from reading shader source, and a flat or over-dark frame was only noticed by a
human squinting at the PNG. This tool turns a directory of captured frames into
the handful of numbers that actually move when the image changes:

  luma     mean brightness of the frame
  contrast standard deviation of luma
  sharp    mean absolute horizontal/vertical luma gradient, i.e. detail. A
           blurred frame (the depth-of-field unit bug) collapses here while
           brightness stays put, which is exactly how that regression hid.
  clip_hi  fraction of pixels at or above 250, i.e. blown highlights
  crush_lo fraction of pixels at or below 5, i.e. blocked shadows
  sat      mean (max-min) channel spread, i.e. colourfulness
  r/g/b    mean channel values, i.e. the actual colour balance

`compare` prints before/after deltas for the same frame names.

Decoding uses Pillow when it is installed and otherwise a small stdlib PNG
reader, so the tool runs on a bare CI runner without extra dependencies. Both
paths are checked against each other by the unit test.
"""

import argparse
import json
import struct
import sys
import zlib
from pathlib import Path

# A frame that decodes to less spread than this is not a picture of a room or a
# street; it is a clear colour, a black screen or a failed capture.
FLAT_CONTRAST = 6.0
SUBSAMPLE_LIMIT = 400_000


def read_png_stdlib(path):
    """Return (width, height, rows) for an 8-bit RGB/RGBA PNG.

    rows is a list of bytes objects, one per scanline, already unfiltered.
    """
    data = Path(path).read_bytes()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"not a PNG: {path}")
    pos = 8
    width = height = depth = colour = None
    idat = bytearray()
    while pos < len(data):
        (length,) = struct.unpack(">I", data[pos:pos + 4])
        kind = data[pos + 4:pos + 8]
        body = data[pos + 8:pos + 8 + length]
        pos += 12 + length
        if kind == b"IHDR":
            width, height, depth, colour = struct.unpack(">IIBB", body[:10])
        elif kind == b"IDAT":
            idat += body
        elif kind == b"IEND":
            break
    if depth != 8 or colour not in (2, 6):
        raise ValueError(f"unsupported PNG (depth {depth}, colour {colour}): {path}")
    channels = 3 if colour == 2 else 4
    stride = width * channels
    raw = zlib.decompress(bytes(idat))
    rows = []
    prev = bytearray(stride)
    for y in range(height):
        start = y * (stride + 1)
        filt = raw[start]
        line = bytearray(raw[start + 1:start + 1 + stride])
        if filt == 1:
            for i in range(channels, stride):
                line[i] = (line[i] + line[i - channels]) & 0xFF
        elif filt == 2:
            for i in range(stride):
                line[i] = (line[i] + prev[i]) & 0xFF
        elif filt == 3:
            for i in range(stride):
                left = line[i - channels] if i >= channels else 0
                line[i] = (line[i] + ((left + prev[i]) >> 1)) & 0xFF
        elif filt == 4:
            for i in range(stride):
                left = line[i - channels] if i >= channels else 0
                up = prev[i]
                upleft = prev[i - channels] if i >= channels else 0
                p = left + up - upleft
                pa, pb, pc = abs(p - left), abs(p - up), abs(p - upleft)
                pred = left if (pa <= pb and pa <= pc) else (up if pb <= pc else upleft)
                line[i] = (line[i] + pred) & 0xFF
        elif filt != 0:
            raise ValueError(f"unknown PNG filter {filt} in {path}")
        rows.append(bytes(line))
        prev = line
    return width, height, rows, channels


def pixels_stdlib(path, step):
    width, height, rows, channels = read_png_stdlib(path)
    out = []
    for y in range(0, height, step):
        row = rows[y]
        out.append([tuple(row[x * channels:x * channels + 3]) for x in range(0, width, step)])
    return width, height, out


def pixels_pillow(path, step):
    from PIL import Image

    with Image.open(path) as image:
        rgb = image.convert("RGB")
        width, height = rgb.size
        if step > 1:
            rgb = rgb.resize((max(1, width // step), max(1, height // step)), Image.NEAREST)
        data = list(rgb.getdata())
        sw, sh = rgb.size
        return width, height, [data[y * sw:(y + 1) * sw] for y in range(sh)]


def png_size(path):
    """Read only the IHDR so the sample step is known before decoding."""
    with open(path, "rb") as handle:
        head = handle.read(33)
    if head[:8] != b"\x89PNG\r\n\x1a\n" or head[12:16] != b"IHDR":
        raise ValueError(f"not a PNG: {path}")
    return struct.unpack(">II", head[16:24])


def measure(path, prefer_pillow=True):
    """Return the metric dict for one frame."""
    width, height = png_size(path)
    step = 2 if width * height > SUBSAMPLE_LIMIT else 1
    reader = pixels_stdlib
    if prefer_pillow:
        try:
            import PIL  # noqa: F401
        except ImportError:
            pass
        else:
            reader = pixels_pillow
    _, _, grid = reader(path, step)

    luma = []
    reds = greens = blues = 0
    sat = 0.0
    clip_hi = crush_lo = 0
    total = 0
    for row in grid:
        line = []
        for r, g, b in row:
            y = (r * 299 + g * 587 + b * 114) // 1000
            line.append(y)
            reds += r
            greens += g
            blues += b
            sat += max(r, g, b) - min(r, g, b)
            if y >= 250:
                clip_hi += 1
            elif y <= 5:
                crush_lo += 1
        luma.append(line)
        total += len(line)
    if total == 0:
        raise ValueError(f"empty frame: {path}")

    mean = sum(sum(line) for line in luma) / total
    var = sum((v - mean) ** 2 for line in luma for v in line) / total
    grad = 0.0
    count = 0
    for y, line in enumerate(luma):
        for x, v in enumerate(line):
            if x + 1 < len(line):
                grad += abs(v - line[x + 1])
                count += 1
            if y + 1 < len(luma) and x < len(luma[y + 1]):
                grad += abs(v - luma[y + 1][x])
                count += 1
    grad = grad / count if count else 0.0

    stats = {
        "file": Path(path).name,
        "width": width,
        "height": height,
        "luma": round(mean, 2),
        "contrast": round(var ** 0.5, 2),
        "sharp": round(grad, 3),
        "clip_hi": round(clip_hi / total, 4),
        "crush_lo": round(crush_lo / total, 4),
        "sat": round(sat / total, 2),
        "r": round(reds / total, 2),
        "g": round(greens / total, 2),
        "b": round(blues / total, 2),
    }
    stats["flat"] = stats["contrast"] < FLAT_CONTRAST
    return stats


def problems(stats):
    """Human-readable list of capture faults for one frame."""
    found = []
    if stats["flat"]:
        found.append(f"flat frame (contrast {stats['contrast']})")
    if stats["luma"] < 12:
        found.append(f"almost black (luma {stats['luma']})")
    if stats["clip_hi"] > 0.06:
        found.append(f"blown highlights ({stats['clip_hi']:.1%})")
    if stats["crush_lo"] > 0.55:
        found.append(f"crushed shadows ({stats['crush_lo']:.1%})")
    return found


def analyze_dir(directory):
    frames = sorted(p for p in Path(directory).iterdir() if p.suffix.lower() == ".png")
    if not frames:
        raise ValueError(f"no PNG frames in {directory}")
    return [measure(p) for p in frames]


def print_table(rows):
    head = f"{'frame':44} {'luma':>6} {'contr':>6} {'sharp':>7} {'clip+':>6} {'crush-':>7} {'sat':>6}  note"
    print(head)
    print("-" * len(head))
    for r in rows:
        note = "; ".join(problems(r)) or "ok"
        print(f"{r['file']:44} {r['luma']:6.2f} {r['contrast']:6.2f} {r['sharp']:7.3f} "
              f"{r['clip_hi']:6.1%} {r['crush_lo']:7.1%} {r['sat']:6.2f}  {note}")


def compare(before, after):
    """Pair frames by name and report the deltas that matter."""
    old = {r["file"]: r for r in before}
    new = {r["file"]: r for r in after}
    shared = sorted(set(old) & set(new))
    if not shared:
        raise ValueError("no frame names in common between the two captures")
    rows = []
    for name in shared:
        a, b = old[name], new[name]
        rows.append({
            "file": name,
            "sharp_before": a["sharp"],
            "sharp_after": b["sharp"],
            "sharp_pct": round(100 * (b["sharp"] - a["sharp"]) / a["sharp"], 1) if a["sharp"] else None,
            "contrast_before": a["contrast"],
            "contrast_after": b["contrast"],
            "luma_before": a["luma"],
            "luma_after": b["luma"],
            "sat_before": a["sat"],
            "sat_after": b["sat"],
        })
    return rows


def print_compare(rows):
    head = f"{'frame':44} {'sharp':>15} {'detail%':>8} {'contrast':>15} {'luma':>15}"
    print(head)
    print("-" * len(head))
    for r in rows:
        pct = "-" if r["sharp_pct"] is None else f"{r['sharp_pct']:+.1f}"
        print(f"{r['file']:44} {r['sharp_before']:7.3f}->{r['sharp_after']:<7.3f} {pct:>8} "
              f"{r['contrast_before']:7.2f}->{r['contrast_after']:<7.2f} "
              f"{r['luma_before']:7.2f}->{r['luma_after']:<7.2f}")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("capture", help="directory of real Unity PNG frames")
    parser.add_argument("--compare", metavar="BEFORE", help="earlier capture directory to diff against")
    parser.add_argument("--json", metavar="PATH", help="write the measurements as JSON")
    parser.add_argument("--allow-flat", action="store_true", help="do not exit nonzero on a flat frame")
    args = parser.parse_args(argv)

    after = analyze_dir(args.capture)
    print_table(after)
    payload = {"capture": str(args.capture), "frames": after}

    if args.compare:
        before = analyze_dir(args.compare)
        rows = compare(before, after)
        print()
        print(f"before: {args.compare}")
        print_compare(rows)
        payload["before"] = str(args.compare)
        payload["comparison"] = rows

    if args.json:
        Path(args.json).write_text(json.dumps(payload, indent=2) + "\n")
        print(f"\nwrote {args.json}")

    bad = [r for r in after if problems(r)]
    if bad and not args.allow_flat:
        print("\ncapture problems:", file=sys.stderr)
        for r in bad:
            print(f"  {r['file']}: {'; '.join(problems(r))}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
