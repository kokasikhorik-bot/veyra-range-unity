#!/usr/bin/env bash
set -euo pipefail
project_dir="$(cd "$(dirname "$0")/.." && pwd)"
player="$project_dir/Builds/Linux/VeyraRange.x86_64"
[[ -x "$player" ]] || { echo 'Build the Linux preview first.' >&2; exit 1; }
record_dir="${VEYRA_RECORD_DIR:-$(mktemp -d "$project_dir/Recordings.XXXXXX")}"
mkdir -p "$record_dir"
"$player" -force-glcore -screen-width 1280 -screen-height 720 -screen-fullscreen 0 \
  -logFile "$record_dir/player.log" --demo --capture "$record_dir/frames"
ffmpeg -y -framerate 30 -i "$record_dir/frames/%05d.png" \
  -c:v libx264 -crf 20 -pix_fmt yuv420p -movflags +faststart -an "$record_dir/VeyraRange-Unity.mp4"
ffmpeg -y -v error -ss 8.5 -i "$record_dir/VeyraRange-Unity.mp4" -frames:v 1 "$record_dir/VeyraRange-Unity.jpg"
echo "Video: $record_dir/VeyraRange-Unity.mp4"
