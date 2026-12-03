#!/usr/bin/env bash
# Run on macOS, after Tools/build.sh ios exports the Unity Xcode project.
set -euo pipefail
project_dir="$(cd "$(dirname "$0")/.." && pwd)"
if [[ "$(uname -s)" != Darwin ]]; then echo 'macOS and Xcode are required.' >&2; exit 1; fi
command -v xcodebuild >/dev/null
xcode_project="$project_dir/Builds/iOS/Unity-iPhone.xcodeproj"
[[ -d "$xcode_project" ]] || { echo 'Export the Unity iOS Xcode project first.' >&2; exit 1; }
archive_dir="$project_dir/Builds/VeyraRange.xcarchive"
xcodebuild -project "$xcode_project" -scheme Unity-iPhone -configuration Release \
  -sdk iphoneos -destination 'generic/platform=iOS' -archivePath "$archive_dir" \
  archive CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY=''
app_dir="$(find "$archive_dir/Products/Applications" -maxdepth 1 -name '*.app' -type d -print -quit)"
[[ -n "$app_dir" ]] || { echo 'No .app produced by Xcode.' >&2; exit 1; }
package_dir="$(mktemp -d "$project_dir/Builds/ipa-stage.XXXXXX")"
trap 'rm -rf "$package_dir"' EXIT
mkdir -p "$package_dir/Payload"
ditto "$app_dir" "$package_dir/Payload/$(basename "$app_dir")"
(cd "$package_dir" && ditto -c -k --sequesterRsrc --keepParent Payload "$project_dir/Builds/VeyraRange-unsigned.ipa")
echo "Unsigned package: $project_dir/Builds/VeyraRange-unsigned.ipa"
echo 'This unsigned package needs valid signing before installation on an ordinary iPhone.'
