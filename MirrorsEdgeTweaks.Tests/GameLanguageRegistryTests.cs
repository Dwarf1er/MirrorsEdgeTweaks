using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Services;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class GameLanguageRegistryTests : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public void Dispose() => _temp.Dispose();

        // WriteLocaleAsync checks the value before it touches the registry.
        [Theory]
        [InlineData("en_UK /f")]
        [InlineData("en_UK\" /d x")]
        [InlineData("zh-TW")]
        [InlineData("")]
        public async Task WriteLocaleAsync_Throws_ForAValueThatIsNotALocale(string locale)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => new GameLanguageRegistry().WriteLocaleAsync(locale));
        }

        [Fact]
        public void ReadLocale_ReadsTheWow6432NodeKey_FromA64BitPrefix()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows reads the real registry.");
            string game = CreateProtonGame(wow64: true,
                "[Software\\\\Wow6432Node\\\\EA Games\\\\Mirror's Edge] 1\n\"Locale\"=\"en_UK\"\n");

            Assert.Equal("en_UK", new GameLanguageRegistry(() => game).ReadLocale());
        }

        [Fact]
        public void ReadLocale_ReadsTheSoftwareKey_FromA32BitPrefix()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows reads the real registry.");
            string game = CreateProtonGame(wow64: false,
                "[Software\\\\EA Games\\\\Mirror's Edge] 1\n\"Locale\"=\"fr_FR\"\n");

            Assert.Equal("fr_FR", new GameLanguageRegistry(() => game).ReadLocale());
        }

        [Fact]
        public void ReadLocale_ReturnsNull_WithoutAPrefix()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows reads the real registry.");
            string game = Directory.CreateDirectory(Path.Combine(_temp.Path, "Games", "Mirror's Edge")).FullName;

            Assert.Null(new GameLanguageRegistry(() => game).ReadLocale());
            Assert.Null(new GameLanguageRegistry().ReadLocale());
        }

        [Fact]
        public async Task WriteLocaleAsync_ChangesTheValueInThePrefix_WithoutAPermissionPrompt()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows writes the real registry.");
            string game = CreateProtonGame(wow64: true,
                "[Software\\\\Wow6432Node\\\\EA Games\\\\Mirror's Edge] 1\n\"Locale\"=\"en_UK\"\n");
            var registry = new GameLanguageRegistry(() => game);

            Assert.False(registry.WriteNeedsPermission);
            Assert.Equal(LocaleWriteResult.Written, await registry.WriteLocaleAsync("de_DE"));
            Assert.Equal("de_DE", registry.ReadLocale());
        }

        [Fact]
        public async Task WriteLocaleAsync_ExplainsAMissingPrefix()
        {
            Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows writes the real registry.");
            string game = Directory.CreateDirectory(Path.Combine(_temp.Path, "Games", "Mirror's Edge")).FullName;

            var ex = await Assert.ThrowsAsync<UserFacingException>(() => new GameLanguageRegistry(() => game).WriteLocaleAsync("de_DE"));

            Assert.Contains("Wine prefix", ex.Message);
        }

        private string CreateProtonGame(bool wow64, string registryBody)
        {
            string steamApps = Path.Combine(_temp.Path, "steamapps");
            string game = Directory.CreateDirectory(Path.Combine(steamApps, "common", "mirrors edge")).FullName;
            string prefix = Directory.CreateDirectory(Path.Combine(steamApps, "compatdata", "17410", "pfx")).FullName;
            Directory.CreateDirectory(Path.Combine(prefix, "drive_c", "windows", wow64 ? "syswow64" : "system32"));
            File.WriteAllText(Path.Combine(prefix, "system.reg"), "WINE REGISTRY Version 2\n\n" + registryBody);
            return game;
        }
    }
}
