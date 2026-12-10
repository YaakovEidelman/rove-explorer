namespace Rove.Core.Services;

/// <summary>
/// Reads and writes config files that may be symlinks (dotfile managers often link them in).
/// Writing goes to the file the link points at, so the link itself survives.
/// </summary>
public static class LinkedFile
{
    public static string? ReadIfPresent(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static bool Write(string path, string contents)
    {
        try
        {
            string target = Resolve(path);
            if (Path.GetDirectoryName(target) is { Length: > 0 } parent)
                Directory.CreateDirectory(parent);
            File.WriteAllText(target, contents);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static bool Delete(string path)
    {
        try
        {
            if (!File.Exists(path))
                return false;
            File.Delete(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string Resolve(string path)
    {
        FileInfo info = new(path);
        if (info.LinkTarget is null)
            return path;
        return info.ResolveLinkTarget(returnFinalTarget: true) is { } final ? final.FullName : path;
    }
}
