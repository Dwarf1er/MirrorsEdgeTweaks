#!/usr/bin/env bash
# Packs a published linux-x64 single-file build into an AppImage.
# Usage: build-appimage.sh <published executable> <output AppImage>
set -euo pipefail

executable="$1"
output="$2"
here="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

appdir="$work/AppDir"
mkdir -p "$appdir/usr/bin" "$appdir/usr/share/applications" "$appdir/usr/share/icons/hicolor/256x256/apps"

install -m 755 "$executable" "$appdir/usr/bin/mirrors-edge-tweaks"
install -m 755 "$here/AppRun" "$appdir/AppRun"
install -m 644 "$here/mirrors-edge-tweaks.desktop" "$appdir/mirrors-edge-tweaks.desktop"
install -m 644 "$here/mirrors-edge-tweaks.desktop" "$appdir/usr/share/applications/mirrors-edge-tweaks.desktop"
install -m 644 "$here/mirrors-edge-tweaks.png" "$appdir/mirrors-edge-tweaks.png"
install -m 644 "$here/mirrors-edge-tweaks.png" "$appdir/usr/share/icons/hicolor/256x256/apps/mirrors-edge-tweaks.png"
ln -s mirrors-edge-tweaks.png "$appdir/.DirIcon"

# A pinned appimagetool release, checked against the SHA-256 that GitHub lists for it.
# APPIMAGETOOL can name an installed copy instead.
appimagetool_version="1.9.1"
appimagetool_sha256="ed4ce84f0d9caff66f50bcca6ff6f35aae54ce8135408b3fa33abfc3cb384eb0"

appimagetool="${APPIMAGETOOL:-}"
if [ -z "$appimagetool" ]; then
    appimagetool="$work/appimagetool"
    curl --fail --location --silent --show-error --output "$appimagetool" \
        "https://github.com/AppImage/appimagetool/releases/download/$appimagetool_version/appimagetool-x86_64.AppImage"
    echo "$appimagetool_sha256  $appimagetool" | sha256sum --check --quiet
    chmod +x "$appimagetool"
fi

# CI runners have no FUSE, so the tool runs from its extracted contents.
ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$appimagetool" --no-appstream "$appdir" "$output"
