"""Assemble and validate the complete offline cinematic candidate in CI.
No source footage substitutes, no audio generation, no partial movies.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

VARIANTS = {
    "room": ("OpeningRoom.mp4", 1080, 34.0, 2.0),
    "room_reduced": ("OpeningRoomReduced.mp4", 1080, 34.0, 2.0),
    "drive": ("OpeningDrive.mp4", 900, 29.5, 0.5),
}
PARTS = 6


def digest(stream):
    return hashlib.file_digest(stream, "sha256").hexdigest()


def command(*args):
    subprocess.run(args, check=True)


def segment(args):
    name, count, fade_start, fade_duration = VARIANTS[args.variant]
    length = count // PARTS
    start = args.part * length + 1
    end = start + length - 1
    for frame in range(start, end + 1):
        file = args.frames / f"frame_{frame:04d}.png"
        if not file.is_file() or not file.stat().st_size:
            raise RuntimeError(f"Missing rendered frame: {file}")
    filters = []
    if args.part == 0 and args.variant != "drive":
        filters.append("fade=t=in:st=0:d=0.25")
    if args.part == PARTS - 1:
        filters.append(f"fade=t=out:st={fade_start-(start-1)/30}:d={fade_duration}")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    argv = ["ffmpeg", "-nostdin", "-y", "-framerate", "30", "-start_number", str(start),
            "-i", str(args.frames / "frame_%04d.png"), "-frames:v", str(length)]
    if filters:
        argv += ["-vf", ",".join(filters)]
    command(*argv, "-c:v", "libx264", "-preset", "fast", "-crf", "18", "-pix_fmt",
            "yuv420p", "-profile:v", "high", "-level:v", "4.1", "-an", "-movflags",
            "+faststart", str(args.output))
    probe(args.output, length)


def probe(path, frames):
    data = json.loads(subprocess.check_output(["ffprobe", "-v", "error", "-count_frames",
        "-select_streams", "v:0", "-show_streams", "-of", "json", str(path)]))
    v, = data["streams"]
    actual = (v["codec_name"], v["width"], v["height"], v["pix_fmt"], v["r_frame_rate"], int(v["nb_read_frames"]))
    if actual != ("h264", 1920, 1080, "yuv420p", "30/1", frames):
        raise RuntimeError(f"{path}: unexpected video {actual}")
    if abs(float(v["duration"]) - frames / 30) > 0.05:
        raise RuntimeError(f"{path}: incorrect duration {v['duration']}")


def assemble(args):
    args.output.mkdir(parents=True, exist_ok=True)
    manifest = {"source_commit": args.sha, "files": {}}
    for variant, (name, count, _, _) in VARIANTS.items():
        paths = [args.parts / f"tlb-opening-part-{variant}-{part}" / "part.mp4" for part in range(PARTS)]
        for path in paths:
            probe(path, count // PARTS)
            if (path.parent / "source.sha").read_text().strip() != args.sha:
                raise RuntimeError(f"Part source mismatch: {path}")
        concat = args.output / f"{variant}.concat"
        # Inputs are fixed-name files in the runner workspace, not user-provided URLs.
        concat.write_text("".join(f"file '{path.resolve()}'\n" for path in paths))
        out = args.output / name
        command("ffmpeg", "-nostdin", "-y", "-f", "concat", "-safe", "0", "-i",
                str(concat), "-c", "copy", "-movflags", "+faststart", str(out))
        concat.unlink()
        probe(out, count)
        with out.open("rb") as stream:
            manifest["files"][name] = {"sha256": digest(stream), "frames": count}
    (args.output / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")


def verify(args):
    manifest = json.loads((args.media / "manifest.json").read_text())
    if manifest["source_commit"] != args.sha:
        raise RuntimeError("Media not rendered from this build's source commit")
    if set(manifest["files"]) != {v[0] for v in VARIANTS.values()}:
        raise RuntimeError("Incomplete media manifest")
    for name, value in manifest["files"].items():
        with (args.media / name).open("rb") as stream:
            if digest(stream) != value["sha256"]:
                raise RuntimeError(f"Media hash mismatch: {name}")
    if args.apk:
        with zipfile.ZipFile(args.apk) as apk:
            for name, value in manifest["files"].items():
                expected = f"assets/Cinematics/{name}"
                if expected not in apk.namelist():
                    raise RuntimeError(f"Missing packaged movie: {expected}")
                with apk.open(expected) as stream:
                    if digest(stream) != value["sha256"]:
                        raise RuntimeError(f"APK movie differs from rendered media: {name}")
                print(f"APK contains verified {expected} ({value['frames']} frames)")
    print(f"Verified complete cinematic media from {args.sha}")


def main():
    p = argparse.ArgumentParser()
    sub = p.add_subparsers(dest="mode", required=True)
    s = sub.add_parser("segment")
    s.add_argument("variant", choices=VARIANTS)
    s.add_argument("part", type=int, choices=range(PARTS))
    s.add_argument("frames", type=Path)
    s.add_argument("output", type=Path)
    a = sub.add_parser("assemble")
    a.add_argument("parts", type=Path)
    a.add_argument("output", type=Path)
    a.add_argument("sha")
    v = sub.add_parser("verify")
    v.add_argument("media", type=Path)
    v.add_argument("sha")
    v.add_argument("--apk", type=Path)
    args = p.parse_args()
    {"segment": segment, "assemble": assemble, "verify": verify}[args.mode](args)


if __name__ == "__main__":
    main()
