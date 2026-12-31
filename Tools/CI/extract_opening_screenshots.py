"""Copy real Unity PNGs from a validated Windows artifact without rebuilding."""
import io
import os
import re
import shutil
import struct
import tempfile
import urllib.error
import urllib.request
import zipfile
import json
from pathlib import Path

NAMES = tuple(
    f"RealtimeOpening_{shot}_{frame}.png"
    for shot, frames in (("room", ("0012", "0030", "0180", "0390", "0654", "mobile")),
                         ("drive", ("0030", "0150", "0300", "0450", "0600", "0708", "0810", "0897", "mobile")))
    for frame in frames
)

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None

class RangeFile(io.RawIOBase):
    """Seekable HTTP ZIP reader. Authentication stays on GitHub's API."""
    def __init__(self, url):
        self.url, self.pos = url, 0
        with urllib.request.urlopen(urllib.request.Request(url, headers={"Range": "bytes=0-0"}), timeout=60) as r:
            match = re.fullmatch(r"bytes 0-0/(\d+)", r.headers.get("Content-Range", ""))
            if r.status != 206 or not match:
                raise OSError("Remote artifact does not support byte ranges")
            self.size = int(match.group(1))
    def readable(self): return True
    def seekable(self): return True
    def tell(self): return self.pos
    def seek(self, offset, whence=0):
        self.pos = (0 if whence == 0 else self.pos if whence == 1 else self.size) + offset
        if self.pos < 0:
            raise OSError("Negative ZIP seek")
        return self.pos
    def read(self, n=-1):
        n = min(self.size-self.pos, n if n >= 0 else self.size)
        if n <= 0:
            return b""
        start, end = self.pos, self.pos+n-1
        with urllib.request.urlopen(urllib.request.Request(self.url, headers={"Range": f"bytes={start}-{end}"}), timeout=120) as r:
            if r.status != 206 or r.headers.get("Content-Range") != f"bytes {start}-{end}/{self.size}":
                raise OSError("Unexpected artifact range response")
            data = r.read(n+1)
        if len(data) != n:
            raise OSError("Incomplete artifact range")
        self.pos += n
        return data

def extract(z, output, frames=None, minimum=4):
    """Copy every matching Unity PNG; require real frames but tolerate older frame sets.

    The builder's frame list has changed over time, so a historical artifact must
    still be extractable while a run that produced no usable frame is still an error.
    """
    wanted = tuple(frames) if frames else NAMES
    output.mkdir(parents=True, exist_ok=True)
    infos = {}
    for info in z.infolist():
        name = Path(info.filename).name
        if info.filename.startswith("Logs/Screenshots/") and name in wanted:
            if name in infos:
                raise ValueError(f"Duplicate source screenshot: {name}")
            infos[name] = info
    missing = [name for name in wanted if name not in infos]
    if missing:
        print(f"note: this artifact does not carry {sorted(missing)}", flush=True)
    if len(infos) < minimum:
        raise ValueError(f"Unity capture missing: only {len(infos)} of the expected frames were found ({sorted(infos)})")
    for name in wanted:
        info = infos.get(name)
        if info is None:
            continue
        if not 1000 <= info.file_size <= 30*1024*1024:
            raise ValueError(f"Unexpected PNG size: {name}")
        data = z.read(info)
        if len(data) != info.file_size:
            raise ValueError(f"Truncated read for {name}: {len(data)} of {info.file_size} bytes")
        if data[:8] != b"\x89PNG\r\n\x1a\n" or data[12:16] != b"IHDR" or struct.unpack(">II", data[16:24]) != (1920, 1080):
            raise ValueError(f"Not a valid 1080p PNG header: {name}")
        # A header-only or zero-padded file passes the checks above. Require the
        # real chunk stream to terminate: an IEND chunk whose CRC matches, at the
        # very end of the file, with at least one IDAT before it.
        if b"IDAT" not in data:
            raise ValueError(f"PNG has no image data: {name}")
        if data[-12:] != b"\x00\x00\x00\x00IEND\xaeB`\x82":
            raise ValueError(f"PNG is not terminated by a valid IEND chunk: {name}")
        (output/name).write_bytes(data)
        print(f"Extracted original Unity screenshot {name} ({len(data)} bytes)", flush=True)

