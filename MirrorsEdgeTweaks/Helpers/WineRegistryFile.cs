using System.Globalization;
using System.Text;

namespace MirrorsEdgeTweaks.Helpers
{
    public enum WineRegistryValueKind
    {
        String,
        ExpandString,
        Other
    }

    // Reads and writes string values in a Wine registry file such as a prefix's system.reg.
    // Each key is a line like [Software\\EA Games\\Mirror's Edge] 1796778215, followed by its values,
    // such as "Locale"="en_US", until a blank line.
    // Wine loads the file when the prefix starts and saves it when the prefix stops,
    // so a change made while the prefix runs is lost; callers write only while the game is closed.
    internal sealed class WineRegistryFile
    {
        private const string Header = "WINE REGISTRY Version 2";

        private readonly string _path;

        public WineRegistryFile(string path) => _path = path;

        // Key paths use single backslashes, relative to the file's root, such as Software\Wow6432Node\EA Games\Mirror's Edge.
        public (WineRegistryValueKind Kind, string Value)? ReadValue(string keyPath, string valueName)
        {
            if (!File.Exists(_path))
                return null;

            string[] lines = File.ReadAllLines(_path);
            int keyLine = FindKey(lines, keyPath);
            if (keyLine < 0)
                return null;

            int valueLine = FindValue(lines, keyLine, valueName, out _);
            return valueLine < 0 ? null : ParseValue(lines[valueLine], valueName);
        }

        public string? ReadString(string keyPath, string valueName) =>
            ReadValue(keyPath, valueName) is { Kind: WineRegistryValueKind.String or WineRegistryValueKind.ExpandString } value
                ? value.Value
                : null;

        // Lists a key's direct subkeys by name.
        public IReadOnlyList<string> GetSubKeyNames(string keyPath)
        {
            if (!File.Exists(_path))
                return Array.Empty<string>();

            string prefix = keyPath.TrimEnd('\\') + "\\";
            var names = new List<string>();
            foreach (string line in File.ReadLines(_path))
            {
                if (TryParseKeyLine(line, out string key)
                    && key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && key.IndexOf('\\', prefix.Length) < 0)
                {
                    names.Add(key[prefix.Length..]);
                }
            }
            return names;
        }

