using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public sealed class WineRegistryFileTests : IDisposable
    {
        private const string Key = @"Software\Wow6432Node\EA Games\Mirror's Edge";

        private const string Sample =
            "WINE REGISTRY Version 2\n" +
            ";; All keys relative to REGISTRY\\\\Machine\n" +
            "\n" +
            "#arch=win64\n" +
            "\n" +
            "[Software\\\\Wow6432Node\\\\EA Games\\\\Mirror's Edge] 1796778215\n" +
            "#time=1dd87791e1f920a\n" +
            "\"Install Dir\"=\"S:\\\\steamapps\\\\common\\\\mirrors edge\"\n" +
            "\"Locale\"=\"en_UK\"\n" +
            "\"Count\"=dword:00000002\n" +
            "\"Path\"=str(2):\"%ProgramFiles%\\\\Game\"\n" +
            "\"Quoted\"=\"say \\\"hi\\\"\"\n" +
            "\n" +
            "[Software\\\\Wow6432Node\\\\EA Games\\\\Mirror's Edge\\\\1.0] 1775145603\n" +
            "\"language\"=\"English (UK)\"\n" +
            "\n" +
            "[Software\\\\Other] 1\n" +
            "\"Locale\"=\"other\"\n";

        private readonly TempDirectory _temp = new();
        private readonly string _path;

        public WineRegistryFileTests()
        {
            _path = Path.Combine(_temp.Path, "system.reg");
            File.WriteAllText(_path, Sample);
        }

        public void Dispose() => _temp.Dispose();

        [Fact]
        public void ReadString_ReadsAStringValue_IgnoringCaseInTheKeyAndName()
        {
            var file = new WineRegistryFile(_path);

            Assert.Equal("en_UK", file.ReadString(Key, "Locale"));
            Assert.Equal("en_UK", file.ReadString(Key.ToUpperInvariant(), "locale"));
            Assert.Equal(@"S:\steamapps\common\mirrors edge", file.ReadString(Key, "Install Dir"));
            Assert.Equal("say \"hi\"", file.ReadString(Key, "Quoted"));
            Assert.Equal("other", file.ReadString(@"Software\Other", "Locale"));
        }

        [Fact]
        public void ReadValue_TellsStringKindsApart()
        {
            var file = new WineRegistryFile(_path);

            Assert.Equal((WineRegistryValueKind.ExpandString, @"%ProgramFiles%\Game"), file.ReadValue(Key, "Path"));
            Assert.Equal(WineRegistryValueKind.Other, file.ReadValue(Key, "Count")?.Kind);
            Assert.Null(file.ReadString(Key, "Count"));
            Assert.Null(file.ReadValue(Key, "Missing"));
            Assert.Null(file.ReadValue(@"Software\Missing", "Locale"));
        }

        [Fact]
        public void GetSubKeyNames_ListsDirectSubkeys()
        {
            Assert.Equal(new[] { "1.0" }, new WineRegistryFile(_path).GetSubKeyNames(Key));
        }

        [Fact]
        public void WriteString_ReplacesAnExistingValue_AndLeavesTheRestUnchanged()
        {
            var file = new WineRegistryFile(_path);

            file.WriteString(Key, "Locale", "de_DE");

            Assert.Equal("de_DE", file.ReadString(Key, "Locale"));
            Assert.Equal("other", file.ReadString(@"Software\Other", "Locale"));
            Assert.Equal(Sample.Replace("\"Locale\"=\"en_UK\"", "\"Locale\"=\"de_DE\""), File.ReadAllText(_path));
        }

        [Fact]
        public void WriteString_AddsAValueToAnExistingKey()
        {
            var file = new WineRegistryFile(_path);

            file.WriteString(Key, "New", @"C:\a ""b""");

            Assert.Equal(@"C:\a ""b""", file.ReadString(Key, "New"));
            Assert.Equal("English (UK)", file.ReadString(Key + @"\1.0", "language"));
        }

        [Fact]
        public void WriteString_CreatesAMissingKey()
        {
            var file = new WineRegistryFile(_path);

            file.WriteString(@"Software\EA Games\Mirror's Edge", "Locale", "fr_FR");

            Assert.Equal("fr_FR", file.ReadString(@"Software\EA Games\Mirror's Edge", "Locale"));
            Assert.Contains("[Software\\\\EA Games\\\\Mirror's Edge] ", File.ReadAllText(_path));
        }

        [Fact]
        public void WriteString_ReplacesAValueThatContinuesOnLaterLines()
        {
            File.WriteAllText(_path,
                "WINE REGISTRY Version 2\n\n[Software\\\\Long] 1\n\"Data\"=hex:01,02,\\\n  03,04\n\"After\"=\"kept\"\n");
            var file = new WineRegistryFile(_path);

            file.WriteString(@"Software\Long", "Data", "text");

            Assert.Equal("text", file.ReadString(@"Software\Long", "Data"));
            Assert.Equal("kept", file.ReadString(@"Software\Long", "After"));
            Assert.DoesNotContain("03,04", File.ReadAllText(_path));
        }

        [Fact]
        public void WriteString_EscapesTextThatIsNotPlainAscii_SoItReadsBack()
        {
            var file = new WineRegistryFile(_path);

            file.WriteString(Key, "Name", "Café\ttab");

            Assert.Equal("Café\ttab", file.ReadString(Key, "Name"));
        }

        [Fact]
        public void IsRegistryFile_ChecksTheHeader()
        {
            string other = Path.Combine(_temp.Path, "other.txt");
            File.WriteAllText(other, "hello");

            Assert.True(WineRegistryFile.IsRegistryFile(_path));
            Assert.False(WineRegistryFile.IsRegistryFile(other));
            Assert.False(WineRegistryFile.IsRegistryFile(Path.Combine(_temp.Path, "missing.reg")));
        }
    }
}
