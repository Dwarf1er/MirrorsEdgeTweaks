using MirrorsEdgeTweaks.Helpers;
using System.IO;

namespace MirrorsEdgeTweaks.Services
{
    // Fork: upstream's SteamService on Linux and macOS, where Steam keeps no registry keys. App registers it outside Windows.
    // The steam command passes -applaunch to the running Steam client, as steam.exe does, so upstream's launcher can use it unchanged.
    public sealed class UnixSteamService : SteamService, ISteamService
    {
        private const string FlatpakSteamId = "com.valvesoftware.Steam";

        string? ISteamService.GetSteamInstallPath() => null;

        string? ISteamService.GetSteamExecutablePath() =>
            FindSteamCommand(
                Environment.GetEnvironmentVariable("PATH"),
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

        // Looks for the steam command on PATH, then for the launcher that a Flatpak install of Steam exports.
        internal static string? FindSteamCommand(string? pathVariable, string homeDirectory) =>
            ExecutableLocator.Find("steam", pathVariable,
            [
                Path.Combine("/var/lib/flatpak/exports/bin", FlatpakSteamId),
                Path.Combine(homeDirectory, ".local", "share", "flatpak", "exports", "bin", FlatpakSteamId),
            ]);
    }
}
