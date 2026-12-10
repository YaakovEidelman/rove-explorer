namespace Rove.Core.Services;

public static class PathCompare
{
    private static readonly StringComparison _comparisonType = StringComparison.Ordinal;

    private static readonly StringComparer _comparer = StringComparer.Ordinal;

    public static StringComparison Comparison => _comparisonType;

    public static StringComparer Comparer => _comparer;

    public static bool PathMatches(string value, string compare)
    {
        return value.Equals(compare, _comparisonType);
    }

    public static string DefaultStartDirectory()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(home) && Directory.Exists(home))
            return home;
        return OSRootPath();
    }

    public static string OSRootPath()
    {
        return "/";
    }
}
