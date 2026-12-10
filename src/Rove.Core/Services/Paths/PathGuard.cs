namespace Rove.Core.Services;

public static class PathGuard
{
    private static readonly char[] _invalidChars = Path.GetInvalidFileNameChars();

    public static string? Validate(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "empty_name";
        if (name == "." || name == "..")
            return "invalid_name";
        if (name.IndexOfAny(_invalidChars) >= 0)
            return "invalid_characters";
        if (name.Contains('/') || name.Contains('\\') || name.Contains(':'))
            return "invalid_characters";
        return null;
    }

    public static string? SafeCombine(string directory, string name, out string? reason)
    {
        reason = Validate(name);
        if (reason is not null)
            return null;

        string combined = Path.GetFullPath(Path.Combine(directory, name));
        string root = Path.GetFullPath(directory);
        if (!root.EndsWith(Path.DirectorySeparatorChar))
            root += Path.DirectorySeparatorChar;

        if (!combined.StartsWith(root, StringComparison.Ordinal))
        {
            reason = "path_escapes_directory";
            return null;
        }
        return combined;
    }

    public static bool IsSameOrDescendant(string ancestor, string candidate)
    {
        const StringComparison cmp = StringComparison.Ordinal;

        string a = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ancestor));
        string c = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate));

        if (string.Equals(a, c, cmp))
            return true;
        return c.StartsWith(a + Path.DirectorySeparatorChar, cmp)
            || c.StartsWith(a + Path.AltDirectorySeparatorChar, cmp);
    }
}
