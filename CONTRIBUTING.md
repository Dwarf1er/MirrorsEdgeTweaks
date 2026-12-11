# Contributing

This is the cross-platform build of [Mirror's Edge Tweaks](https://github.com/softsoundd/MirrorsEdgeTweaks).
Changes to the tweaks themselves belong upstream, and reach this build when it merges the next upstream release.
Changes here are about running on Linux and macOS, the Avalonia interface, and packaging.
Before changing an upstream file, read [FORK.md](FORK.md): the build is laid out so that upstream's files stay as upstream wrote them.

## Building

You need the .NET 10 SDK, or [mise](https://mise.jdx.dev/), which installs the SDK version pinned in `mise.toml`.
The build works on Windows, Linux and macOS. Visual Studio 2026 or JetBrains Rider are optional.

```bash
git clone https://github.com/Dwarf1er/MirrorsEdgeTweaks-CrossPlatform.git
cd MirrorsEdgeTweaks-CrossPlatform

dotnet build --configuration Release        # the app is in MirrorsEdgeTweaks/bin/Release/net10.0/
dotnet test --configuration Release
dotnet run --project MirrorsEdgeTweaks
```

With mise, the same steps are tasks:

```bash
mise run build          # restore and build
mise run test           # build and run the tests
mise run run            # start the app
mise run publish-linux  # self-contained linux-x64 build in publish/
mise run appimage       # pack that build into dist/MirrorsEdgeTweaks-x86_64.AppImage
mise run upstream       # merge upstream's latest release (see FORK.md)
```

CI builds with warnings as errors, so check with `dotnet build -warnaserror` before pushing.

## Tests that need the game's files

A few tests need the game's files, and are skipped without them. To run them, point `METWEAKS_GAME_EXES` at a folder of unmodified
`MirrorsEdge.exe` files from any supported version, `METWEAKS_TDGAME_PACKAGES` at a folder of unmodified `TdGame.u` files, and
`METWEAKS_GAME_DIR` at a game install with unmodified character packages (which the cinematic Faith model tests copy):

```bash
export METWEAKS_GAME_EXES="$HOME/Mirror's Edge executables"
export METWEAKS_TDGAME_PACKAGES="$HOME/Mirror's Edge TdGame packages"
export METWEAKS_GAME_DIR="$HOME/.local/share/Steam/steamapps/common/mirrors edge"
dotnet test --configuration Release --explicit only
```

## Releases

The [Build workflow](.github/workflows/build.yml) builds, tests and packages Windows, Linux and macOS builds on every push.
Pushing a version tag creates a draft release with all of them. Tags are named after the upstream release they build on,
with a counter for this build's own releases of it: `5.0.0-avalonia.1`, then `5.0.0-avalonia.2`, and `5.1.0-avalonia.1` after merging upstream's 5.1.0.

## Social preview

The repository's social preview is [`.github/assets/social-preview.png`](.github/assets/social-preview.png), rendered from the SVG beside it
with `rsvg-convert -w 1280 -h 640 social-preview.svg -o social-preview.png`. GitHub takes it from the repository's settings, under **Social preview**.
