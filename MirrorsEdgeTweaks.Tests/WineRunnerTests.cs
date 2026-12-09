using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class WineRunnerTests : IDisposable
    {
        private readonly TempDirectory _temp = new();
        private readonly string _home;
        private readonly string _bin;

        public WineRunnerTests()
        {
            _home = Directory.CreateDirectory(Path.Combine(_temp.Path, "home")).FullName;
            _bin = Directory.CreateDirectory(Path.Combine(_temp.Path, "bin")).FullName;
        }

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void Resolve_UsesTheSystemWine_ForTheDefaultPrefix()
        {
            string wine = CreateExecutable(_bin, "wine");
            WinePrefix prefix = CreatePrefixWithGame(Path.Combine(_home, ".wine"));

            WineCommand command = WineRunner.Resolve(prefix, _bin, _home);

            Assert.Equal(wine, command.WinePath);
            Assert.Equal(prefix.Path, command.PrefixPath);
        }

        [Fact]
        public void Resolve_UsesTheSystemWineAndItsDefaultPrefix_ForAGameOutsideAnyPrefix()
        {
            CreateExecutable(_bin, "wine64");

            WineCommand command = WineRunner.Resolve(prefix: null, _bin, _home);

            Assert.Equal(Path.Combine(_bin, "wine64"), command.WinePath);
            Assert.Null(command.PrefixPath);
        }

        [Fact]
        public void Resolve_ReportsMissingWine()
        {
            var ex = Assert.Throws<UserFacingException>(() => WineRunner.Resolve(prefix: null, _bin, _home));

            Assert.Contains("Could not find Wine", ex.Message);
        }

        [Fact]
        public void Resolve_LeavesAPrefixThatAnotherProgramManagesToThatProgram()
        {
            CreateExecutable(_bin, "wine");
            WinePrefix prefix = CreatePrefixWithGame(Path.Combine(_home, "Games", "Heroic", "Prefixes", "Mirrors Edge"));

            var ex = Assert.Throws<UserFacingException>(() => WineRunner.Resolve(prefix, _bin, _home));

            Assert.Contains(prefix.Path, ex.Message);
            Assert.Contains("Lutris, Heroic or Bottles", ex.Message);
        }

        [Fact]
        public void Resolve_UsesCrossOversWine_ForACrossOverBottle()
        {
            string wine = CreateExecutable(
                Path.Combine(_home, "Applications", "CrossOver.app", "Contents", "SharedSupport", "CrossOver", "bin"), "wine");
            WinePrefix prefix = CreatePrefixWithGame(
                Path.Combine(_home, "Library", "Application Support", "CrossOver", "Bottles", "Mirrors Edge"));

            WineCommand command = WineRunner.Resolve(prefix, _bin, _home);

            Assert.Equal(wine, command.WinePath);
            Assert.Equal(prefix.Path, command.PrefixPath);
        }

        [Fact]
        public void Resolve_UsesWhiskysWine_ForAWhiskyBottle()
        {
            string wine = CreateExecutable(
                Path.Combine(_home, "Library", "Application Support", "com.isaacmarovitz.Whisky", "Libraries", "Wine", "bin"), "wine64");
            WinePrefix prefix = CreatePrefixWithGame(
                Path.Combine(_home, "Library", "Containers", "com.isaacmarovitz.Whisky", "Bottles", "1234"));

            Assert.Equal(wine, WineRunner.Resolve(prefix, _bin, _home).WinePath);
        }

        private static WinePrefix CreatePrefixWithGame(string prefixPath)
        {
            Directory.CreateDirectory(prefixPath);
            File.WriteAllText(Path.Combine(prefixPath, "system.reg"), "WINE REGISTRY Version 2\n");
            string game = Directory.CreateDirectory(Path.Combine(prefixPath, "drive_c", "Games", "Mirror's Edge")).FullName;
            return WinePrefix.Find(game)!;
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
