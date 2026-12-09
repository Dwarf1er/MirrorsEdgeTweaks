using System.Buffers.Binary;
using System.Text;

namespace MirrorsEdgeTweaks.Helpers
{
    // Reads a PE file's version resource (VS_VERSIONINFO) on every platform.
    // System.Diagnostics.FileVersionInfo only reads native files on Windows, and returns empty values elsewhere,
    // so the game's executable and DLLs could not be identified when Tweaks runs on Linux.
    // The properties match the FileVersionInfo ones the callers use.
    internal sealed class PeVersionInfo
    {
        private const ushort Pe32Magic = 0x10B;
        private const ushort Pe32PlusMagic = 0x20B;
        private const int ResourceDirectoryIndex = 2;
        private const uint VersionResourceType = 16;
        private const uint SubdirectoryFlag = 0x80000000;
        private const uint FixedFileInfoSignature = 0xFEEF04BD;
        private const int HeaderReadSize = 4096;

        // Resource trees are small, so a larger section is not a version resource worth reading.
        private const int MaxResourceSectionSize = 64 * 1024 * 1024;

        public static readonly PeVersionInfo Empty = new(new Dictionary<string, string>(), 0, 0, 0, 0);

        private readonly IReadOnlyDictionary<string, string> _strings;

        public string? ProductName => GetString("ProductName");
        public string? FileVersion => GetString("FileVersion");
        public string? ProductVersion => GetString("ProductVersion");
        public string? CompanyName => GetString("CompanyName");
        public string? FileDescription => GetString("FileDescription");
        public int FileMajorPart { get; }
        public int FileMinorPart { get; }
        public int FileBuildPart { get; }
        public int FilePrivatePart { get; }

        private PeVersionInfo(IReadOnlyDictionary<string, string> strings, int major, int minor, int build, int privatePart)
        {
            _strings = strings;
            FileMajorPart = major;
            FileMinorPart = minor;
            FileBuildPart = build;
            FilePrivatePart = privatePart;
        }

        public string? GetString(string key) => _strings.TryGetValue(key, out string? value) ? value : null;

        // Like FileVersionInfo.GetVersionInfo, throws when the file cannot be opened,
        // and returns empty values when it is not a PE file or has no version resource.
        public static PeVersionInfo GetVersionInfo(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return Read(stream);
        }

        public static PeVersionInfo Read(byte[] image) => Read(new MemoryStream(image, writable: false));

        public static PeVersionInfo Read(Stream stream)
        {
            try
            {
                return ReadCore(stream) ?? Empty;
            }
            catch (Exception ex) when (ex is ArgumentException or IndexOutOfRangeException or OverflowException
                or EndOfStreamException or IOException or InvalidOperationException)
            {
                return Empty;
            }
        }

        private static PeVersionInfo? ReadCore(Stream stream)
        {
            byte[] header = ReadAt(stream, 0, (int)Math.Min(HeaderReadSize, stream.Length));
            if (header.Length < 0x40 || header[0] != (byte)'M' || header[1] != (byte)'Z')
                return null;

            int peOffset = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(0x3C));
            if (peOffset < 0 || peOffset + 24 > header.Length
                || BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(peOffset)) != 0x00004550)
                return null;

