using Microsoft.Win32;
using MirrorsEdgeTweaks.Helpers;
using System.IO;

namespace MirrorsEdgeTweaks.Services
{
    public sealed class SteamInstallScriptFixResult
    {
        public IReadOnlyList<string> PatchedFiles { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> AlreadyCleanFiles { get; init; } = Array.Empty<string>();
        public IReadOnlyList<(string Path, string Error)> FailedFiles { get; init; } = Array.Empty<(string, string)>();

        public bool AnyFailed => FailedFiles.Count > 0;
    }

    public interface ISteamService
    {
        string? GetSteamInstallPath();
        string? GetSteamExecutablePath();
        bool IsSteamGameDirectory(string gameDirectory);
        SteamInstallScriptFixResult ApplyLanguageFix(string gameDirectory);
    }

    public class SteamService : ISteamService
    {
        public string? GetSteamInstallPath()
        {
            // Steam's registry keys only exist on Windows.
            if (!OperatingSystem.IsWindows())
                return null;

            try
            {
                using var hkcuKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                string? steamPath = hkcuKey?.GetValue("SteamPath") as string;
                if (!string.IsNullOrWhiteSpace(steamPath))
                    return steamPath.Replace('/', '\\');

                using var hklmKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
                string? installPath = hklmKey?.GetValue("InstallPath") as string;
                if (!string.IsNullOrWhiteSpace(installPath))
                    return installPath.Replace('/', '\\');
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to read Steam install path: {ex.Message}");
            }

            return null;
        }

        public string? GetSteamExecutablePath()
        {
            // Outside Windows, the steam command passes -applaunch to the running Steam client, as steam.exe does.
            if (!OperatingSystem.IsWindows())
            {
                return FindSteamCommand(
                    Environment.GetEnvironmentVariable("PATH"),
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            }

            string? installPath = GetSteamInstallPath();
            if (string.IsNullOrWhiteSpace(installPath))
                return null;

            string steamExe = Path.Combine(installPath, "steam.exe");
            return File.Exists(steamExe) ? steamExe : null;
        }

        private const string FlatpakSteamId = "com.valvesoftware.Steam";

        // Looks for the steam command on PATH, then for the launcher that a Flatpak install of Steam exports.
        internal static string? FindSteamCommand(string? pathVariable, string homeDirectory)
        {
            IEnumerable<string> candidates = (pathVariable ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(directory => Path.Combine(directory, "steam"))
                .Append(Path.Combine("/var/lib/flatpak/exports/bin", FlatpakSteamId))
                .Append(Path.Combine(homeDirectory, ".local", "share", "flatpak", "exports", "bin", FlatpakSteamId));

            return candidates.FirstOrDefault(IsExecutableFile);
        }

        private static bool IsExecutableFile(string path)
        {
            try
            {
                return File.Exists(path)
                    && (OperatingSystem.IsWindows()
                        || (File.GetUnixFileMode(path) & (UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute)) != 0);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        public bool IsSteamGameDirectory(string gameDirectory)
        {
            if (string.IsNullOrWhiteSpace(gameDirectory))
                return false;

            string exePath = Path.Combine(gameDirectory, "Binaries", "MirrorsEdge.exe");
            return ExeVersionDetector.IsSteamExecutable(exePath);
        }

        public SteamInstallScriptFixResult ApplyLanguageFix(string gameDirectory)
        {
            if (!IsSteamGameDirectory(gameDirectory))
                return new SteamInstallScriptFixResult();

            var patched = new List<string>();
            var alreadyClean = new List<string>();
            var failed = new List<(string Path, string Error)>();

            using var backupOperation = PatchUtility.BeginBackupOperation();

            foreach (string scriptPath in GetInstallScriptPaths(gameDirectory))
            {
                SteamInstallScriptPatchFileResult result = SteamInstallScriptPatcher.TryPatchFile(scriptPath);
                switch (result.Status)
                {
                    case SteamInstallScriptPatchStatus.Patched:
                        patched.Add(result.Path);
                        break;
                    case SteamInstallScriptPatchStatus.AlreadyClean:
                        alreadyClean.Add(result.Path);
                        break;
                    case SteamInstallScriptPatchStatus.Failed:
                        failed.Add((result.Path, result.Error ?? "Unknown error."));
                        break;
                }
            }

            if (failed.Count == 0)
                backupOperation.Complete();

            return new SteamInstallScriptFixResult
            {
                PatchedFiles = patched,
                AlreadyCleanFiles = alreadyClean,
                FailedFiles = failed,
            };
        }

        private IReadOnlyList<string> GetInstallScriptPaths(string gameDirectory) =>
            SteamInstallScriptPatcher.FindInstallScriptPaths(gameDirectory, GetSteamInstallPath());
    }
}
