using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class SteamLibraryLocatorTests : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void FindGameDirectory_FindsTheGameInTheSteamRootsOwnLibrary()
        {
            string root = CreateLibrary("Steam");
            string game = InstallGame(root, "mirrors edge");

            Assert.Equal(game, SteamLibraryLocator.FindGameDirectory([root]));
        }

        [Fact]
        public void FindGameDirectory_FindsTheGameInAnotherLibrary_ListedInLibraryFolders()
        {
            string root = CreateLibrary("Steam");
            string sdCard = CreateLibrary(Path.Combine("media", "sdcard"));
            string game = InstallGame(sdCard, "mirrors edge");
            WriteLibraryFolders(root,
                "\"libraryfolders\"\n{\n\t\"0\"\n\t{\n\t\t\"path\"\t\t\"" + Escape(root) + "\"\n\t}\n" +
                "\t\"1\"\n\t{\n\t\t\"path\"\t\t\"" + Escape(sdCard) + "\"\n\t\t\"apps\"\n\t\t{\n\t\t\t\"17410\"\t\t\"7745606603\"\n\t\t}\n\t}\n}\n");

            Assert.Equal(game, SteamLibraryLocator.FindGameDirectory([root]));
        }

        [Fact]
        public void FindGameDirectory_UsesTheManifestsInstallFolder()
        {
            string root = CreateLibrary("Steam");
            string game = InstallGame(root, "Mirror's Edge Custom");

            Assert.Equal(game, SteamLibraryLocator.FindGameDirectory([root]));
        }

        [Fact]
        public void FindGameDirectory_ReturnsNull_WhenNoLibraryHoldsTheGame()
        {
            string root = CreateLibrary("Steam");
            Directory.CreateDirectory(Path.Combine(root, "steamapps", "common", "mirrors edge"));

            Assert.Null(SteamLibraryLocator.FindGameDirectory([root]));
            Assert.Null(SteamLibraryLocator.FindGameDirectory([Path.Combine(_temp.Path, "missing")]));
        }

        [Fact]
        public void FindGameDirectory_SkipsAManifestWhoseFolderIsMissing()
        {
            string root = CreateLibrary("Steam");
            string other = CreateLibrary("Other");
            File.WriteAllText(Path.Combine(root, "steamapps", "appmanifest_17410.acf"),
                "\"AppState\"\n{\n\t\"installdir\"\t\t\"gone\"\n}\n");
            string game = InstallGame(other, "mirrors edge");

            Assert.Equal(game, SteamLibraryLocator.FindGameDirectory([root, other]));
        }

        [Fact]
        public void ReadLibraryPaths_ReadsCurrentAndOlderFormats_AndUnescapesBackslashes()
        {
            string vdf =
                "\"libraryfolders\"\n{\n" +
                "\t\"contentstatsid\"\t\t\"123\"\n" +
                "\t\"0\"\n\t{\n\t\t\"path\"\t\t\"C:\\\\Program Files (x86)\\\\Steam\"\n\t\t\"label\"\t\t\"\"\n\t}\n" +
                "\t\"1\"\t\t\"D:\\\\SteamLibrary\"\n" +
                "}\n";

            Assert.Equal(
                new[] { @"C:\Program Files (x86)\Steam", @"D:\SteamLibrary" },
                SteamLibraryLocator.ReadLibraryPaths(vdf));
        }

        private string CreateLibrary(string relativePath) =>
            Directory.CreateDirectory(Path.Combine(_temp.Path, relativePath, "steamapps")).Parent!.FullName;

        private static string InstallGame(string library, string installDir)
        {
            File.WriteAllText(Path.Combine(library, "steamapps", "appmanifest_17410.acf"),
                "\"AppState\"\n{\n\t\"appid\"\t\t\"17410\"\n\t\"name\"\t\t\"Mirror's Edge\"\n\t\"installdir\"\t\t\"" + Escape(installDir) + "\"\n}\n");
            return Directory.CreateDirectory(Path.Combine(library, "steamapps", "common", installDir)).FullName;
        }

        private static void WriteLibraryFolders(string root, string content) =>
            File.WriteAllText(Path.Combine(root, "steamapps", "libraryfolders.vdf"), content);

        private static string Escape(string path) => path.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
