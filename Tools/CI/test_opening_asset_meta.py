#!/usr/bin/env python3
"""Guards the sky panorama import that stopped the opening build.

The two shipped Poly Haven skies are 2:1 latitude-longitude Radiance panoramas.
`Skybox/Panoramic` samples them with `_Mapping=1`, so they have to stay 2D
textures. When they were also asked to stream mipmaps, a cold Library import
failed with "Texture could not be created", the built texture was empty, and the
opening build aborted on a missing licensed asset.

These assertions are cheap and run before the Unity step, so a regression is
reported in seconds instead of after a full project import.
"""

import pathlib
import re
import sys
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parent.parent.parent
SKY_DIR = ROOT / "Assets/Environment/External/Opening"

sys.path.insert(0, str(ROOT / "Tools"))


def field(text, name):
    match = re.search(rf"^\s+{name}: (-?\d+)$", text, re.M)
    return int(match.group(1)) if match else None


class SkyPanoramaMeta(unittest.TestCase):
    def metas(self):
        metas = sorted(SKY_DIR.glob("*.hdr.meta"))
        self.assertGreaterEqual(len(metas), 2, "the two authored skies must stay checked in")
        return metas

    def test_panoramas_stay_two_dimensional(self):
        for meta in self.metas():
            text = meta.read_text()
            self.assertEqual(field(text, "textureShape"), 0, f"{meta.name} must import as a 2D panorama")
            self.assertEqual(field(text, "generateCubemap"), 0, f"{meta.name} must not auto-cubemap the source")

    def test_panoramas_never_stream_mipmaps(self):
        for meta in self.metas():
            self.assertEqual(field(meta.read_text(), "streamingMipmaps"), 0, f"{meta.name} cannot be streamed")

    def test_panoramas_keep_linear_clamped_sampling(self):
        for meta in self.metas():
            text = meta.read_text()
            self.assertEqual(field(text, "sRGBTexture"), 0, f"{meta.name} must stay linear")
            for axis in ("wrapU", "wrapV", "wrapW"):
                self.assertEqual(field(text, axis), 1, f"{meta.name} {axis} must clamp the poles")

    def test_panoramas_keep_their_authored_resolution(self):
        for meta in self.metas():
            self.assertGreaterEqual(field(meta.read_text(), "maxTextureSize") or 0, 2048, f"{meta.name} is downsampled")

    def test_sky_data_has_no_forced_compression_override(self):
        for meta in self.metas():
            self.assertNotIn("platformSettings", meta.read_text(), f"{meta.name} must keep Automatic format")


class BuilderImporters(unittest.TestCase):
    def test_realtime_builder_never_streams_sky_data(self):
        text = (ROOT / "Assets/Editor/RealtimeOpeningBuilder.cs").read_text()
        self.assertIn('bool sky=extension==".hdr"||extension==".exr"', text)
        self.assertIn("imp.streamingMipmaps=!sky", text)
        self.assertIn("if(!sky){", text, "per-platform compression must skip Radiance data")
        self.assertIn("skyImporter.streamingMipmaps", text, "the build gate must reject a streamed sky")

    def test_chapter1_builder_forces_the_same_shape(self):
        text = (ROOT / "Assets/Editor/Chapter1EnvironmentBuilder.cs").read_text()
        self.assertIn("ti.streamingMipmaps = false", text)
        self.assertIn("TextureImporterGenerateCubemap.None", text)
        self.assertIn("ti.wrapMode != TextureWrapMode.Clamp", text)


class PolishTool(unittest.TestCase):
    def test_polish_leaves_panorama_metadata_alone(self):
        import polish_texture_imports

        with tempfile.TemporaryDirectory() as tmp:
            meta = pathlib.Path(tmp) / "sky.hdr.meta"
            meta.write_text(
                "fileFormatVersion: 2\nTextureImporter:\n  streamingMipmaps: 1\n"
                "  maxTextureSize: 2048\n  textureSettings:\n    filterMode: 1\n    aniso: 2\n"
            )
            before = meta.read_text()
            self.assertFalse(polish_texture_imports.rewrite(meta, True))
            self.assertEqual(meta.read_text(), before, "a Radiance panorama must be left untouched")


if __name__ == "__main__":
    unittest.main()