            int coffOffset = peOffset + 4;
            int sectionCount = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(coffOffset + 2));
            int optionalHeaderSize = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(coffOffset + 16));
            int optionalHeaderOffset = coffOffset + 20;

            ushort magic = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(optionalHeaderOffset));
            int dataDirectoryOffset = magic switch
            {
                Pe32Magic => optionalHeaderOffset + 96,
                Pe32PlusMagic => optionalHeaderOffset + 112,
                _ => -1
            };
            int resourceEntryOffset = dataDirectoryOffset + ResourceDirectoryIndex * 8;
            if (dataDirectoryOffset < 0 || resourceEntryOffset + 8 > optionalHeaderOffset + optionalHeaderSize)
                return null;

            uint resourceRva = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(resourceEntryOffset));
            if (resourceRva == 0)
                return null;

            // The resource tree's offsets are relative to its start, and its data entries hold RVAs,
            // so the whole section that contains it is read.
            int sectionTableOffset = optionalHeaderOffset + optionalHeaderSize;
            if (sectionTableOffset + sectionCount * 40 > header.Length)
                header = ReadAt(stream, 0, sectionTableOffset + sectionCount * 40);

            for (int i = 0; i < sectionCount; i++)
            {
                int entry = sectionTableOffset + i * 40;
                uint virtualSize = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(entry + 8));
                uint virtualAddress = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(entry + 12));
                uint rawSize = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(entry + 16));
                uint rawPointer = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(entry + 20));
                uint size = Math.Max(virtualSize, rawSize);

                if (resourceRva < virtualAddress || resourceRva >= virtualAddress + size)
                    continue;

                int readSize = (int)Math.Min(Math.Min(rawSize, (uint)MaxResourceSectionSize), (uint)Math.Max(0, stream.Length - rawPointer));
                byte[] section = ReadAt(stream, rawPointer, readSize);
                return ReadResourceTree(section, virtualAddress, resourceRva - virtualAddress);
            }

            return null;
        }

        private static PeVersionInfo? ReadResourceTree(byte[] section, uint sectionRva, uint rootOffset)
        {
            // The tree is type, then name, then language, and the first name and language are taken.
            uint? typeDirectory = FindChild(section, rootOffset, rootOffset, VersionResourceType);
            if (typeDirectory is not { } nameDirectory || (nameDirectory & SubdirectoryFlag) == 0)
                return null;

            uint? languageDirectory = FirstChild(section, rootOffset, nameDirectory & ~SubdirectoryFlag);
            if (languageDirectory is not { } language || (language & SubdirectoryFlag) == 0)
                return null;

            uint? dataEntry = FirstChild(section, rootOffset, language & ~SubdirectoryFlag);
            if (dataEntry is not { } dataOffset || (dataOffset & SubdirectoryFlag) != 0)
                return null;

            int entry = checked((int)(rootOffset + dataOffset));
            uint dataRva = BinaryPrimitives.ReadUInt32LittleEndian(section.AsSpan(entry));
            uint dataSize = BinaryPrimitives.ReadUInt32LittleEndian(section.AsSpan(entry + 4));
            int start = checked((int)(dataRva - sectionRva));
            int length = (int)Math.Min(dataSize, (uint)(section.Length - start));
            return ParseVersionInfo(section.AsSpan(start, length));
        }

        // Returns the OffsetToData of the entry with the given ID.
        private static uint? FindChild(byte[] section, uint rootOffset, uint directoryOffset, uint id)
        {
            int directory = checked((int)directoryOffset);
            int named = BinaryPrimitives.ReadUInt16LittleEndian(section.AsSpan(directory + 12));
            int ids = BinaryPrimitives.ReadUInt16LittleEndian(section.AsSpan(directory + 14));
            for (int i = named; i < named + ids; i++)
            {
                int entry = directory + 16 + i * 8;
                if (BinaryPrimitives.ReadUInt32LittleEndian(section.AsSpan(entry)) == id)
                    return BinaryPrimitives.ReadUInt32LittleEndian(section.AsSpan(entry + 4));
            }
            return null;
        }

        private static uint? FirstChild(byte[] section, uint rootOffset, uint directoryOffset)
        {
            int directory = checked((int)(rootOffset + directoryOffset));
            int count = BinaryPrimitives.ReadUInt16LittleEndian(section.AsSpan(directory + 12))
                + BinaryPrimitives.ReadUInt16LittleEndian(section.AsSpan(directory + 14));
            return count == 0 ? null : BinaryPrimitives.ReadUInt32LittleEndian(section.AsSpan(directory + 16 + 4));
        }

        private static PeVersionInfo? ParseVersionInfo(ReadOnlySpan<byte> data)
        {
            if (!TryReadBlock(data, out Block root) || root.Key != "VS_VERSION_INFO")
                return null;

            int major = 0, minor = 0, build = 0, privatePart = 0;
            ReadOnlySpan<byte> fixedInfo = data.Slice(root.ValueOffset, root.ValueLength);
            if (fixedInfo.Length >= 52 && BinaryPrimitives.ReadUInt32LittleEndian(fixedInfo) == FixedFileInfoSignature)
            {
                uint versionMs = BinaryPrimitives.ReadUInt32LittleEndian(fixedInfo[8..]);
                uint versionLs = BinaryPrimitives.ReadUInt32LittleEndian(fixedInfo[12..]);
                major = (int)(versionMs >> 16);
                minor = (int)(versionMs & 0xFFFF);
                build = (int)(versionLs >> 16);
                privatePart = (int)(versionLs & 0xFFFF);
            }

            var tables = new List<(string Language, Dictionary<string, string> Strings)>();
            string? translation = null;

            foreach (Block child in Children(data, root))
            {
                if (child.Key == "StringFileInfo")
                {
                    foreach (Block table in Children(data, child))
                    {
                        var strings = new Dictionary<string, string>(StringComparer.Ordinal);
                        foreach (Block entry in Children(data, table))
                        {
                            // A string's value length counts UTF-16 characters, including the terminating null.
                            int byteLength = Math.Min(entry.ValueLength * 2, entry.Start + entry.Length - entry.ValueOffset);
                            if (byteLength < 0)
                                continue;
                            strings[entry.Key] = Encoding.Unicode.GetString(data.Slice(entry.ValueOffset, byteLength)).TrimEnd('\0');
                        }
                        tables.Add((table.Key, strings));
                    }
                }
                else if (child.Key == "VarFileInfo")
                {
                    foreach (Block variable in Children(data, child))
                    {
                        if (variable.Key == "Translation" && variable.ValueLength >= 4)
                        {
                            ReadOnlySpan<byte> value = data.Slice(variable.ValueOffset, 4);
                            translation = $"{BinaryPrimitives.ReadUInt16LittleEndian(value):x4}{BinaryPrimitives.ReadUInt16LittleEndian(value[2..]):x4}";
                        }
                    }
                }
            }

            // Like Windows, prefers the table that the Translation names, then US English, then the first table.
            Dictionary<string, string> chosen =
                tables.FirstOrDefault(t => translation != null && t.Language.Equals(translation, StringComparison.OrdinalIgnoreCase)).Strings
                ?? tables.FirstOrDefault(t => t.Language.StartsWith("0409", StringComparison.OrdinalIgnoreCase)).Strings
                ?? tables.FirstOrDefault().Strings
                ?? new Dictionary<string, string>();

            return new PeVersionInfo(chosen, major, minor, build, privatePart);
        }

        private readonly record struct Block(int Start, int Length, string Key, int ValueOffset, int ValueLength, int ChildrenOffset);

        // Every block is wLength, wValueLength, wType, a null-terminated UTF-16 key, padding to 4 bytes, the value,
        // padding to 4 bytes, and then its child blocks.
        private static bool TryReadBlock(ReadOnlySpan<byte> data, out Block block, int start = 0)
        {
            block = default;
            if (start + 6 > data.Length)
                return false;

            int length = BinaryPrimitives.ReadUInt16LittleEndian(data[start..]);
            int valueLength = BinaryPrimitives.ReadUInt16LittleEndian(data[(start + 2)..]);
            int type = BinaryPrimitives.ReadUInt16LittleEndian(data[(start + 4)..]);
            if (length < 6 || start + length > data.Length)
                return false;

            int keyStart = start + 6;
            int keyEnd = keyStart;
            while (keyEnd + 1 < start + length && (data[keyEnd] != 0 || data[keyEnd + 1] != 0))
                keyEnd += 2;
            string key = Encoding.Unicode.GetString(data[keyStart..keyEnd]);

            int valueOffset = Align4(keyEnd + 2);
            // Text values (type 1) count characters, and binary values count bytes.
            int valueBytes = type == 1 ? valueLength * 2 : valueLength;
            int clampedValueLength = Math.Max(0, Math.Min(type == 1 ? valueLength : valueBytes, start + length - valueOffset));
            int childrenOffset = Align4(valueOffset + valueBytes);

            block = new Block(start, length, key, Math.Min(valueOffset, start + length), clampedValueLength, childrenOffset);
            return true;
        }

        private static List<Block> Children(ReadOnlySpan<byte> data, Block parent)
        {
            var children = new List<Block>();
            int offset = parent.ChildrenOffset;
            int end = parent.Start + parent.Length;
            while (offset < end && TryReadBlock(data[..end], out Block child, offset))
            {
                children.Add(child);
                offset = Align4(child.Start + child.Length);
            }
            return children;
        }

        private static int Align4(int value) => (value + 3) & ~3;

        private static byte[] ReadAt(Stream stream, long offset, int count)
        {
            var buffer = new byte[Math.Max(0, count)];
            stream.Position = offset;
            stream.ReadExactly(buffer);
            return buffer;
        }
    }
}
