using System.Text.RegularExpressions;

namespace MirrorsEdgeTweaks.Helpers
{
    // Finds a Steam copy of Mirror's Edge from Steam's own records, so a first launch needs no folder selection.
    // steamapps/libraryfolders.vdf lists every library folder, and a library holds the game
    // when its steamapps folder has appmanifest_17410.acf, whose installdir names the game's folder.
    internal static class SteamLibraryLocator
    {
        private static readonly string ManifestFileName = $"appmanifest_{SteamInstallScriptPatcher.MirrorsEdgeAppId}.acf";

        // Current files give each library a "path" entry, and older ones list them as "1" "D:\\SteamLibrary".
        private static readonly Regex LibraryPathPattern =
            new(@"^\s*""(?:path|\d+)""\s+""((?:[^""\\]|\\.)+)""\s*$", RegexOptions.Multiline);

        private static readonly Regex InstallDirPattern =
            new(@"^\s*""installdir""\s+""((?:[^""\\]|\\.)+)""\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        // The folders a Steam client keeps its own steamapps folder in, per platform.
        public static IReadOnlyList<string> GetSteamRoots(string? windowsInstallPath, string homeDirectory)
        {
            if (OperatingSystem.IsWindows())
                return string.IsNullOrWhiteSpace(windowsInstallPath) ? Array.Empty<string>() : [windowsInstallPath];

            if (OperatingSystem.IsMacOS())
                return [Path.Combine(homeDirectory, "Library", "Application Support", "Steam")];

            return
            [
                Path.Combine(homeDirectory, ".local", "share", "Steam"),
                Path.Combine(homeDirectory, ".steam", "steam"),
                Path.Combine(homeDirectory, ".steam", "root"),
                Path.Combine(homeDirectory, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"),
                Path.Combine(homeDirectory, "snap", "steam", "common", ".local", "share", "Steam"),
            ];
        }

        // Returns the first installed copy, or null when no library holds the game.
        public static string? FindGameDirectory(IEnumerable<string> steamRoots)
        {
            foreach (string library in GetLibraries(steamRoots))
            {
                string steamApps = Path.Combine(library, "steamapps");
                string manifest = Path.Combine(steamApps, ManifestFileName);
                if (!File.Exists(manifest))
                    continue;

                string? installDir = ReadInstallDir(manifest);
                if (string.IsNullOrWhiteSpace(installDir))
                    continue;

                string gameDirectory = Path.Combine(steamApps, "common", installDir);
                if (Directory.Exists(gameDirectory))
                    return gameDirectory;
            }
            return null;
        }

        // Each Steam root is a library itself, and its libraryfolders.vdf lists the others.
        // Links such as ~/.steam/steam point at the same folder, so libraries are compared by their resolved path.
        private static IEnumerable<string> GetLibraries(IEnumerable<string> steamRoots)
        {
            var seen = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
            foreach (string root in steamRoots)
            {
                if (!Directory.Exists(root))
                    continue;

                var libraries = new List<string> { root };
                string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                try
                {
                    if (File.Exists(vdf))
                        libraries.AddRange(ReadLibraryPaths(File.ReadAllText(vdf)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // An unreadable list still leaves the root's own library.
                }

                foreach (string library in libraries)
                {
                    if (seen.Add(ResolvePath(library)))
                        yield return library;
                }
            }
        }

        internal static IReadOnlyList<string> ReadLibraryPaths(string vdfContent) =>
            LibraryPathPattern.Matches(vdfContent).Select(match => Unescape(match.Groups[1].Value)).ToList();

        private static string? ReadInstallDir(string manifestPath)
        {
            try
            {
                Match match = InstallDirPattern.Match(File.ReadAllText(manifestPath));
                return match.Success ? Unescape(match.Groups[1].Value) : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        // Steam's text files escape backslashes and quotes, as in "C:\\Program Files (x86)\\Steam".
        private static string Unescape(string value) =>
            Regex.Replace(value, @"\\(.)", match => match.Groups[1].Value);

        private static string ResolvePath(string path)
        {
            try
            {
                string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
                return new DirectoryInfo(full).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? full;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return path;
            }
        }
    }
}
