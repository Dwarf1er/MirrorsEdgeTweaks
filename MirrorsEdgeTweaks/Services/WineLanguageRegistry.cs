using MirrorsEdgeTweaks.Helpers;
using System.Diagnostics;
using System.IO;

namespace MirrorsEdgeTweaks.Services
{
    // Fork: reads and writes the game's registry Locale value in its Wine prefix. App registers it in place of GameLanguageRegistry outside Windows.
    // The prefix is found from the game directory, and its registry is a file the user owns, so no permission prompt is needed.
    public sealed class WineLanguageRegistry : IGameLanguageRegistry
    {
        // The key that upstream's GameLanguageRegistry writes, as the game's 32-bit registry view sees it.
        private const string KeyPath = @"SOFTWARE\EA Games\Mirror's Edge";
        private const string LocaleValueName = "Locale";
        private const string WriteFailedMessage = "Mirror's Edge Tweaks could not change the game's language setting in its Wine prefix.";

        private readonly Func<string?> _gameDirectoryPath;

        public WineLanguageRegistry(Func<string?> gameDirectoryPath) => _gameDirectoryPath = gameDirectoryPath;

        public bool WriteNeedsPermission => false;

        public string? ReadLocale()
        {
            try
            {
                if (FindKey() is not { } key || key.File.ReadString(key.KeyPath, LocaleValueName) is not string locale)
                    return null;
                int end = locale.IndexOf('\0');
                return end < 0 ? locale : locale[..end];
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"Failed to read the game's registry Locale value from its Wine prefix: {ex.Message}");
                return null;
            }
        }

        // As in upstream's async version, a failure is reported through the returned task.
        public Task<LocaleWriteResult> WriteLocaleAsync(string locale)
        {
            try
            {
                WriteLocale(locale);
                return Task.FromResult(LocaleWriteResult.Written);
            }
            catch (Exception ex)
            {
                return Task.FromException<LocaleWriteResult>(ex);
            }
        }

        private void WriteLocale(string locale)
        {
            if (!GameLanguageRegistry.IsValidLocale(locale))
                throw new ArgumentException($"'{locale}' is not a locale value that the game recognises.", nameof(locale));

            if (WinePrefix.Find(_gameDirectoryPath()) is { } prefix && prefix.IsRunning())
            {
                throw new UserFacingException(
                    "Wine is still running in Mirror's Edge's prefix, and it would undo the language change when it stops. " +
                    "Wait a few seconds after closing the game, then try again.");
            }

            if (FindKey() is not { } key)
            {
                throw new UserFacingException(
                    "Mirror's Edge Tweaks could not find the Wine prefix that Mirror's Edge runs in, so it cannot change the game's language setting. " +
                    "Run the game once so its prefix is created, then try again.");
            }

            try
            {
                key.File.WriteString(key.KeyPath, LocaleValueName, locale);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new UserFacingException(WriteFailedMessage, ex);
            }

            if (!string.Equals(ReadLocale(), locale, StringComparison.Ordinal))
                throw new UserFacingException(WriteFailedMessage, new InvalidOperationException("The Wine registry Locale value did not change."));
        }

        private (WineRegistryFile File, string KeyPath)? FindKey()
        {
            WinePrefix? prefix = WinePrefix.Find(_gameDirectoryPath());
            if (prefix == null || !File.Exists(prefix.SystemRegistryPath))
                return null;

            // The game is 32-bit, so a 64-bit prefix keeps its key under Wow6432Node.
            string keyPath = prefix.IsWow64 ? KeyPath.Replace(@"SOFTWARE\", @"Software\Wow6432Node\") : KeyPath;
            return (new WineRegistryFile(prefix.SystemRegistryPath), keyPath);
        }
    }
}
