namespace MirrorsEdgeTweaks.Helpers
{
    // Finds programs such as steam and wine outside Windows.
    internal static class ExecutableLocator
    {
        // Returns the first executable file named name in a PATH directory, then the first executable fallback.
        public static string? Find(string name, string? pathVariable, IEnumerable<string>? fallbacks = null)
        {
            IEnumerable<string> candidates = (pathVariable ?? string.Empty)
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(directory => Path.Combine(directory, name))
                .Concat(fallbacks ?? Enumerable.Empty<string>());

            return candidates.FirstOrDefault(IsExecutableFile);
        }

        public static bool IsExecutableFile(string path)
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
    }
}
