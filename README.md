# Mirror's Edge Tweaks

A tool for modding, tweaking settings and providing game fixes for Mirror's Edge.

> This fork ports [softsoundd's Mirror's Edge Tweaks](https://github.com/softsoundd/MirrorsEdgeTweaks) from WPF to [Avalonia](https://avaloniaui.net/), so it also runs on **Linux** and **macOS**. The tweaks themselves are upstream's; see [Running on Linux](#running-on-linux) for what is different there.
>
> It is an unofficial version, not upstream's own: upstream stays on WPF for Windows, and its maintainer [welcomes alternatives for other platforms](https://github.com/softsoundd/MirrorsEdgeTweaks/issues/5). This fork merges every upstream release, and its versions are named after the release they build on, such as `5.0.0-avalonia.1` for the first build of upstream's 5.0.0.

![Version](https://img.shields.io/badge/version-5.0.0-blue.svg)
![.NET](https://img.shields.io/badge/.NET-10.0-purple.svg)
![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-lightgrey.svg)
![License](https://img.shields.io/badge/license-GPL--3.0-green.svg)

<img width="1280" height="720" alt="MET" src="https://github.com/user-attachments/assets/3c072b76-7266-4468-bda7-922386558c7c" />

&nbsp;

[![Ko-fi](https://img.shields.io/badge/support_me_on_ko--fi-F16061?style=for-the-badge&logo=kofi&logoColor=f5f5f5)](https://ko-fi.com/softsoundd)

If you like what I do and would like to support my work, please consider visiting my Ko-fi page.

## Features

**Game Tweaks**

- Developer console unlocker
- TdGame version selector
- Tweaks Scripts (custom UnrealScript package including cheats and trainer functions, Softimer, etc.)
- Command line argument unlocker
- Unlocked configs patch (a persistent alternative to [MEMLA](https://github.com/btbd/memla))
- Game language switcher
- OpenAL Soft audio upgrader + bespoke UE3 HRTF support
- Modding/developer-friendly patches (restored logging, multi-instance launching)

**Graphics Tweaks**

- Persistent FOV with additional viewmodel and input fixes
- Unlocked aspect ratios with HOR+/VERT+ scaling
- High-res UI fix for resolutions greater than 1080p
- Z-fighting fix (distant texture flickering removed)
- Highly configurable graphics settings
- DLSS, DLAA, XeSS and AMD FSR upscaling, DLSS and AMD FSR frame generation, NVIDIA Reflex, and HDR support
- PhysX SSE2 upgrade (PhysX 2.8.4 runtime with faster CPU physics, Alt+Tab freeze fix and framerate-independent cloth)
- Post-processing fixes ([Faithful Luma](https://softsoundd.github.io/posts/faithful-luma-overview/))
- Cinematic Faith model upgrade

**Other Tweaks**

- Custom keybind manager + speedrun macros
- Xbox/PS3 gamepad button prompt swapper
- Uniform mouse sensitivity, cm/360° converter
- Various other QoL

For further information and guides, refer to the [wiki](https://github.com/softsoundd/MirrorsEdgeTweaks/wiki).

## Requirements

- **OS**: Windows 10 or later, a 64-bit Linux distribution, or macOS 14 or later
- **.NET Runtime**: .NET 10.0 or later on Windows. The Linux and macOS builds include it.
- **Game**: Mirror's Edge (Steam, GOG, EA App/Xbox Game Pass for PC, Retail platforms). All versions supported (1.0.0.0 - 1.1.0.0 DLC)

## Setup

### Windows

1. Download `MirrorsEdgeTweaks-win-x64.zip` from the [Releases](../../releases) page
2. Extract the zip to a location of your choice
3. Run `Mirror's Edge Tweaks.exe`
4. Click **"Select Game Directory"** and navigate to your Mirror's Edge installation folder. Typical install locations:
   - Steam: `C:\Program Files (x86)\Steam\steamapps\common\mirrors edge`
   - GOG: `C:\Program Files (x86)\GOG Galaxy\Games\Mirror's Edge`
   - EA: `C:\Program Files\EA Games\Mirrors Edge`

### Linux

The quickest way is the install script. It downloads the latest AppImage to `~/Applications` and adds Mirror's Edge Tweaks to your application menu with its icon:

```bash
curl -fsSL https://raw.githubusercontent.com/Dwarf1er/MirrorsEdgeTweaks/main/packaging/linux/install.sh | bash
```

Run the same command again to update. To read the script before running it, download [`install.sh`](packaging/linux/install.sh) and run `bash install.sh`, which also takes:

- `--from FILE` to install an AppImage you already downloaded
- `--dir DIR` to keep the AppImage somewhere other than `~/Applications`
- `--uninstall` to remove the AppImage, menu entry and icon (your settings are kept)

To set it up by hand instead:

1. Download `MirrorsEdgeTweaks-x86_64.AppImage` from the [Releases](../../releases) page
   (or `MirrorsEdgeTweaks-linux-x64.tar.gz` if you prefer a plain executable)
2. Make it executable and run it:
   ```bash
   chmod +x MirrorsEdgeTweaks-x86_64.AppImage
   ./MirrorsEdgeTweaks-x86_64.AppImage
   ```
3. A Steam copy is found on the first launch. Otherwise, click **"Select Game Directory"** and choose your Mirror's Edge folder. For Steam this is usually
   `~/.local/share/Steam/steamapps/common/mirrors edge`, or `steamapps/common/mirrors edge` inside another Steam library, such as one on an SD card.
4. Run the game at least once before using Tweaks, so Proton creates the game's prefix and config files.

The AppImage saves its settings in `metweaksconfig.ini` next to the `.AppImage` file, and the plain executable next to itself, so keep it in a folder you can write to.

On a Steam Deck, run Tweaks from Desktop Mode.

### macOS

1. Download `MirrorsEdgeTweaks-osx-arm64.zip` (Apple Silicon) or `MirrorsEdgeTweaks-osx-x64.zip` (Intel) from the [Releases](../../releases) page
2. Unzip it and move `Mirror's Edge Tweaks.app` to Applications
3. The app is not notarised, so macOS blocks the first launch. Open **System Settings → Privacy & Security** and click **Open Anyway**, or run
   `xattr -dr com.apple.quarantine "/Applications/Mirror's Edge Tweaks.app"`
4. Select the game folder inside your CrossOver or Whisky bottle's `drive_c`

The app saves its settings in `~/Library/Application Support/MirrorsEdgeTweaks`.

## Running on Linux

Mirror's Edge has no native Linux version, so it runs in a Wine prefix, usually through Steam's Proton. Tweaks works with the game's files in that prefix.

**What Tweaks finds on its own**

- **The game folder (Steam):** on the first launch, Tweaks looks for Mirror's Edge in every Steam library, including Flatpak and Snap installs of Steam and libraries on other drives or SD cards.
- **Steam (Proton):** the game's user folder (`TdEngine.ini` and the other configs) in the prefix at
  `steamapps/compatdata/17410/pfx/drive_c/users/steamuser/Documents/EA Games/Mirror's Edge/TdGame`.
- **Lutris, Heroic, Bottles, plain Wine, CrossOver and Whisky:** when the game is installed inside the prefix's `drive_c`, Tweaks finds the prefix and its user folder from the game folder.
- **Game language:** Tweaks reads and writes the language setting in the prefix's registry (`system.reg`).

If Tweaks shows **User Folder: Not Found**, click it and select the `TdGame` folder yourself. It is the folder that contains `Config/TdEngine.ini`.

**Launching the game**

- **Steam:** **Launch Game** asks Steam to start Mirror's Edge, so your Proton version and launch options apply. It needs the `steam` command, from a native or Flatpak install of Steam.
- **A game in the default `~/.wine` prefix:** Tweaks starts it with your system Wine.
- **CrossOver and Whisky:** Tweaks starts it with that app's Wine.
- **Lutris, Heroic and Bottles:** start the game from that program. Tweaks does not start their prefixes itself, because running a prefix with a different Wine version makes Wine update the prefix, which can undo files those programs install, such as DXVK.

**Good to know**

- Close the game and wait a few seconds before changing the game language. Wine saves its registry when the prefix stops, and would undo a change made while it still runs.
- Tweaks does not offer NVIDIA's PhysX System Software on Linux. GPU PhysX for this 32-bit game does not run through Wine, so the PhysX SSE2 upgrade runs physics on the CPU.
- The resolution list offers common sizes that fit your screens, because Wayland does not list a display's modes.

**Troubleshooting**

- **The mouse stops partway across the screen, or clicks land in the wrong place** (common with several monitors on Wayland compositors such as Hyprland): run the game in [gamescope](https://github.com/ValveSoftware/gamescope) by setting its Steam launch options to
  `gamescope -W 1920 -H 1080 -f -- %command%`, with your own resolution.
- **No sound:** try another **Audio Backend** in Game Tweaks.

Report Linux problems in this fork's [issues](../../issues).

## Building from Source

### Prerequisites
- .NET 10.0 SDK, or [mise](https://mise.jdx.dev/), which installs the pinned SDK from `mise.toml`
- Windows, Linux or macOS
- Visual Studio 2026 or later, or JetBrains Rider (optional)

### Build Steps
```bash
# Clone the repository
git clone https://github.com/Dwarf1er/MirrorsEdgeTweaks.git
cd MirrorsEdgeTweaks

# Restore NuGet packages
dotnet restore

# Build the solution
dotnet build --configuration Release

# Run the tests
dotnet test --configuration Release

# The executable will be in: MirrorsEdgeTweaks/bin/Release/net10.0/

# Publish the single-file Windows executable, Mirror's Edge Tweaks.exe
dotnet publish MirrorsEdgeTweaks/MirrorsEdgeTweaks.csproj -p:PublishProfile=FolderProfile

# The published executable will be in: MirrorsEdgeTweaks/bin/Release/net10.0/publish/win-x64/
```

With mise, the same steps are tasks:

```bash
mise run build          # restore and build
mise run test           # build and run the tests
mise run run            # start the app
mise run publish-linux  # self-contained linux-x64 build in publish/
mise run appimage       # pack that build into dist/MirrorsEdgeTweaks-x86_64.AppImage
```

The [CI workflow](.github/workflows/build.yml) builds, tests and packages Windows, Linux and macOS builds on every push, and pushing a version tag such as `5.0.0-avalonia.1` creates a draft release with all of them.

This fork merges every upstream release. [FORK.md](FORK.md) explains how, and how the fork is laid out so those merges stay clean.

Note that a few tests need the game's files, though these are optional. To run them, point `METWEAKS_GAME_EXES` at a folder of unmodified `MirrorsEdge.exe` files from any supported version, `METWEAKS_TDGAME_PACKAGES` at a folder of unmodified `TdGame.u` files, and `METWEAKS_GAME_DIR` at a game install with unmodified character packages (which the cinematic Faith model tests copy). For example:

```powershell
$env:METWEAKS_GAME_EXES = "D:\Mirror's Edge executables"
$env:METWEAKS_TDGAME_PACKAGES = "D:\Mirror's Edge TdGame packages"
$env:METWEAKS_GAME_DIR = "C:\Program Files (x86)\Steam\steamapps\common\mirrors edge"
dotnet test --configuration Release --explicit only
```

## Acknowledgments

### Third party software / libraries
- **[UELib](https://github.com/EliotVU/Unreal-Library)** by Eliot van Uytfanghe (EliotVU) - Unreal Engine package reading
- **[LZO](http://www.oberhumer.com/opensource/lzo/)** by Markus F. X. J. Oberhumer - Unreal Engine package compression format which Tweaks reads with its own decoder
- **[OpenAL Soft](https://github.com/kcat/openal-soft)** by Chris Robinson (kcat) - Audio backend upgrade
- **[DXVK](https://github.com/doitsujin/dxvk)** by Philip Rebohle (doitsujin) - Provides the 32-bit float depth for the Z-fighting fix
- **[RTX Remix](https://github.com/NVIDIAGameWorks/dxvk-remix)** by NVIDIA, through the [dxvk-remix-mirrorsedge](https://github.com/softsoundd/dxvk-remix-mirrorsedge/tree/mirrors-edge-ngx) fork - Passes the game's rendering through to DLSS, frame generation, XeSS, AMD FSR, and is made HDR compatible
- **Mirror's Edge PhysX SSE2 Upgrade**, with the **NVIDIA PhysX SDK 2.8.4** runtime by NVIDIA - Runs the game on PhysX 2.8.4 for faster physics and frame rate fixes
- **[CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)** by the .NET Foundation - MVVM framework
- **[Microsoft.Extensions.DependencyInjection](https://github.com/dotnet/runtime)** by Microsoft - Dependency injection container
- **[Avalonia](https://github.com/AvaloniaUI/Avalonia)** by AvaloniaUI - Cross-platform UI framework
- **[Material.Avalonia](https://github.com/AvaloniaCommunity/Material.Avalonia)** by the Avalonia Community - Material Design theme and controls
- **[Material.Icons.Avalonia](https://github.com/AvaloniaUtils/Material.Icons.Avalonia)** by SKProCH - Material Design icons
- **[DialogHost.Avalonia](https://github.com/AvaloniaUtils/DialogHost.Avalonia)** by AvaloniaUtils - In-window dialogs

Licensing details for each component are listed in [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).

### Inspiration and thanks
- EA DICE for creating Mirror's Edge
- The Mirror's Edge community for your continued support and encouragement
- **[UE Viewer](https://github.com/gildor2/UEViewer)** by Konstantin Nosov (Gildor) - Conceptual inspiration for Unreal Engine package decompression

## Changelog

Refer to [CHANGELOG](CHANGELOG.md) for changes.