WINDOWS_WORKFLOW = "Windows PC Build & Validation"
PACKAGE_ARTIFACT = "THE-LAST-BELL-Windows-x64"

def main():
    repo=os.environ["GITHUB_REPOSITORY"]
    headers={"Authorization":"Bearer "+os.environ["GH_TOKEN"],"Accept":"application/vnd.github+json","X-GitHub-Api-Version":"2022-11-28"}
    base=f"https://api.github.com/repos/{repo}/actions"
    def api(path):
        with urllib.request.urlopen(urllib.request.Request(base+path,headers=headers),timeout=60) as r:
            return json.load(r)

    # Resolve a build whose capture times match this source instead of pinning an
    # artifact ID, which silently went stale when the builder's frame list changed.
    run_id=os.environ.get("SOURCE_RUN_ID","").strip()
    if run_id:
        run=api(f"/runs/{int(run_id)}")
    else:
        sha=os.environ.get("SOURCE_SHA","").strip() or os.environ.get("GITHUB_SHA","").strip()
        if not re.fullmatch(r"[a-f0-9]{40}",sha):
            raise ValueError("Invalid source commit")
        runs=api(f"/runs?head_sha={sha}&status=success&per_page=100")["workflow_runs"]
        found=[r for r in runs if r["name"]==WINDOWS_WORKFLOW]
        if not found:
            raise ValueError(f"No successful '{WINDOWS_WORKFLOW}' run for {sha}")
        run=found[0]
    run_id=run["id"]
    sha=run["head_sha"]
    expected=os.environ.get("SOURCE_SHA","").strip()
    if expected and expected!=sha:
        raise ValueError(f"Source commit mismatch: run {run_id} built {sha}, expected {expected}")

    artifact_id=os.environ.get("SOURCE_ARTIFACT_ID","").strip()
    if artifact_id:
        artifact=api(f"/artifacts/{int(artifact_id)}")
    else:
        arts=api(f"/runs/{run_id}/artifacts?per_page=100")["artifacts"]
        found=[a for a in arts if a["name"]==PACKAGE_ARTIFACT and not a["expired"]]
        if not found:
            raise ValueError(f"Run {run_id} has no live '{PACKAGE_ARTIFACT}' artifact")
        artifact=found[0]
    artifact_id=artifact["id"]
    if artifact["workflow_run"]["id"]!=run_id or artifact["name"]!=PACKAGE_ARTIFACT or artifact["expired"]:
        raise ValueError("Source artifact identity mismatch")
    req=urllib.request.Request(base+f"/artifacts/{artifact_id}/zip",headers=headers)
    try:
        with urllib.request.build_opener(NoRedirect).open(req,timeout=60) as response:
            raise ValueError("Expected GitHub artifact redirect")
    except urllib.error.HTTPError as err:
        if err.code not in (301,302,303,307,308):
            raise
        url=err.headers["Location"]
    if not url.startswith("https://"):
        raise ValueError("Artifact redirect must use HTTPS")
    output=Path("OpeningScreenshots")
    frames=[f.strip() for f in os.environ.get("SOURCE_FRAMES","").split(",") if f.strip()]
    minimum=int(os.environ.get("MIN_FRAMES","4"))
    try:
        with RangeFile(url) as remote, zipfile.ZipFile(remote) as archive:
            extract(archive,output,frames or None,minimum)
    except (OSError,zipfile.BadZipFile):
        print("Byte ranges unavailable; downloading source archive on runner.",flush=True)
        with tempfile.TemporaryFile() as tmp:
            with urllib.request.urlopen(url,timeout=180) as response:
                shutil.copyfileobj(response,tmp,1024*1024)
            tmp.seek(0)
            with zipfile.ZipFile(tmp) as archive:
                extract(archive,output,frames or None,minimum)
    (output/"SOURCE.txt").write_text(f"Original Unity 1920x1080 PNGs, no image generation or editing.\nCommit {sha}\nRun {run_id}\nArtifact {artifact_id}\n")

if __name__=="__main__":
    main()
