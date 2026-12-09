#!/usr/bin/env bash
# Packs a published macOS single-file build into an ad-hoc signed app bundle, zipped for download.
# Usage: build-app.sh <published executable> <version> <output zip>
# Runs on macOS, which provides sips, iconutil, codesign and ditto.
set -euo pipefail

executable="$1"
version="$2"
output="$3"
here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

app="$work/Mirror's Edge Tweaks.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"

install -m 755 "$executable" "$app/Contents/MacOS/MirrorsEdgeTweaks"
sed "s/@VERSION@/$version/g" "$here/Info.plist" > "$app/Contents/Info.plist"

# iconutil builds the .icns from an iconset of the sizes macOS asks for.
iconset="$work/AppIcon.iconset"
mkdir -p "$iconset"
source_icon="$here/../linux/mirrors-edge-tweaks.png"
for size in 16 32 128 256; do
    sips -z "$size" "$size" "$source_icon" --out "$iconset/icon_${size}x${size}.png" >/dev/null
    double=$((size * 2))
    sips -z "$double" "$double" "$source_icon" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil --convert icns --output "$app/Contents/Resources/AppIcon.icns" "$iconset"

# Apple Silicon only runs signed code. An ad-hoc signature satisfies that, though Gatekeeper still asks
# the user to confirm the first launch, because the app is not notarised.
codesign --force --deep --sign - "$app"

ditto -c -k --keepParent "$app" "$output"
