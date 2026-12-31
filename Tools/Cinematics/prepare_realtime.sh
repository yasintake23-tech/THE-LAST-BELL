#!/usr/bin/env bash
# Produce only real geometry, materials and sampled skeletal motion.
set -euo pipefail
cd "$(dirname "$0")/../.."
output="$(realpath -m "${1:-OpeningRuntimeInput}")"
temp="$(mktemp -d)"
trap 'rm -rf "$temp"' EXIT
mkdir -p "$output"
# Stamp includes the exact versioned inputs (including LFS object pointers).
stamp="$({ git ls-files -s -- Assets/Environment/External Assets/Characters/Protagonist Tools/Cinematics/assets_v03.json; sha256sum Tools/Cinematics/district.json Tools/Cinematics/district_nature.json Tools/Cinematics/district_street.json Tools/Cinematics/surfaces.json Tools/Cinematics/district_density.py Tools/Cinematics/environment_scene.py Tools/Cinematics/vehicle_models.py Tools/Cinematics/district_assets.py Tools/Cinematics/academy_glyphs.json Tools/Cinematics/build_opening.py Tools/Cinematics/export_realtime.py Tools/Cinematics/prepare_assets.py Tools/Cinematics/prepare_realtime.sh Tools/Cinematics/validate_realtime.py Tools/Cinematics/check_fbx_geometry.py; } | sha256sum | cut -d' ' -f1)"
if [[ -s "$output/source.sha" && "$(cat "$output/source.sha")" = "$stamp" ]]; then
  if python3 Tools/Cinematics/validate_realtime.py "$output"; then exit 0; fi
fi
rm -f "$output/source.sha"
python3 Tools/Cinematics/prepare_assets.py
# Each prepared asset is written atomically, so an interrupted run resumes instead of restarting.
district_pending() {
  python3 - <<'PY'
import json, pathlib
root = pathlib.Path('Tools/Cinematics')
keys = set()
for name in ('district.json', 'district_nature.json', 'district_street.json'):
    keys |= set(json.loads((root / name).read_text()))
cache = root / '.asset-cache'
print(' '.join(sorted(k for k in keys if not (cache / k / 'review.blend').exists())))
PY
}
for attempt in 1 2 3; do
  pending="$(district_pending)"
  if [[ -z "$pending" ]]; then
    break
  fi
  echo "District preparation attempt $attempt: $(wc -w <<< "$pending") assets"
  # shellcheck disable=SC2086
  if ! blender -b -t "$(nproc)" --python-exit-code 1 -P Tools/Cinematics/district_assets.py -- $pending; then
    echo "District preparation attempt $attempt stopped early; continuing with the remaining assets" >&2
  fi
done
pending="$(district_pending)"
if [[ -n "$pending" ]]; then
  echo "District assets could not be prepared: $pending" >&2
  exit 1
fi
for shot in room drive; do
  mkdir -p "$temp/$shot"
  rm -rf "$output/$shot"
  mkdir -p "$output/$shot"
  blender -b -t "$(nproc)" --python-exit-code 1 -P Tools/Cinematics/build_opening.py -- --shot "$shot" --out "$temp/$shot" --samples 4 --pack --unity
  blender -b "$temp/$shot/$shot.blend" -t "$(nproc)" --python-exit-code 1 -P Tools/Cinematics/export_realtime.py -- --shot "$shot" --out "$output/$shot"
  blender -b -t "$(nproc)" --python-exit-code 1 -P Tools/Cinematics/check_fbx_geometry.py -- "$output/$shot"
done
python3 Tools/Cinematics/validate_realtime.py "$output"
printf '%s\n' "$stamp" > "$output/source.sha"
