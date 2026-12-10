namespace Rove.Core.Services;

public static class StartLocation
{
    /// <summary><c>rove --select PATH</c> opens PATH's folder with PATH highlighted.</summary>
    public const string SelectFlag = "--select";

    public static string From(string[]? args, Func<string, bool> isDirectory, Func<string, bool> isFile) =>
        ExplicitTarget(args, isDirectory, isFile) ?? PathCompare.DefaultStartDirectory();

    /// <summary>
    /// The item to highlight when Rove opens: the path after <c>--select</c>, or a file given as
    /// the target (which opens in its folder).
    /// </summary>
    public static string? ExplicitHighlight(string[]? args, Func<string, bool> isDirectory, Func<string, bool> isFile)
    {
        string[] list = args ?? [];
        int select = Array.IndexOf(list, SelectFlag);
        if (select >= 0 && select + 1 < list.Length && Resolve(list[select + 1]) is { } selected
            && (isDirectory(selected) || isFile(selected)))
            return selected;

        foreach (string arg in Targets(list))
        {
            if (Resolve(arg) is not { } path)
                continue;
            if (isDirectory(path))
                return null;
            if (isFile(path))
                return path;
        }
        return null;
    }

    public static string? ExplicitTarget(string[]? args, Func<string, bool> isDirectory, Func<string, bool> isFile)
    {
        string[] list = args ?? [];
        int select = Array.IndexOf(list, SelectFlag);
        if (select >= 0 && select + 1 < list.Length && Resolve(list[select + 1]) is { } selected
            && (isDirectory(selected) || isFile(selected))
            && Path.GetDirectoryName(selected.TrimEnd('/')) is { Length: > 0 } selectedParent)
            return selectedParent;

        foreach (string arg in Targets(list))
        {
            if (Resolve(arg) is not { } path)
                continue;

            if (isDirectory(path))
                return path;

            if (isFile(path) && Path.GetDirectoryName(path) is { Length: > 0 } parent)
                return parent;
        }
        return null;
    }

    private static IEnumerable<string> Targets(string[] args)
    {
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == SelectFlag)
            {
                i++;
                continue;
            }
            if (args[i].Length > 0 && args[i][0] != '-')
                yield return args[i];
        }
    }

    private static string? Resolve(string arg)
    {
        try
        {
            if (Uri.TryCreate(arg, UriKind.Absolute, out Uri? uri) && uri.Scheme == Uri.UriSchemeFile)
                return Path.GetFullPath(uri.LocalPath);
            return Path.GetFullPath(arg);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }
}
