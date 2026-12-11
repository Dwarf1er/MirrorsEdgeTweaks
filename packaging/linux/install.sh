#!/usr/bin/env bash
# Installs Mirror's Edge Tweaks' AppImage with an application menu entry and icon, updates it, or removes it.
#
# Usage:
#   install.sh                     download the latest release and install or update it
#   install.sh --from FILE         install or update from an AppImage you already downloaded
#   install.sh --dir DIR           install the AppImage in DIR instead of ~/Applications
#   install.sh --uninstall         remove the AppImage, menu entry and icon (settings are kept)
#
# Run it straight from GitHub with:
#   curl -fsSL https://raw.githubusercontent.com/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform/main/packaging/linux/install.sh | bash
set -euo pipefail

repo="Dwarf1er/MirrorsEdgeTweaks-CrossPlatform"
app_id="mirrors-edge-tweaks"
file_name="MirrorsEdgeTweaks-x86_64.AppImage"

install_dir="$HOME/Applications"
source_file=""
uninstall=false

data_home="${XDG_DATA_HOME:-$HOME/.local/share}"
desktop_file="$data_home/applications/$app_id.desktop"
icon_file="$data_home/icons/hicolor/256x256/apps/$app_id.png"

usage() {
    cat <<'USAGE'
Usage:
  install.sh                     download the latest release and install or update it
  install.sh --from FILE         install or update from an AppImage you already downloaded
  install.sh --dir DIR           install the AppImage in DIR instead of ~/Applications
  install.sh --uninstall         remove the AppImage, menu entry and icon (settings are kept)
USAGE
}

die() { echo "error: $*" >&2; exit 1; }
info() { echo "==> $*"; }

while [ $# -gt 0 ]; do
    case "$1" in
        --from) [ $# -ge 2 ] || die "--from needs a file"; source_file="$2"; shift 2 ;;
        --dir) [ $# -ge 2 ] || die "--dir needs a folder"; install_dir="$2"; shift 2 ;;
        --uninstall) uninstall=true; shift ;;
        -h|--help) usage; exit 0 ;;
        *) die "unknown option: $1 (see --help)" ;;
    esac
done

# The menu entry records where the AppImage lives, so an update or removal finds it even in a custom folder.
installed_path() {
    [ -f "$desktop_file" ] && sed -n 's/^TryExec=//p' "$desktop_file" | head -n 1
}

refresh_menus() {
    command -v update-desktop-database >/dev/null 2>&1 && update-desktop-database -q "$data_home/applications" 2>/dev/null || true
    command -v gtk-update-icon-cache >/dev/null 2>&1 && gtk-update-icon-cache -q -t "$data_home/icons/hicolor" 2>/dev/null || true
}

if $uninstall; then
    target="$(installed_path)"
    [ -n "$target" ] || target="$install_dir/$file_name"
    rm -f "$target" "$desktop_file" "$icon_file"
    refresh_menus
    info "Removed $target, its menu entry and icon."
    settings="$(dirname "$target")/metweaksconfig.ini"
    [ -f "$settings" ] && info "Your settings are still in $settings. Delete it to remove them too."
    exit 0
fi

[ "$(uname -m)" = "x86_64" ] || die "the AppImage is only built for x86_64, and this machine is $(uname -m)"

# An update keeps the AppImage where it was installed, so its settings file next to it stays in use.
if previous="$(installed_path)" && [ -n "$previous" ] && [ "$install_dir" = "$HOME/Applications" ]; then
    install_dir="$(dirname "$previous")"
fi
target="$install_dir/$file_name"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

if [ -z "$source_file" ]; then
    command -v curl >/dev/null 2>&1 || die "curl is needed to download the AppImage"
    info "Looking up the latest release of $repo..."
    # Pre-releases count too, and the newest release with an AppImage comes first.
    url="$(curl -fsSL "https://api.github.com/repos/$repo/releases?per_page=20" \
        | grep -o '"browser_download_url": *"[^"]*/'"$file_name"'"' \
        | head -n 1 | sed 's/.*"\(https[^"]*\)"$/\1/')" || true
    [ -n "$url" ] || die "no release of $repo has $file_name yet"
    info "Downloading $url"
    source_file="$work/$file_name"
    curl -fL --progress-bar -o "$source_file" "$url"
fi

[ -f "$source_file" ] || die "$source_file does not exist"

mkdir -p "$install_dir" "$(dirname "$desktop_file")" "$(dirname "$icon_file")"
# Writing beside the target and renaming it keeps a running copy intact and never leaves a half-written AppImage.
cp "$source_file" "$target.new"
chmod +x "$target.new"
mv -f "$target.new" "$target"

# The icon and menu entry come from inside the AppImage, which extracts them without needing FUSE.
info "Installing the menu entry and icon..."
(cd "$work" && "$target" --appimage-extract "$app_id.desktop" >/dev/null && "$target" --appimage-extract "$app_id.png" >/dev/null)
[ -f "$work/squashfs-root/$app_id.png" ] || die "the AppImage has no $app_id.png icon"
[ -f "$work/squashfs-root/$app_id.desktop" ] || die "the AppImage has no $app_id.desktop entry"

install -m 644 "$work/squashfs-root/$app_id.png" "$icon_file"
# The bundled entry runs the app by its name inside the AppImage, so it is pointed at the installed file instead.
sed -e "s|^Exec=.*|Exec=\"$target\"|" "$work/squashfs-root/$app_id.desktop" > "$desktop_file.new"
echo "TryExec=$target" >> "$desktop_file.new"
mv -f "$desktop_file.new" "$desktop_file"
chmod 644 "$desktop_file"

refresh_menus

info "Installed $target"
info "Mirror's Edge Tweaks is now in your application menu. Its settings are saved in $install_dir/metweaksconfig.ini."
