using MirrorsEdgeTweaks.Services;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class UnixSteamServiceTests : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void FindSteamCommand_ReturnsTheFirstExecutableSteamOnPath()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "The steam command is only looked up outside Windows.");
            string empty = Directory.CreateDirectory(Path.Combine(_temp.Path, "empty")).FullName;
            string first = CreateExecutable(Path.Combine(_temp.Path, "first"), "steam");
            CreateExecutable(Path.Combine(_temp.Path, "second"), "steam");

            string path = string.Join(Path.PathSeparator, empty, Path.GetDirectoryName(first), Path.Combine(_temp.Path, "second"));

            Assert.Equal(first, UnixSteamService.FindSteamCommand(path, _temp.Path));
        }

        [Fact]
        public void FindSteamCommand_SkipsAFileThatIsNotExecutable()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "The steam command is only looked up outside Windows.");
            string directory = Directory.CreateDirectory(Path.Combine(_temp.Path, "bin")).FullName;
            File.WriteAllText(Path.Combine(directory, "steam"), "");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(Path.Combine(directory, "steam"), UnixFileMode.UserRead | UnixFileMode.UserWrite);

            Assert.Null(UnixSteamService.FindSteamCommand(directory, _temp.Path));
        }

        [Fact]
        public void FindSteamCommand_FallsBackToTheUsersFlatpakLauncher()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "The steam command is only looked up outside Windows.");
            string launcher = CreateExecutable(
                Path.Combine(_temp.Path, ".local", "share", "flatpak", "exports", "bin"), "com.valvesoftware.Steam");

            string? found = UnixSteamService.FindSteamCommand(pathVariable: null, _temp.Path);

            // A system-wide Flatpak Steam on the test machine is found first.
            if (!File.Exists("/var/lib/flatpak/exports/bin/com.valvesoftware.Steam"))
                Assert.Equal(launcher, found);
        }

        private static string CreateExecutable(string directory, string name)
        {
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, name);
            File.WriteAllText(path, "#!/bin/sh\n");
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            return path;
        }
    }
}
