namespace Rove.Core.Services;

/// <summary>
/// Reads and changes one key in one section of a desktop-style INI file (portals.conf,
/// mimeapps.list) while leaving every other line, comment and section exactly as it was.
/// </summary>
public static class IniKeys
{
    public static string? Get(string text, string section, string key)
    {
        string[] lines = SplitLines(text);
        (int start, int end) = FindSection(lines, section);
        int index = FindKey(lines, start, end, key);
        return index < 0 ? null : ValueOf(lines[index]);
    }

    public static string Set(string text, string section, string key, string? value)
    {
        List<string> lines = [.. SplitLines(text)];
        (int start, int end) = FindSection(lines, section);
        int index = FindKey(lines, start, end, key);

        if (value is null)
        {
            if (index >= 0)
                lines.RemoveAt(index);
        }
        else if (index >= 0)
            lines[index] = $"{key}={value}";
        else if (start >= 0)
        {
            int insertAt = end;
            while (insertAt > start + 1 && lines[insertAt - 1].Trim().Length == 0)
                insertAt--;
            lines.Insert(insertAt, $"{key}={value}");
        }
        else
        {
            if (lines.Count > 0 && lines[^1].Trim().Length > 0)
                lines.Add("");
            lines.Add($"[{section}]");
            lines.Add($"{key}={value}");
        }

        return string.Join('\n', lines) + "\n";
    }

    public static string[] Entries(string? value) =>
        value is null ? [] : value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static string? FirstEntry(string? value) => Entries(value) is { Length: > 0 } entries ? entries[0] : null;

    private static string[] SplitLines(string text)
    {
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        if (normalized.EndsWith('\n'))
            normalized = normalized[..^1];
        return normalized.Length == 0 ? [] : normalized.Split('\n');
    }

    private static (int Start, int End) FindSection(IReadOnlyList<string> lines, string section)
    {
        string header = $"[{section}]";
        int start = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Trim() == header)
            {
                start = i;
                break;
            }
        }
        if (start < 0)
            return (-1, -1);
        for (int i = start + 1; i < lines.Count; i++)
        {
            if (lines[i].TrimStart().StartsWith('['))
                return (start, i);
        }
        return (start, lines.Count);
    }

    private static int FindKey(IReadOnlyList<string> lines, int start, int end, string key)
    {
        if (start < 0)
            return -1;
        for (int i = start + 1; i < end; i++)
        {
            string line = lines[i];
            int equals = line.IndexOf('=');
            if (equals > 0 && !line.TrimStart().StartsWith('#') && line[..equals].Trim() == key)
                return i;
        }
        return -1;
    }

    private static string ValueOf(string line) => line[(line.IndexOf('=') + 1)..].Trim();
}
