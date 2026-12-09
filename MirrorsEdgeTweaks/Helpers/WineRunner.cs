namespace MirrorsEdgeTweaks.Helpers
{
    // The Wine program and prefix that start the game outside Windows.
    internal sealed record WineCommand(string WinePath, string? PrefixPath);

    // Picks the Wine that owns the game's prefix.
    // Starting a prefix with another Wine version makes Wine update the prefix to that version,
    // which can replace files that the program managing the prefix installed, such as DXVK's DLLs.
    // So a prefix that another program manages, such as one from Lutris, Heroic or Bottles, is left to that program.
    internal static class WineRunner
    {
        private const string CrossOverBottlesMarker = "/CrossOver/Bottles/";
        private const string WhiskyMarker = "/com.isaacmarovitz.Whisky/";

        public static WineCommand Resolve(WinePrefix? prefix, string? pathVariable, string homeDirectory)
        {
            string defaultPrefix = Path.Combine(homeDirectory, ".wine");

            if (prefix == null || SamePath(prefix.Path, defaultPrefix))
            {
                string wine = FindSystemWine(pathVariable) ?? throw new UserFacingException(
                    "Could not find Wine. Install Wine, or start Mirror's Edge from the program you run it with.");
                return new WineCommand(wine, prefix?.Path);
            }

            string prefixPath = prefix.Path.Replace('\\', '/') + "/";

            if (prefixPath.Contains(CrossOverBottlesMarker, StringComparison.Ordinal))
            {
                string wine = ExecutableLocator.Find("wine", pathVariable: null,
                [
                    "/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine",
                    Path.Combine(homeDirectory, "Applications", "CrossOver.app", "Contents", "SharedSupport", "CrossOver", "bin", "wine"),
                ]) ?? throw new UserFacingException("Could not find CrossOver. Start Mirror's Edge from CrossOver.");
                return new WineCommand(wine, prefix.Path);
            }

            if (prefixPath.Contains(WhiskyMarker, StringComparison.Ordinal))
            {
                string wine = ExecutableLocator.Find("wine64", pathVariable: null,
                [
                    Path.Combine(homeDirectory, "Library", "Application Support", "com.isaacmarovitz.Whisky", "Libraries", "Wine", "bin", "wine64"),
                ]) ?? throw new UserFacingException("Could not find Whisky's Wine. Start Mirror's Edge from Whisky.");
                return new WineCommand(wine, prefix.Path);
            }

            throw new UserFacingException(
                "Mirror's Edge is installed in a Wine prefix that another program manages:\n" + prefix.Path + "\n\n" +
                "Start the game from that program, such as Lutris, Heroic or Bottles, so it runs with the Wine version the prefix was set up for.");
        }

        private static string? FindSystemWine(string? pathVariable) =>
            ExecutableLocator.Find("wine", pathVariable) ?? ExecutableLocator.Find("wine64", pathVariable);

        private static bool SamePath(string left, string right) =>
            string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)),
                StringComparison.Ordinal);
    }
}
