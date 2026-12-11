<div align="center">

# Mirror's Edge Tweaks
##### Mods, tweaks and fixes for Mirror's Edge, on Linux, Steam Deck and macOS too

<img alt="Mirror's Edge Tweaks logo" height="140" src="packaging/linux/mirrors-edge-tweaks.png" />

![License](https://img.shields.io/github/license/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform?style=for-the-badge)
![Issues](https://img.shields.io/github/issues/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform?style=for-the-badge)
![PRs](https://img.shields.io/github/issues-pr/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform?style=for-the-badge)
![Stars](https://img.shields.io/github/stars/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform?style=for-the-badge)
![Release](https://img.shields.io/github/v/release/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform?include_prereleases&style=for-the-badge)

</div>

[Mirror's Edge Tweaks](https://github.com/softsoundd/MirrorsEdgeTweaks) by softsoundd is a tool for modding, tweaking settings and fixing Mirror's Edge.
This build brings it to **Linux**, including the **Steam Deck**, and **macOS**, with the same tweaks. It works with the game where it actually runs on those systems:
in Steam's Proton, or another Wine prefix.

> [!NOTE]
> This is an unofficial build. Upstream stays a Windows app, and its maintainer [welcomes alternatives for other platforms](https://github.com/softsoundd/MirrorsEdgeTweaks/issues/5).
> Every upstream release is merged here, and this build's versions are named after the release they build on, such as `5.0.0-avalonia.1`.
> It runs on Windows too, but on Windows the [official app](https://github.com/softsoundd/MirrorsEdgeTweaks/releases) gets new releases first.

<p align="center">
  <img alt="The Game Tweaks tab on Linux, with the mods and patches and whether each is installed" width="400" src=".github/assets/screenshots/game-tweaks.png" />
  <img alt="The Graphics Tweaks tab on Linux, with the field of view, renderer and resolution settings" width="400" src=".github/assets/screenshots/graphics-tweaks.png" />
</p>

## Table of Contents

<!-- mtoc-start -->

* [Download](#download)
* [Features](#features)
* [Setup](#setup)
  * [Linux](#linux)
  * [macOS](#macos)
  * [Windows](#windows)
* [On Linux and macOS](#on-linux-and-macos)
* [Reporting problems](#reporting-problems)
* [Development](#development)
* [Acknowledgements](#acknowledgements)
* [License](#license)

<!-- mtoc-end -->

## Download

Get the latest build from the [Releases](../../releases/latest) page.

| System | Download | Notes |
| --- | --- | --- |
| Linux, Steam Deck | `MirrorsEdgeTweaks-x86_64.AppImage` | Or use the [install script](#linux). `MirrorsEdgeTweaks-linux-x64.tar.gz` is a plain executable. |
| macOS, Apple Silicon | `MirrorsEdgeTweaks-osx-arm64.zip` | macOS 14 or later. |
| macOS, Intel | `MirrorsEdgeTweaks-osx-x64.zip` | macOS 14 or later. |
| Windows | `MirrorsEdgeTweaks-win-x64.zip` | Windows 10 or later, with the [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). |

The Linux and macOS builds include .NET, so they need nothing else.
Every version of Mirror's Edge is supported (1.0.0.0 to the 1.1.0.0 DLC version), from Steam, GOG, the EA app, Xbox Game Pass for PC and retail discs.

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

Upstream's [wiki](https://github.com/softsoundd/MirrorsEdgeTweaks/wiki) explains each tweak, and applies to this build too.

## Setup

### Linux

Run the game once first, so Proton creates its prefix and config files. Then install Tweaks with the install script.
It downloads the latest AppImage to `~/Applications` and adds Mirror's Edge Tweaks to your application menu:

```bash
curl -fsSL https://raw.githubusercontent.com/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform/main/packaging/linux/install.sh | bash
```

Run the same command again to update. On a Steam Deck, run it and Tweaks from Desktop Mode.

A Steam copy of the game is found on the first launch. Otherwise, click **Select Game Directory** and choose your Mirror's Edge folder:
for Steam it is `steamapps/common/mirrors edge` inside your Steam library, such as `~/.local/share/Steam/steamapps/common/mirrors edge`.

<details>
<summary>Install script options, and installing by hand</summary>

To read the script before running it, download [`install.sh`](packaging/linux/install.sh) and run `bash install.sh`, which also takes:

- `--from FILE` to install an AppImage you already downloaded
- `--dir DIR` to keep the AppImage somewhere other than `~/Applications`
- `--uninstall` to remove the AppImage, menu entry and icon (your settings are kept)

To set it up by hand instead, download `MirrorsEdgeTweaks-x86_64.AppImage`, then make it executable and run it:

```bash
chmod +x MirrorsEdgeTweaks-x86_64.AppImage
./MirrorsEdgeTweaks-x86_64.AppImage
```

The AppImage saves its settings in `metweaksconfig.ini` next to the `.AppImage` file, and the plain executable next to itself, so keep it in a folder you can write to.

</details>

### macOS

1. Download the zip for your Mac, unzip it and move `Mirror's Edge Tweaks.app` to Applications.
2. The app is not notarised, so macOS blocks the first launch. Open **System Settings → Privacy & Security** and click **Open Anyway**, or run
   `xattr -dr com.apple.quarantine "/Applications/Mirror's Edge Tweaks.app"`.
3. Select the game folder inside your CrossOver or Whisky bottle's `drive_c`.

The app saves its settings in `~/Library/Application Support/MirrorsEdgeTweaks`.

### Windows

1. Download `MirrorsEdgeTweaks-win-x64.zip`, extract it, and run `Mirror's Edge Tweaks.exe`.
2. Click **Select Game Directory** and choose your Mirror's Edge folder, such as:
   - Steam: `C:\Program Files (x86)\Steam\steamapps\common\mirrors edge`
   - GOG: `C:\Program Files (x86)\GOG Galaxy\Games\Mirror's Edge`
   - EA: `C:\Program Files\EA Games\Mirrors Edge`

## On Linux and macOS

Mirror's Edge has no native Linux or macOS version, so it runs in a Wine prefix, usually through Steam's Proton. Tweaks works with the game's files in that prefix.

<details>
<summary>What Tweaks finds on its own</summary>

- **The game folder (Steam):** on the first launch, Tweaks looks for Mirror's Edge in every Steam library, including Flatpak and Snap installs of Steam and libraries on other drives or SD cards.
- **Steam (Proton):** the game's user folder (`TdEngine.ini` and the other configs) in the prefix at
  `steamapps/compatdata/17410/pfx/drive_c/users/steamuser/Documents/EA Games/Mirror's Edge/TdGame`.
- **Lutris, Heroic, Bottles, plain Wine, CrossOver and Whisky:** when the game is installed inside the prefix's `drive_c`, Tweaks finds the prefix and its user folder from the game folder.
- **Game language:** Tweaks reads and writes the language setting in the prefix's registry (`system.reg`).

If Tweaks shows **User Folder: Not Found**, click it and select the `TdGame` folder yourself. It is the folder that contains `Config/TdEngine.ini`.

</details>

<details>
<summary>Launching the game</summary>

- **Steam:** **Launch Game** asks Steam to start Mirror's Edge, so your Proton version and launch options apply. It needs the `steam` command, from a native or Flatpak install of Steam.
- **A game in the default `~/.wine` prefix:** Tweaks starts it with your system Wine.
- **CrossOver and Whisky:** Tweaks starts it with that app's Wine.
- **Lutris, Heroic and Bottles:** start the game from that program. Tweaks does not start their prefixes itself, because running a prefix with a different Wine version makes Wine update the prefix, which can undo files those programs install, such as DXVK.

</details>

<details>
<summary>Good to know</summary>

- Close the game and wait a few seconds before changing the game language. Wine saves its registry when the prefix stops, and would undo a change made while it still runs.
- Tweaks does not offer NVIDIA's PhysX System Software outside Windows. GPU PhysX for this 32-bit game does not run through Wine, so the PhysX SSE2 upgrade runs physics on the CPU.
- The resolution list offers common sizes that fit your screens, because Wayland does not list a display's modes.

</details>

<details>
<summary>Troubleshooting</summary>

- **The mouse stops partway across the screen, or clicks land in the wrong place** (common with several monitors on Wayland compositors such as Hyprland): run the game in [gamescope](https://github.com/ValveSoftware/gamescope) by setting its Steam launch options to
  `gamescope -W 1920 -H 1080 -f -- %command%`, with your own resolution.
- **No sound:** try another **Audio Backend** in Game Tweaks.

</details>

## Reporting problems

- **Something that only happens on Linux or macOS, or only in this build:** open an issue [here](../../issues).
- **A tweak that misbehaves on Windows in the official app too:** report it [upstream](https://github.com/softsoundd/MirrorsEdgeTweaks/issues).

## Development

* [CHANGELOG](CHANGELOG.md): upstream's changes, release by release.
* [CONTRIBUTING](CONTRIBUTING.md): building, testing and releasing this build.
* [FORK.md](FORK.md): how this build follows upstream.

## Acknowledgements

Mirror's Edge Tweaks is made by **softsoundd**. If it improves your game, consider supporting their work on Ko-fi:

[![Ko-fi](https://img.shields.io/badge/support_softsoundd_on_ko--fi-F16061?style=for-the-badge&logo=kofi&logoColor=f5f5f5)](https://ko-fi.com/softsoundd)

**Third-party software and libraries**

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

Licensing details for each component are in [THIRD-PARTY-NOTICES](THIRD-PARTY-NOTICES.md).

**Inspiration and thanks**

- EA DICE for creating Mirror's Edge
- The Mirror's Edge community for your continued support and encouragement
- **[UE Viewer](https://github.com/gildor2/UEViewer)** by Konstantin Nosov (Gildor) - Conceptual inspiration for Unreal Engine package decompression

## License

This software is licensed under the [GPL-3.0 license](LICENSE).
