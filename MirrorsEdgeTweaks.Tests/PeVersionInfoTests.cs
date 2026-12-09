using MirrorsEdgeTweaks.Helpers;
using MirrorsEdgeTweaks.Tests.TestSupport;

namespace MirrorsEdgeTweaks.Tests
{
    public class PeVersionInfoTests
    {
        [Fact]
        public void Read_ReturnsTheStringsAndFixedVersion()
        {
            byte[] image = SyntheticVersionedPe.Build("NVIDIA PhysX", "2.8.4.10", (2, 8, 4, 10));

            PeVersionInfo info = PeVersionInfo.Read(image);

            Assert.Equal("NVIDIA PhysX", info.ProductName);
            Assert.Equal("2.8.4.10", info.FileVersion);
            Assert.Equal((2, 8, 4, 10), (info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart));
        }

        [Fact]
        public void Read_ReadsATableInAnotherLanguage()
        {
            byte[] image = SyntheticVersionedPe.Build("Produit", "1.1.0.0", language: "040c04b0");

            PeVersionInfo info = PeVersionInfo.Read(image);

            Assert.Equal("Produit", info.ProductName);
            Assert.Equal("1.1.0.0", info.FileVersion);
        }

        [Fact]
        public void Read_ReturnsNull_ForAStringTheResourceDoesNotHold()
        {
            PeVersionInfo info = PeVersionInfo.Read(SyntheticVersionedPe.Build(productName: null, fileVersion: "1.0.0.0"));

            Assert.Null(info.ProductName);
            Assert.Equal("1.0.0.0", info.FileVersion);
        }

        [Fact]
        public void Read_ReturnsEmptyValues_ForAnImageWithoutResources()
        {
            PeVersionInfo info = PeVersionInfo.Read(SyntheticPe.Build());

            Assert.Null(info.ProductName);
            Assert.Null(info.FileVersion);
            Assert.Equal(0, info.FileMajorPart);
        }

        [Theory]
        [InlineData(new byte[0])]
        [InlineData(new byte[] { (byte)'M', (byte)'Z', 1, 2, 3 })]
        public void Read_ReturnsEmptyValues_ForDataThatIsNotAPeImage(byte[] data)
        {
            PeVersionInfo info = PeVersionInfo.Read(data);

            Assert.Null(info.ProductName);
            Assert.Null(info.FileVersion);
        }

        [Fact]
        public void Read_ReturnsEmptyValues_ForATruncatedVersionResource()
        {
            byte[] image = SyntheticVersionedPe.Build("NVIDIA PhysX", "2.8.4.10");

            PeVersionInfo info = PeVersionInfo.Read(image.AsSpan(0, image.Length - 0x100).ToArray());

            Assert.Null(info.ProductName);
        }

        [Fact]
        public void GetVersionInfo_ReadsAFile()
        {
            using var temp = new TempDirectory();
            string path = Path.Combine(temp.Path, "PhysXLoader.dll");
            File.WriteAllBytes(path, SyntheticVersionedPe.Build("Some Other Mod"));

            Assert.Equal("Some Other Mod", PeVersionInfo.GetVersionInfo(path).ProductName);
        }
    }
}
