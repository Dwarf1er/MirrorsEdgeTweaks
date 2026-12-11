using MirrorsEdgeTweaks.Helpers;
using System.Diagnostics;
using System.IO;

namespace MirrorsEdgeTweaks.Services
{
    internal interface IWineProcessStarter
    {
        void Start(string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string> environment);
    }

    // Fork: launches the game outside Windows, where it runs through Wine. App registers it in place of GameLauncherService.
    // A Steam copy with a Proton prefix, or with no prefix at all, starts through the native Steam client,
    // which upstream's launcher already does through the steam command (see UnixSteamService).
    // Any other copy starts with the Wine that owns its prefix, including a Steam client that runs inside a bottle.
    public sealed class WineGameLauncher : IGameLauncher
    {
        private readonly IGameLauncher _steamLauncher;
        private readonly IWineProcessStarter _processStarter;
        private readonly Func<WinePrefix?, WineCommand> _resolveWine;

        public WineGameLauncher(IGameLauncher steamLauncher)
            : this(steamLauncher, new WineProcessStarter(), prefix => WineRunner.Resolve(
                prefix,
                Environment.GetEnvironmentVariable("PATH"),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)))
        {
        }

        internal WineGameLauncher(IGameLauncher steamLauncher, IWineProcessStarter processStarter, Func<WinePrefix?, WineCommand> resolveWine)
        {
            _steamLauncher = steamLauncher;
            _processStarter = processStarter;
            _resolveWine = resolveWine;
        }

        public void Launch(string exePath, string arguments)
        {
            string? binaries = Path.GetDirectoryName(exePath);
            if (string.IsNullOrWhiteSpace(binaries) || !Directory.Exists(binaries))
                throw new InvalidOperationException("Could not determine a valid game working directory.");

            WinePrefix? prefix = WinePrefix.Find(Path.GetDirectoryName(binaries));
            bool isSteamCopy = ExeVersionDetector.IsSteamExecutable(exePath);

            if (isSteamCopy && (prefix == null || prefix.IsProton))
            {
                _steamLauncher.Launch(exePath, arguments);
                return;
            }

            string target = exePath;
            string targetArguments = arguments.Trim();
            string workingDirectory = binaries;

            if (isSteamCopy)
            {
                string steamExe = FindSteamExeAbove(binaries) ?? throw new UserFacingException(
                    "Could not find the Steam client that this copy of Mirror's Edge belongs to. Start the game from Steam.");
                target = steamExe;
                targetArguments = GameLauncherService.BuildSteamApplaunchArguments(arguments);
                workingDirectory = Path.GetDirectoryName(steamExe)!;
            }

            WineCommand wine = _resolveWine(prefix);

            var environment = new Dictionary<string, string>();
            if (wine.PrefixPath != null)
                environment["WINEPREFIX"] = wine.PrefixPath;

            string wineArguments = $"\"{target}\"" + (targetArguments.Length > 0 ? " " + targetArguments : string.Empty);
            try
            {
                _processStarter.Start(wine.WinePath, wineArguments, workingDirectory, environment);
            }
            catch (Exception ex) when (ex is not UserFacingException)
            {
                throw new UserFacingException("Wine could not start Mirror's Edge.", ex);
            }
        }

        // A Steam library inside a bottle is <Steam>/steamapps/common/<game>, and steam.exe is in <Steam>.
        private static string? FindSteamExeAbove(string binaries)
        {
            for (DirectoryInfo? current = new DirectoryInfo(binaries); current != null; current = current.Parent)
            {
                if (!current.Name.Equals("steamapps", StringComparison.OrdinalIgnoreCase) || current.Parent == null)
                    continue;

                string? steamExe = Directory.EnumerateFiles(current.Parent.FullName)
                    .FirstOrDefault(file => Path.GetFileName(file).Equals("steam.exe", StringComparison.OrdinalIgnoreCase));
                if (steamExe != null)
                    return steamExe;
            }
            return null;
        }
    }

    internal sealed class WineProcessStarter : IWineProcessStarter
    {
        public void Start(string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string> environment)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false
            };
            foreach (var (name, value) in environment)
                startInfo.Environment[name] = value;

            Process.Start(startInfo)?.Dispose();
        }
    }
}
