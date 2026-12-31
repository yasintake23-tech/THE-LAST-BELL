#!/usr/bin/env python3
"""Tests for analyze_opening_frames: the numbers must track what the eye sees.

The depth-of-field regression on this project was invisible to a brightness
check: the frame stayed correctly exposed while every pixel was smeared. The
tests below build a sharp frame and a blurred copy of it and require the
sharpness metric to separate them while luma stays comparable.
"""

import struct
import tempfile
import unittest
import zlib
from pathlib import Path

import analyze_opening_frames as af


def write_png(path, width, height, rows, channels=3):
    raw = bytearray()
    for row in rows:
        raw.append(0)
        for pixel in row:
            raw.extend(pixel[:channels])
    def chunk(kind, body):
        return (struct.pack(">I", len(body)) + kind + body
                + struct.pack(">I", zlib.crc32(kind + body) & 0xFFFFFFFF))
    ihdr = struct.pack(">IIBBBBB", width, height, 8, 2 if channels == 3 else 6, 0, 0, 0)
    Path(path).write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr)
                           + chunk(b"IDAT", zlib.compress(bytes(raw), 6)) + chunk(b"IEND", b""))


def detail_rows(width, height, seed=7):
    """Deterministic high-frequency texture with a mid-tone ramp."""
    rows = []
    state = seed
    for y in range(height):
        row = []
        for x in range(width):
            state = (state * 1103515245 + 12345) & 0x7FFFFFFF
            noise = (state >> 16) & 0x7F
            base = 60 + (x * 2) % 120
            row.append((min(255, base + noise), min(255, base + noise // 2 + 40), min(255, 120 + noise)))
        rows.append(row)
    return rows


def blur_rows(rows, radius=3):
    """Box blur, so detail disappears while average brightness is preserved."""
    height, width = len(rows), len(rows[0])
    out = []
    for y in range(height):
        row = []
        for x in range(width):
            acc = [0, 0, 0]
            count = 0
            for dy in range(-radius, radius + 1):
                yy = min(height - 1, max(0, y + dy))
                for dx in range(-radius, radius + 1):
                    xx = min(width - 1, max(0, x + dx))
                    pixel = rows[yy][xx]
                    acc[0] += pixel[0]
                    acc[1] += pixel[1]
                    acc[2] += pixel[2]
                    count += 1
            row.append(tuple(v // count for v in acc))
        out.append(row)
    return out


class AnalyzeFramesTest(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(tempfile.mkdtemp())
        self.sharp = self.tmp / "sharp.png"
        self.blurred = self.tmp / "blurred.png"
        self.flat = self.tmp / "flat.png"
        self.black = self.tmp / "black.png"
        rows = detail_rows(64, 36)
        write_png(self.sharp, 64, 36, rows)
        write_png(self.blurred, 64, 36, blur_rows(rows))
        write_png(self.flat, 64, 36, [[(128, 128, 128)] * 64 for _ in range(36)])
        write_png(self.black, 64, 36, [[(0, 0, 0)] * 64 for _ in range(36)])

    def test_blur_keeps_exposure_but_loses_detail(self):
        sharp = af.measure(self.sharp)
        blurred = af.measure(self.blurred)
        self.assertGreater(sharp["sharp"], blurred["sharp"] * 3)
        self.assertLess(abs(sharp["luma"] - blurred["luma"]), 2.0)
        self.assertFalse(sharp["flat"])
        self.assertFalse(blurred["flat"], "a blurred picture is still a picture, not a flat frame")

    def test_flat_and_black_frames_are_reported(self):
        flat = af.measure(self.flat)
        self.assertTrue(flat["flat"])
        self.assertIn("flat frame", "; ".join(af.problems(flat)))
        black = af.measure(self.black)
        self.assertIn("almost black", "; ".join(af.problems(black)))
        self.assertGreater(black["crush_lo"], 0.9)

    def test_stdlib_reader_matches_pillow(self):
        try:
            import PIL  # noqa: F401
        except ImportError:
            self.skipTest("Pillow not installed")
        fast = af.measure(self.sharp)
        slow = af.measure(self.sharp, prefer_pillow=False)
        for key in ("luma", "contrast", "sharp", "sat"):
            self.assertAlmostEqual(fast[key], slow[key], places=1, msg=key)

    def test_stdlib_reader_handles_pillow_filtered_png(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest("Pillow not installed")
        path = self.tmp / "pillow.png"
        image = Image.new("RGB", (48, 24))
        image.putdata([(x * 5 % 256, y * 9 % 256, (x + y) * 3 % 256)
                       for y in range(24) for x in range(48)])
        image.save(path, optimize=True)
        stats = af.measure(path, prefer_pillow=False)
        self.assertEqual((stats["width"], stats["height"]), (48, 24))
        self.assertGreater(stats["contrast"], 1.0)

    def test_compare_reports_detail_gain(self):
        before_dir = self.tmp / "before"
        after_dir = self.tmp / "after"
        before_dir.mkdir()
        after_dir.mkdir()
        write_png(before_dir / "RealtimeOpening_room_0012.png", 64, 36, blur_rows(detail_rows(64, 36)))
        write_png(after_dir / "RealtimeOpening_room_0012.png", 64, 36, detail_rows(64, 36))
        rows = af.compare(af.analyze_dir(before_dir), af.analyze_dir(after_dir))
        self.assertEqual(len(rows), 1)
        self.assertGreater(rows[0]["sharp_pct"], 100)

    def test_cli_fails_on_flat_capture_unless_allowed(self):
        capture = self.tmp / "flatcapture"
        capture.mkdir()
        write_png(capture / "frame.png", 64, 36, [[(128, 128, 128)] * 64 for _ in range(36)])
        self.assertEqual(af.main([str(capture)]), 1)
        self.assertEqual(af.main([str(capture), "--allow-flat"]), 0)
        good = self.tmp / "goodcapture"
        good.mkdir()
        write_png(good / "frame.png", 64, 36, detail_rows(64, 36))
        self.assertEqual(af.main([str(good)]), 0)


if __name__ == "__main__":
    unittest.main(verbosity=2)
