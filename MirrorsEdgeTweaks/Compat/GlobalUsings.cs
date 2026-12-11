// Fork: on Linux and macOS, System.Diagnostics.FileVersionInfo only reads .NET assemblies, so it finds no version in the game's files.
// This alias makes upstream's unqualified FileVersionInfo calls read the version resource with PeVersionInfo on every platform.
// An alias takes precedence over the type that "using System.Diagnostics;" imports (see Compat/README.md).
global using FileVersionInfo = MirrorsEdgeTweaks.Helpers.PeVersionInfo;
