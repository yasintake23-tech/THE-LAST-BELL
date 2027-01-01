#!/usr/bin/env python3
"""Fast APK only: verify and restore independently keyed authoring checkpoints.
The cache stores outputs, never a previously built APK or signing configuration.
"""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

ROOT = Path.cwd()
CACHE = ROOT / "Library/TLBFastCheckpoint"
KEYS = ROOT / ".tlb-fast-inputs"
GEN = ROOT / "Assets/GeneratedOpening"
PREFABS = GEN / "Resources/GeneratedOpening"
LEGACY_BUILDER = "de2c90b4fcd026bfa07d9123aff9860ebfb58870"

def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)

def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()

def digest(items):
    h = hashlib.sha256()
    for item in items:
        h.update(item if isinstance(item, bytes) else str(item).encode())
        h.update(b"\0")
    return h.hexdigest()

def read(path):
    return path.read_text().strip() if path.is_file() else ""

def write(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_name(path.name + ".tmp")
    tmp.write_text(value)
    os.replace(tmp, path)

def safe_asset(name):
    p = Path(name)
    if p.is_absolute() or ".." in p.parts or not p.parts or p.parts[0] != "Assets":
        raise ValueError("Invalid checkpoint path: " + name)
    if p.parts[:2] == ("Assets", "GeneratedOpening") or name == "Assets/GeneratedOpening.meta" or name in (
        "Assets/Editor/FastAndroidBuild.cs", "Assets/Editor/FastAndroidBuild.cs.meta"):
        raise ValueError("Non-setup asset: " + name)
    full = ROOT / p
    if not full.resolve().is_relative_to(ROOT.resolve() / "Assets") or full.is_symlink():
        raise ValueError("Symlink/escape in checkpoint")
    return full

def shot_key(shot):
    # An actual source content fingerprint, not the global Blender bundle stamp.
    source = ROOT / "OpeningRuntimeInput" / shot
    parts = [b"fast-opening-checkpoint-v1", git("ls-files", "-s", "--",
             "Assets/Editor/RealtimeOpeningBuilder.cs", "Assets/Editor/Chapter1EnvironmentBuilder*.cs",
             "Assets/Scripts/Cinematics", "Assets/Resources", "ProjectSettings/ProjectSettings.asset",
             "ProjectSettings/ProjectVersion.txt", "Packages/manifest.json")]
    if shot == "drive":
        parts.append(git("ls-files", "-s", "--", "Assets/Environment/External/Opening/approaching_storm_2k.hdr*"))
    for f in sorted(source.rglob("*")):
        if f.is_file():
            parts.extend((f.relative_to(source).as_posix(), sha(f)))
    return digest(parts)

def setup_key():
    # Animation and chapter modify the same scene/registry, so reuse this group
    # atomically. Include tracked inputs conservatively; never restore upon mismatch.
    entries = git("ls-files", "-s", "--", "Assets", "Packages", "ProjectSettings").splitlines()
    entries = [e for e in entries if not e.endswith(b"\tAssets/Editor/RealtimeOpeningBuilder.cs")]
    return digest([b"fast-setup-overlay-v1", *entries])

def legacy_stamp():
    # Migration only for the known output-equivalent builder in #216. New
    # checkpoint logic doesn't alter that version's serialized art.
    try:
        old = git("show", LEGACY_BUILDER + ":Assets/Editor/RealtimeOpeningBuilder.cs")
    except subprocess.CalledProcessError:
        return ""
    builder = hashlib.sha256(old).hexdigest()
    chapter = sorted((ROOT / "Assets/Editor").glob("Chapter1EnvironmentBuilder*.cs"))
    lines = [builder + "  Assets/Editor/RealtimeOpeningBuilder.cs\n"]
    lines.extend(sha(p) + "  " + p.relative_to(ROOT).as_posix() + "\n" for p in chapter)
    data = (ROOT / "OpeningRuntimeInput/source.sha").read_bytes() + "".join(lines).encode()
    return hashlib.sha256(data).hexdigest()

def remove_shot(shot):
    dst = GEN / shot
    if dst.is_dir():
        shutil.rmtree(dst)
    for p in (dst.with_suffix(".meta"), PREFABS / (shot.title() + ".prefab"),
              PREFABS / (shot.title() + ".prefab.meta"), CACHE / (shot + ".stamp")):
        p.unlink(missing_ok=True)
    (GEN / "input.stamp").unlink(missing_ok=True)

def restore_setup(key):
    overlay = CACHE / "setup"
    manifest_path = overlay / "manifest.json"
    if not manifest_path.is_file():
        return False
    try:
        manifest = json.loads(manifest_path.read_text())
        if manifest["key"] != key:
            return False
        entries = manifest["files"]
        # Validate the entire package before applying any changes.
        for name, expected in entries.items():
            safe_asset(name)
            src = overlay / "files" / name
            if expected is not None and (not src.is_file() or sha(src) != expected):
                raise ValueError("Checkpoint content mismatch: " + name)
    except (KeyError, ValueError, OSError, TypeError) as e:
        print("FAST CHECKPOINT REJECT setup:", e)
        return False
    # If application fails, stop rather than build partially applied assets.
    for name, expected in entries.items():
        dst = safe_asset(name)
        if expected is None:
            dst.unlink(missing_ok=True)
        else:
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(overlay / "files" / name, dst)
    print("FAST CHECKPOINT HIT setup:", len(entries), "asset outputs")
    return True

def prepare():
    KEYS.mkdir(exist_ok=True)
    CACHE.mkdir(parents=True, exist_ok=True)
    key = setup_key()
    write(KEYS / "setup.key", key)
    (KEYS / "setup-restored").unlink(missing_ok=True)
    if restore_setup(key):
        write(KEYS / "setup-restored", key)
    else:
        print("FAST CHECKPOINT MISS setup")
    old_stamp = read(ROOT / ".ci-opening-cache-stamp")
    # A prior full successful authoring stamp plus identical entire source is
    # enough to migrate #216's cached opening, not an arbitrary older result.
    legacy_ok = (bool(old_stamp) and old_stamp == legacy_stamp() and
                 read(GEN / "input.stamp") == read(ROOT / "OpeningRuntimeInput/source.sha") and
                 bool(read(GEN / "input.stamp")))
    for shot in ("room", "drive"):
        key = shot_key(shot)
        write(KEYS / (shot + ".key"), key)
        prefab = PREFABS / (shot.title() + ".prefab")
        if legacy_ok and prefab.is_file() and (GEN / shot).is_dir():
            write(CACHE / (shot + ".stamp"), key)
            print("FAST CHECKPOINT MIGRATED", shot)
        if read(CACHE / (shot + ".stamp")) == key and prefab.is_file() and (GEN / shot).is_dir():
            print("FAST CHECKPOINT HIT", shot)
        else:
            remove_shot(shot)
            print("FAST CHECKPOINT MISS", shot)
    # The regular release gate still recognizes the global stamp written by Unity.
    # Do not accept it as a substitute for per-shot keys on subsequent Fast runs.
    (ROOT / ".ci-opening-cache-stamp").unlink(missing_ok=True)

def capture(token):
    key = read(KEYS / "setup.key")
    marker = read(ROOT / "Logs/ci-fast-setup-complete.txt")
    if not key or marker != token + "|" + key:
        print("No completed current-run setup checkpoint to capture")
        return
    if read(KEYS / "setup-restored") == key:
        print("Existing verified setup checkpoint retained")
        return
    changed = git("diff", "--name-only", "--no-renames", "-z", "HEAD", "--", "Assets").split(b"\0")
    untracked = git("ls-files", "--others", "--exclude-standard", "-z", "--", "Assets").split(b"\0")
    CACHE.mkdir(parents=True, exist_ok=True)
    tmp = Path(tempfile.mkdtemp(prefix="setup-new-", dir=CACHE))
    files = {}
    try:
        for name in sorted({os.fsdecode(p) for p in changed + untracked if p}):
            if name in ("Assets/Editor/FastAndroidBuild.cs", "Assets/Editor/FastAndroidBuild.cs.meta"):
                continue
            if name.startswith("Assets/GeneratedOpening/") or name == "Assets/GeneratedOpening.meta":
                continue
            src = safe_asset(name)
            if not src.exists():
                files[name] = None
                continue
            if not src.is_file():
                raise ValueError("Non-file in setup output: " + name)
            dst = tmp / "files" / name
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(src, dst)
            files[name] = sha(dst)
        write(tmp / "manifest.json", json.dumps({"key": key, "files": files}, sort_keys=True))
        target = CACHE / "setup"
        if target.exists():
            shutil.rmtree(target)
        os.replace(tmp, target)
        print("FAST CHECKPOINT SAVED setup:", len(files), "asset outputs")
    finally:
        if tmp.exists():
            shutil.rmtree(tmp)

if __name__ == "__main__":
    if sys.argv[1] == "prepare":
        prepare()
    elif sys.argv[1] == "capture":
        capture(sys.argv[2])
    else:
        raise SystemExit("Usage: fast_checkpoint.py prepare | capture TOKEN")
