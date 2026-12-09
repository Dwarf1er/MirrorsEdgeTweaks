namespace MirrorsEdgeTweaks.Helpers
{
    // A Wine prefix that Mirror's Edge runs in outside Windows: Steam's Proton prefix, or any prefix
    // whose drive_c holds the game, such as the ones Lutris, Heroic, Bottles, CrossOver and Whisky create.
    internal sealed class WinePrefix
    {
        // Mirror's Edge's Steam app ID, which names its Proton prefix under steamapps/compatdata.
        internal const string SteamAppId = "17410";

        // Proton runs every game as this Windows user.
        internal const string ProtonUserName = "steamuser";

        private static readonly string[] TdGameFolderParts = { "Documents", "EA Games", "Mirror's Edge", "TdGame" };

        // The folder that holds drive_c and the registry files.
        public string Path { get; }

        // The Windows user the game runs as, whose Documents folder holds the game's user folder.
        public string UserName { get; }

        public string DriveC => System.IO.Path.Combine(Path, "drive_c");
        public string SystemRegistryPath => System.IO.Path.Combine(Path, "system.reg");

        // A 64-bit prefix runs the 32-bit game with WOW64, which keeps 32-bit system DLLs in syswow64.
        public bool IsWow64 => Directory.Exists(System.IO.Path.Combine(DriveC, "windows", "syswow64"));

        public string System32BitDirectory =>
            System.IO.Path.Combine(DriveC, "windows", IsWow64 ? "syswow64" : "system32");

        public string TdGamePath =>
            System.IO.Path.Combine([DriveC, "users", UserName, .. TdGameFolderParts]);

        // Steam's Proton prefix, which only Steam should start.
        public bool IsProton { get; }

        private WinePrefix(string path, string userName, bool isProton = false)
        {
            Path = path;
            UserName = userName;
            IsProton = isProton;
        }

        // Returns null when the game is not in a Steam library with a Proton prefix, nor inside a prefix's drive_c.
        public static WinePrefix? Find(string? gameDirectoryPath)
        {
            if (string.IsNullOrWhiteSpace(gameDirectoryPath))
                return null;

            DirectoryInfo game;
            try
            {
                game = new DirectoryInfo(System.IO.Path.TrimEndingDirectorySeparator(gameDirectoryPath.Trim()));
            }
            catch (Exception ex) when (ex is ArgumentException or PathTooLongException or NotSupportedException)
            {
                return null;
            }

            return FindProtonPrefix(game) ?? FindEnclosingPrefix(game);
        }

        // Steam installs the game in <library>/steamapps/common/<folder> and keeps its prefix in <library>/steamapps/compatdata.
        private static WinePrefix? FindProtonPrefix(DirectoryInfo game)
        {
            DirectoryInfo? common = game.Parent;
            DirectoryInfo? steamApps = common?.Parent;
            if (common == null || steamApps == null
                || !common.Name.Equals("common", StringComparison.OrdinalIgnoreCase)
                || !steamApps.Name.Equals("steamapps", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string prefix = System.IO.Path.Combine(steamApps.FullName, "compatdata", SteamAppId, "pfx");
            return Directory.Exists(prefix) ? new WinePrefix(prefix, ProtonUserName, isProton: true) : null;
        }

        // A game installed inside a prefix, including a Steam client that itself runs in the prefix.
        private static WinePrefix? FindEnclosingPrefix(DirectoryInfo game)
        {
            for (DirectoryInfo? current = game; current?.Parent != null; current = current.Parent)
            {
                if (!current.Name.Equals("drive_c", StringComparison.OrdinalIgnoreCase))
                    continue;

                string prefix = current.Parent.FullName;
                if (!File.Exists(System.IO.Path.Combine(prefix, "system.reg")))
                    return null;

                return new WinePrefix(prefix, ChooseUserName(current.FullName));
            }
            return null;
        }

        // Prefers the user whose Documents already hold the game's user folder.
        // Wine names the user after the account that created the prefix, and CrossOver names it crossover.
        private static string ChooseUserName(string driveC)
        {
            string usersDirectory = System.IO.Path.Combine(driveC, "users");
            List<string> users = Directory.Exists(usersDirectory)
                ? Directory.EnumerateDirectories(usersDirectory)
                    .Select(System.IO.Path.GetFileName)
                    .OfType<string>()
                    .Where(name => !name.Equals("Public", StringComparison.OrdinalIgnoreCase))
                    .Order(StringComparer.Ordinal)
                    .ToList()
                : new List<string>();

            string? withTdGame = users.FirstOrDefault(user =>
                Directory.Exists(System.IO.Path.Combine([usersDirectory, user, .. TdGameFolderParts])));

            return withTdGame
                ?? users.FirstOrDefault(user => user.Equals(Environment.UserName, StringComparison.Ordinal))
                ?? users.FirstOrDefault()
                ?? Environment.UserName;
        }

        // Is true while a wineserver runs for this prefix.
        // Wine saves its in-memory registry over system.reg when the prefix stops, which would undo a change made meanwhile.
        // Only Linux exposes other processes' environments through /proc, so elsewhere this is always false.
        public bool IsRunning()
        {
            if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc"))
                return false;

            string prefix = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(Path));
            foreach (string process in Directory.EnumerateDirectories("/proc"))
            {
                if (!int.TryParse(System.IO.Path.GetFileName(process), out _))
                    continue;

                try
                {
                    string commandLine = File.ReadAllText(System.IO.Path.Combine(process, "cmdline"));
                    string program = commandLine.Split('\0', 2)[0];
                    if (!System.IO.Path.GetFileName(program).StartsWith("wineserver", StringComparison.Ordinal))
                        continue;

                    string? winePrefix = File.ReadAllText(System.IO.Path.Combine(process, "environ"))
                        .Split('\0')
                        .FirstOrDefault(variable => variable.StartsWith("WINEPREFIX=", StringComparison.Ordinal))?["WINEPREFIX=".Length..];

                    // A wineserver without WINEPREFIX serves the default ~/.wine prefix.
                    winePrefix ??= System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".wine");
                    if (System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(winePrefix)) == prefix)
                        return true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The process ended, or belongs to another user.
                }
            }
            return false;
        }

        // Turns a Windows path from the prefix's registry, such as C:\Program Files\..., into the path on this system.
        // Returns null for paths on other drives.
        public string? ToHostPath(string windowsPath)
        {
            if (windowsPath.Length < 3 || char.ToUpperInvariant(windowsPath[0]) != 'C' || windowsPath[1] != ':'
                || (windowsPath[2] != '\\' && windowsPath[2] != '/'))
            {
                return null;
            }

            string[] parts = windowsPath[3..].Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);

            // Wine matches names regardless of case, so each part takes the name as it is stored on disk.
            // Listing the folder also covers file systems that ignore case, such as macOS's, where the registry's
            // spelling would be found too but would not be the stored name.
            string current = DriveC;
            foreach (string part in parts)
            {
                string? stored = null;
                if (Directory.Exists(current))
                {
                    List<string> names = Directory.EnumerateFileSystemEntries(current).Select(System.IO.Path.GetFileName).OfType<string>().ToList();
                    stored = names.FirstOrDefault(name => name.Equals(part, StringComparison.Ordinal))
                        ?? names.FirstOrDefault(name => name.Equals(part, StringComparison.OrdinalIgnoreCase));
                }
                current = System.IO.Path.Combine(current, stored ?? part);
            }
            return current;
        }
    }
}
