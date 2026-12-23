#!/usr/bin/env bash
# Encode only a complete motion sample, not a film from static stills.
set -euo pipefail
shot="${1:?room or drive}";dir="${2:?directory containing actual frames}";dest="${3:?output filename.mp4}"
[[ "$shot" == room || "$shot" == drive ]]
for ((i=0;i<54;i++)); do printf -v f '%s_%04d.png' "$shot" "$i";test -s "$dir/$f";done
python3 - "$shot" "$dir" <<'PYHASH'
import hashlib,sys
from pathlib import Path
shot,folder=sys.argv[1:]; hashes={hashlib.sha256((Path(folder)/f'{shot}_{i:04d}.png').read_bytes()).digest() for i in range(54)}
assert len(hashes)==54, f'Expected 54 distinct rendered files, got {len(hashes)}'
PYHASH
ffmpeg -nostdin -v error -y -framerate 15 -start_number 0 -i "$dir/${shot}_%04d.png" -frames:v 54 -c:v libx264 -crf 24 -preset fast -pix_fmt yuv420p -movflags +faststart -an "$dest"
python3 - "$dest" <<'PY'
import subprocess,json,sys
r=json.loads(subprocess.check_output(['ffprobe','-v','error','-count_frames','-show_streams','-select_streams','v:0','-of','json',sys.argv[1]]))['streams'][0]
assert r['nb_read_frames']=='54' and r['r_frame_rate']=='15/1' and abs(float(r['duration'])-3.6)<.02,r
print('54-frame, 3.6-second motion review encoded:',sys.argv[1])
PY
