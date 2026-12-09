using System.Buffers.Binary;
using System.Text;

namespace MirrorsEdgeTweaks.Tests.TestSupport
{
    // Builds a minimal PE32 image whose only section holds a version resource (VS_VERSIONINFO).
    internal static class SyntheticVersionedPe
    {
        private const int PeOffset = 0x40;
        private const int FileAlignment = 0x200;
        private const uint SectionRva = 0x1000;
        private const int VersionInfoOffset = 0x58;

        public static byte[] Build(
            string? productName,
            string? fileVersion = null,
            (int Major, int Minor, int Build, int Private) version = default,
            string language = "040904b0")
        {
            var strings = new List<(string, string)>();
            if (productName != null) strings.Add(("ProductName", productName));
            if (fileVersion != null) strings.Add(("FileVersion", fileVersion));

            byte[] versionInfo = VersionInfo(strings, version, language);
            byte[] section = ResourceSection(versionInfo);
            int rawSize = Align(section.Length, FileAlignment);

            var image = new byte[FileAlignment + rawSize];
            image[0] = (byte)'M';
            image[1] = (byte)'Z';
            WriteInt32(image, 0x3C, PeOffset);
            WriteUInt32(image, PeOffset, 0x00004550);

            int coff = PeOffset + 4;
            WriteUInt16(image, coff, 0x14C);
            WriteUInt16(image, coff + 2, 1);
            WriteUInt16(image, coff + 16, 0xE0);
            WriteUInt16(image, coff + 18, 0x2102);

            int optional = coff + 20;
            WriteUInt16(image, optional, 0x10B);
            WriteUInt32(image, optional + 28, 0x00400000);
            WriteUInt32(image, optional + 32, 0x1000);
            WriteUInt32(image, optional + 36, FileAlignment);
            WriteUInt32(image, optional + 56, SectionRva + (uint)Align(section.Length, 0x1000));
            WriteUInt32(image, optional + 60, FileAlignment);
            WriteUInt32(image, optional + 92, 16);
            WriteUInt32(image, optional + 96 + 2 * 8, SectionRva);
            WriteUInt32(image, optional + 96 + 2 * 8 + 4, (uint)section.Length);

            int sectionHeader = optional + 0xE0;
            Encoding.ASCII.GetBytes(".rsrc").CopyTo(image, sectionHeader);
            WriteUInt32(image, sectionHeader + 8, (uint)section.Length);
            WriteUInt32(image, sectionHeader + 12, SectionRva);
            WriteUInt32(image, sectionHeader + 16, (uint)rawSize);
            WriteUInt32(image, sectionHeader + 20, FileAlignment);
            WriteUInt32(image, sectionHeader + 36, 0x40000040);

            section.CopyTo(image, FileAlignment);
            return image;
        }

        // Type 16 (RT_VERSION), name 1, language 0x409, then the data entry and the VS_VERSIONINFO block.
        private static byte[] ResourceSection(byte[] versionInfo)
        {
            var section = new byte[VersionInfoOffset + versionInfo.Length];
            WriteDirectory(section, 0x00, id: 16, offsetToData: 0x80000000 | 0x18);
            WriteDirectory(section, 0x18, id: 1, offsetToData: 0x80000000 | 0x30);
            WriteDirectory(section, 0x30, id: 0x409, offsetToData: 0x48);
            WriteUInt32(section, 0x48, SectionRva + VersionInfoOffset);
            WriteUInt32(section, 0x4C, (uint)versionInfo.Length);
            versionInfo.CopyTo(section, VersionInfoOffset);
            return section;
        }

        private static void WriteDirectory(byte[] section, int offset, uint id, uint offsetToData)
        {
            WriteUInt16(section, offset + 14, 1);
            WriteUInt32(section, offset + 16, id);
            WriteUInt32(section, offset + 20, offsetToData);
        }

        private static byte[] VersionInfo(List<(string Key, string Value)> strings, (int Major, int Minor, int Build, int Private) version, string language)
        {
            var fixedInfo = new byte[52];
            WriteUInt32(fixedInfo, 0, 0xFEEF04BD);
            WriteUInt32(fixedInfo, 4, 0x00010000);
            WriteUInt32(fixedInfo, 8, (uint)(version.Major << 16 | version.Minor));
            WriteUInt32(fixedInfo, 12, (uint)(version.Build << 16 | version.Private));

            var stringBlocks = strings.Select(s => Block(s.Key, Utf16(s.Value + "\0"), type: 1, valueLength: s.Value.Length + 1)).ToArray();
            byte[] table = Block(language, [], type: 1, valueLength: 0, stringBlocks);
            byte[] stringFileInfo = Block("StringFileInfo", [], type: 1, valueLength: 0, table);

            var translation = new byte[4];
            WriteUInt16(translation, 0, Convert.ToUInt16(language[..4], 16));
            WriteUInt16(translation, 2, Convert.ToUInt16(language[4..], 16));
            byte[] varFileInfo = Block("VarFileInfo", [], type: 1, valueLength: 0,
                Block("Translation", translation, type: 0, valueLength: 4));

            return Block("VS_VERSION_INFO", fixedInfo, type: 0, valueLength: 52, stringFileInfo, varFileInfo);
        }

        private static byte[] Block(string key, byte[] value, int type, int valueLength, params byte[][] children)
        {
            var block = new List<byte>(new byte[6]);
            block.AddRange(Utf16(key + "\0"));
            Pad(block);
            block.AddRange(value);
            foreach (byte[] child in children)
            {
                Pad(block);
                block.AddRange(child);
            }

            byte[] result = block.ToArray();
            WriteUInt16(result, 0, (ushort)result.Length);
            WriteUInt16(result, 2, (ushort)valueLength);
            WriteUInt16(result, 4, (ushort)type);
            return result;
        }

        private static byte[] Utf16(string text) => Encoding.Unicode.GetBytes(text);

        private static void Pad(List<byte> block)
        {
            while (block.Count % 4 != 0)
                block.Add(0);
        }

        private static int Align(int value, int alignment) => (value + alignment - 1) / alignment * alignment;

        private static void WriteUInt16(byte[] buffer, int offset, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(offset), value);
        private static void WriteUInt32(byte[] buffer, int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(offset), value);
        private static void WriteInt32(byte[] buffer, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(offset), value);
    }
}
