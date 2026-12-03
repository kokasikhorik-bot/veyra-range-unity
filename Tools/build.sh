#!/usr/bin/env bash
set -euo pipefail
project_dir="$(cd "$(dirname "$0")/.." && pwd)"
editor="${UNITY_EDITOR:-/workspace/tools/unity/Editor/Unity}"
mode="${1:-linux}"
case "$mode" in
  linux) method=VeyraBuild.Linux ;;
  ios) method=VeyraBuild.IOS ;;
  *) echo 'Usage: UNITY_EDITOR=/path/to/Unity Tools/build.sh linux|ios' >&2; exit 2 ;;
esac
mkdir -p "$project_dir/Validation"
"$editor" -batchmode -nographics -quit -projectPath "$project_dir" \
  -executeMethod "$method" -logFile "$project_dir/Validation/build-$mode.log"
