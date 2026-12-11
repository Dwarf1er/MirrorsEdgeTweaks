using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    // The user folder of a game that runs in a Wine prefix, which UserTdGamePathHelper uses outside Windows.
    public sealed class UserTdGamePathWineTests : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void PrefixTdGamePath_IsTheTdGameFolderInsideTheSteamPrefix()
        {
            string gameDir = CreateSteamGame(withPrefix: true);

            Assert.Equal(
                Path.Combine(_temp.Path, "steamapps", "compatdata", "17410", "pfx", "drive_c", "users", "steamuser",
                    "Documents", "EA Games", "Mirror's Edge", "TdGame"),
                WinePrefix.Find(gameDir + Path.DirectorySeparatorChar)?.TdGamePath);
        }

        [Fact]
        public void PrefixTdGamePath_IsNull_WhenThePrefixDoesNotExist()
        {
            string gameDir = CreateSteamGame(withPrefix: false);

            Assert.Null(WinePrefix.Find(gameDir)?.TdGamePath);
        }

        [Fact]
        public void PrefixTdGamePath_IsNull_OutsideASteamLibrary()
        {
            string gameDir = Directory.CreateDirectory(Path.Combine(_temp.Path, "Games", "Mirror's Edge")).FullName;
            Directory.CreateDirectory(Path.Combine(_temp.Path, "compatdata", "17410", "pfx"));

            Assert.Null(WinePrefix.Find(gameDir)?.TdGamePath);
        }

        [Fact]
        public void GetDefaultTdGamePath_UsesTheProtonPrefix_OnlyOutsideWindows()
        {
            string gameDir = CreateSteamGame(withPrefix: true);

            string expected = OperatingSystem.IsWindows()
                ? UserTdGamePathHelper.GetDefaultTdGamePath()
                : WinePrefix.Find(gameDir)!.TdGamePath;

            Assert.Equal(expected, UserTdGamePathHelper.GetDefaultTdGamePath(gameDir));
            Assert.Equal(expected, UserTdGamePathHelper.ResolveTdGamePath(userFolderPath: null, gameDirectoryPath: gameDir));
            Assert.True(UserTdGamePathHelper.IsDefaultPath(expected, gameDir));
        }

        private string CreateSteamGame(bool withPrefix)
        {
            string steamApps = Path.Combine(_temp.Path, "steamapps");
            string gameDir = Directory.CreateDirectory(Path.Combine(steamApps, "common", "mirrors edge")).FullName;
            if (withPrefix)
                Directory.CreateDirectory(Path.Combine(steamApps, "compatdata", "17410", "pfx"));
            return gameDir;
        }
    }
}
