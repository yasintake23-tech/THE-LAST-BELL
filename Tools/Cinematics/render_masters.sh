#!/usr/bin/env bash
# Long offline production render, explicitly invoked. No generated voices/audio.
set -euo pipefail
if [[ "${TLB_OWNER_VISUAL_APPROVAL:-}" != "APPROVED" ]]; then
  echo "Full master blocked: review both comparison frames and motion preview clips with owner first." >&2; exit 2
fi
cd "$(dirname "$0")/../.."
ROOT="$PWD"
python3 Tools/Cinematics/prepare_assets.py
OUT="$(realpath -m "${1:?usage: render_masters.sh OUTPUT_DIR [CPU|CUDA|OPTIX|HIP|METAL|ONEAPI]}")"
DEVICE="${2:-CPU}"
BLENDER="${BLENDER:-blender}"
mkdir -p "$OUT/media"
for variant in room room_reduced drive; do
  args=(); shot=room; frames=1080; fade='fade=t=in:st=0:d=0.25,fade=t=out:st=34:d=2'
  name=OpeningRoom
  if [[ "$variant" == room_reduced ]]; then args+=(--reduced-flash); name=OpeningRoomReduced; fi
  if [[ "$variant" == drive ]]; then shot=drive; frames=900; name=OpeningDrive; fade='fade=t=out:st=29.5:d=0.5'; fi
  dir="$OUT/$variant"; mkdir -p "$dir"
  "$BLENDER" -b -P Tools/Cinematics/build_opening.py -- --shot "$shot" --out "$dir" --animation --resolution 1920 --samples "${TLB_SAMPLES:-96}" --device "$DEVICE" --pack "${args[@]}"
  # Never encode a partial timeline as a released film.
  for ((f=1; f<=frames; f++)); do printf -v png '%s_%04d.png' "$shot" "$f"; test -s "$dir/$png"; done
  ffmpeg -nostdin -y -framerate 30 -start_number 1 -i "$dir/${shot}_%04d.png" -frames:v "$frames" -vf "$fade" -c:v libx264 -preset slow -crf 18 -pix_fmt yuv420p -profile:v high -level:v 4.1 -movflags +faststart -an "$OUT/media/$name.mp4"
done
python3 Tools/Cinematics/validate_masters.py "$OUT/media"
echo "Masters validated, inspect picture and animation before installing into Assets/StreamingAssets/Cinematics."
