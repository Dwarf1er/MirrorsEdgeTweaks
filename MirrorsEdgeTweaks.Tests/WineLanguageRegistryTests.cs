using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Services;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class WineLanguageRegistryTests : IDisposable
    {
        private readonly TempDirectory _temp = new();

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void ReadLocale_ReadsTheWow6432NodeKey_FromA64BitPrefix()
        {
            string game = CreateProtonGame(wow64: true,
                "[Software\\\\Wow6432Node\\\\EA Games\\\\Mirror's Edge] 1\n\"Locale\"=\"en_UK\"\n");

            Assert.Equal("en_UK", new WineLanguageRegistry(() => game).ReadLocale());
        }

        [Fact]
        public void ReadLocale_ReadsTheSoftwareKey_FromA32BitPrefix()
        {
            string game = CreateProtonGame(wow64: false,
                "[Software\\\\EA Games\\\\Mirror's Edge] 1\n\"Locale\"=\"fr_FR\"\n");

            Assert.Equal("fr_FR", new WineLanguageRegistry(() => game).ReadLocale());
        }

        [Fact]
        public void ReadLocale_ReturnsNull_WithoutAPrefix()
        {
            string game = Directory.CreateDirectory(Path.Combine(_temp.Path, "Games", "Mirror's Edge")).FullName;

            Assert.Null(new WineLanguageRegistry(() => game).ReadLocale());
            Assert.Null(new WineLanguageRegistry(() => null).ReadLocale());
        }

        [Fact]
        public async Task WriteLocaleAsync_ChangesTheValueInThePrefix_WithoutAPermissionPrompt()
        {
            string game = CreateProtonGame(wow64: true,
                "[Software\\\\Wow6432Node\\\\EA Games\\\\Mirror's Edge] 1\n\"Locale\"=\"en_UK\"\n");
            var registry = new WineLanguageRegistry(() => game);

            Assert.False(registry.WriteNeedsPermission);
            Assert.Equal(LocaleWriteResult.Written, await registry.WriteLocaleAsync("de_DE"));
            Assert.Equal("de_DE", registry.ReadLocale());
        }

        [Fact]
        public async Task WriteLocaleAsync_ExplainsAMissingPrefix()
        {
            string game = Directory.CreateDirectory(Path.Combine(_temp.Path, "Games", "Mirror's Edge")).FullName;

            var ex = await Assert.ThrowsAsync<UserFacingException>(() => new WineLanguageRegistry(() => game).WriteLocaleAsync("de_DE"));

            Assert.Contains("Wine prefix", ex.Message);
        }

        // As upstream's GameLanguageRegistry does, the value is checked before anything is written.
        [Theory]
        [InlineData("en_UK /f")]
        [InlineData("")]
        public async Task WriteLocaleAsync_RejectsAValueThatIsNotALocale(string locale)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => new WineLanguageRegistry(() => null).WriteLocaleAsync(locale));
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