        // Sets a string value, creating the key when it is missing.
        public void WriteString(string keyPath, string valueName, string value)
        {
            if (!File.Exists(_path))
                throw new FileNotFoundException("The Wine prefix has no registry file.", _path);

            var lines = File.ReadAllLines(_path).ToList();
            string valueLineText = $"{Quote(valueName)}={Quote(value)}";

            int keyLine = FindKey(lines, keyPath);
            if (keyLine < 0)
            {
                if (lines.Count > 0 && lines[^1].Length != 0)
                    lines.Add(string.Empty);
                long unixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                lines.Add($"[{EscapeKey(keyPath)}] {unixTime}");
                lines.Add($"#time={DateTime.UtcNow.ToFileTimeUtc():x}");
                lines.Add(valueLineText);
                lines.Add(string.Empty);
            }
            else
            {
                int valueLine = FindValue(lines, keyLine, valueName, out int insertAt);
                if (valueLine < 0)
                {
                    lines.Insert(insertAt, valueLineText);
                }
                else
                {
                    // A long value continues on the following lines after a trailing backslash.
                    int last = valueLine;
                    while (lines[last].EndsWith('\\') && last + 1 < lines.Count)
                        last++;
                    lines.RemoveRange(valueLine, last - valueLine + 1);
                    lines.Insert(valueLine, valueLineText);
                }
            }

            string temp = _path + ".metweaks-tmp";
            File.WriteAllText(temp, string.Join('\n', lines) + "\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temp, _path, overwrite: true);
        }

        public static bool IsRegistryFile(string path)
        {
            try
            {
                using var reader = new StreamReader(path);
                return reader.ReadLine()?.StartsWith(Header, StringComparison.Ordinal) == true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }

        private static int FindKey(IReadOnlyList<string> lines, string keyPath)
        {
            string wanted = keyPath.Trim('\\');
            for (int i = 0; i < lines.Count; i++)
            {
                if (TryParseKeyLine(lines[i], out string key) && key.Equals(wanted, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        // Returns the value's line, or -1 and the line to insert a new value at, which is the end of the key's block.
        private static int FindValue(IReadOnlyList<string> lines, int keyLine, string valueName, out int insertAt)
        {
            int i = keyLine + 1;
            for (; i < lines.Count && lines[i].Length != 0 && !lines[i].StartsWith('['); i++)
            {
                if (lines[i].StartsWith('"') && TryParseQuoted(lines[i], 0, out string name, out _)
                    && name.Equals(valueName, StringComparison.OrdinalIgnoreCase))
                {
                    insertAt = i;
                    return i;
                }
            }
            insertAt = i;
            return -1;
        }

        private static bool TryParseKeyLine(string line, out string key)
        {
            key = string.Empty;
            if (!line.StartsWith('['))
                return false;

            int end = line.IndexOf(']');
            if (end < 0)
                return false;

            key = UnescapeKey(line[1..end]);
            return true;
        }

        private static (WineRegistryValueKind, string)? ParseValue(string line, string valueName)
        {
            if (!TryParseQuoted(line, 0, out _, out int afterName) || afterName >= line.Length || line[afterName] != '=')
                return null;

            int valueStart = afterName + 1;
            if (valueStart < line.Length && line[valueStart] == '"'
                && TryParseQuoted(line, valueStart, out string text, out _))
            {
                return (WineRegistryValueKind.String, text);
            }

            const string expandPrefix = "str(2):";
            if (string.CompareOrdinal(line, valueStart, expandPrefix, 0, expandPrefix.Length) == 0
                && TryParseQuoted(line, valueStart + expandPrefix.Length, out string expand, out _))
            {
                return (WineRegistryValueKind.ExpandString, expand);
            }

            return (WineRegistryValueKind.Other, line[valueStart..]);
        }

        // Reads a quoted string that starts at start, with Wine's escapes, and returns the index after its closing quote.
        private static bool TryParseQuoted(string line, int start, out string value, out int end)
        {
            value = string.Empty;
            end = start;
            if (start >= line.Length || line[start] != '"')
                return false;

            var builder = new StringBuilder();
            for (int i = start + 1; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    value = builder.ToString();
                    end = i + 1;
                    return true;
                }

                if (c != '\\' || i + 1 >= line.Length)
                {
                    builder.Append(c);
                    continue;
                }

                char escaped = line[++i];
                switch (escaped)
                {
                    case 'n': builder.Append('\n'); break;
                    case 'r': builder.Append('\r'); break;
                    case 't': builder.Append('\t'); break;
                    case '0': builder.Append('\0'); break;
                    case 'x':
                        int digits = 0;
                        while (digits < 4 && i + 1 + digits < line.Length && Uri.IsHexDigit(line[i + 1 + digits]))
                            digits++;
                        if (digits == 0)
                        {
                            builder.Append('x');
                            break;
                        }
                        builder.Append((char)int.Parse(line.AsSpan(i + 1, digits), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += digits;
                        break;
                    default: builder.Append(escaped); break;
                }
            }
            return false;
        }

        private static string Quote(string text)
        {
            var builder = new StringBuilder("\"");
            foreach (char c in text)
            {
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '"': builder.Append("\\\""); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    case '\0': builder.Append("\\0"); break;
                    default:
                        if (c < 0x20 || c > 0x7E)
                            builder.Append("\\x").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            builder.Append(c);
                        break;
                }
            }
            return builder.Append('"').ToString();
        }

        private static string EscapeKey(string keyPath) => keyPath.Trim('\\').Replace("\\", "\\\\");

        private static string UnescapeKey(string escaped)
        {
            var builder = new StringBuilder();
            for (int i = 0; i < escaped.Length; i++)
            {
                if (escaped[i] == '\\' && i + 1 < escaped.Length)
                    i++;
                builder.Append(escaped[i]);
            }
            return builder.ToString();
        }
    }
}
