namespace MirrorsEdgeTweaks.Tests.TestSupport
{
    // Builds absolute paths in the running platform's format, for tests whose code combines or normalises paths.
    internal static class TestPaths
    {
        private static string Root => OperatingSystem.IsWindows() ? @"C:\" : "/";

        public static string Rooted(params string[] parts) => Path.Combine([Root, .. parts]);
    }
}
