using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Services;
using MirrorsEdgeTweaks.Tests.TestSupport;
using System.ComponentModel;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class WineGameLauncherTests : IDisposable
    {
        private const int ErrorFileNotFound = 2;

        private readonly TempDirectory _temp = new();
        private readonly FakeSteamLauncher _steamLauncher = new();
        private readonly FakeWineProcessStarter _starter = new();

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void Launch_StartsTheGameWithTheWineThatOwnsItsPrefix()
        {
            string prefix = CreatePrefix("bottle");
            string exe = CreateGameExe(Path.Combine(prefix, "drive_c", "Games", "Mirror's Edge"), steam: false);

            CreateLauncher().Launch(exe, " -nosound ");

            WineStart start = Assert.Single(_starter.Starts);
            Assert.Equal("/fake/wine", start.FileName);
            Assert.Equal($"\"{exe}\" -nosound", start.Arguments);
            Assert.Equal(Path.GetDirectoryName(exe), start.WorkingDirectory);
            Assert.Equal(prefix, start.Environment["WINEPREFIX"]);
            Assert.Empty(_steamLauncher.Launches);
        }

        [Fact]
        public void Launch_HandsASteamCopyWithAProtonPrefixToTheSteamLauncher()
        {
            string steamApps = Path.Combine(_temp.Path, "library", "steamapps");
            Directory.CreateDirectory(Path.Combine(steamApps, "compatdata", "17410", "pfx"));
            string exe = CreateGameExe(Path.Combine(steamApps, "common", "mirrors edge"), steam: true);

            CreateLauncher().Launch(exe, "-nosound");

            Assert.Equal(new[] { (exe, "-nosound") }, _steamLauncher.Launches);
            Assert.Empty(_starter.Starts);
        }

        [Fact]
        public void Launch_HandsASteamCopyWithoutAPrefixToTheSteamLauncher()
        {
            string exe = CreateGameExe(Path.Combine(_temp.Path, "library", "steamapps", "common", "mirrors edge"), steam: true);

            CreateLauncher().Launch(exe, string.Empty);

            Assert.Equal(new[] { (exe, string.Empty) }, _steamLauncher.Launches);
        }

        [Fact]
        public void Launch_StartsASteamCopyInsideABottleWithThatBottlesSteamClient()
        {
            string prefix = CreatePrefix("bottle");
            string steamDirectory = Directory.CreateDirectory(Path.Combine(prefix, "drive_c", "Program Files (x86)", "Steam")).FullName;
            string steamExe = Path.Combine(steamDirectory, "steam.exe");
            File.WriteAllBytes(steamExe, Array.Empty<byte>());
            string exe = CreateGameExe(Path.Combine(steamDirectory, "steamapps", "common", "mirrors edge"), steam: true);

            CreateLauncher().Launch(exe, "-nosound");

            WineStart start = Assert.Single(_starter.Starts);
            Assert.Equal($"\"{steamExe}\" -applaunch 17410 -nosound", start.Arguments);
            Assert.Equal(steamDirectory, start.WorkingDirectory);
            Assert.Equal(prefix, start.Environment["WINEPREFIX"]);
        }

        [Fact]
        public void Launch_ReportsAPrefixThatAnotherProgramManages_WithoutStartingAnything()
        {
            string prefix = CreatePrefix("bottle");
            string exe = CreateGameExe(Path.Combine(prefix, "drive_c", "Games", "Mirror's Edge"), steam: false);
            var launcher = new WineGameLauncher(_steamLauncher, _starter, _ => throw new UserFacingException("Start the game from Lutris."));

            var ex = Assert.Throws<UserFacingException>(() => launcher.Launch(exe, string.Empty));

            Assert.Equal("Start the game from Lutris.", ex.Message);
            Assert.Empty(_starter.Starts);
        }

        [Fact]
        public void Launch_NamesWineWhenItFailsToStart()
        {
            string prefix = CreatePrefix("bottle");
            string exe = CreateGameExe(Path.Combine(prefix, "drive_c", "Games", "Mirror's Edge"), steam: false);
            _starter.Failure = new Win32Exception(ErrorFileNotFound);

            var ex = Assert.Throws<UserFacingException>(() => CreateLauncher().Launch(exe, string.Empty));

            Assert.Equal("Wine could not start Mirror's Edge.", ex.Message);
        }

        private WineGameLauncher CreateLauncher() =>
            new(_steamLauncher, _starter, prefix => new WineCommand("/fake/wine", prefix?.Path));

        private string CreatePrefix(string name)
        {
            string prefix = Directory.CreateDirectory(Path.Combine(_temp.Path, name)).FullName;
            File.WriteAllText(Path.Combine(prefix, "system.reg"), "WINE REGISTRY Version 2\n");
            return prefix;
        }

        private static string CreateGameExe(string gameDirectory, bool steam)
        {
            string binaries = Directory.CreateDirectory(Path.Combine(gameDirectory, "Binaries")).FullName;
            string exe = Path.Combine(binaries, "MirrorsEdge.exe");
            if (steam)
            {
                var cave = CaveSection.Open(SyntheticPe.Build(), versionTag: "steam");
                cave.Alloc(16);
                File.WriteAllBytes(exe, cave.Finalize());
            }
            else
            {
                File.WriteAllBytes(exe, SyntheticPe.Build());
            }
            return exe;
        }

        private sealed record WineStart(string FileName, string Arguments, string WorkingDirectory, IReadOnlyDictionary<string, string> Environment);

        private sealed class FakeWineProcessStarter : IWineProcessStarter
        {
            public List<WineStart> Starts { get; } = new();
            public Exception? Failure { get; set; }

            public void Start(string fileName, string arguments, string workingDirectory, IReadOnlyDictionary<string, string> environment)
            {
                Starts.Add(new WineStart(fileName, arguments, workingDirectory, environment));
                if (Failure != null)
                    throw Failure;
            }
        }

        private sealed class FakeSteamLauncher : IGameLauncher
        {
            public List<(string ExePath, string Arguments)> Launches { get; } = new();

            public void Launch(string exePath, string arguments) => Launches.Add((exePath, arguments));
        }
    }
}
