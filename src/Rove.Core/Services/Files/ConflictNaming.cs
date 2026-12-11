namespace Rove.Core.Services;

/// <summary>Picks free names for "keep both": <c>name (2).ext</c>, folders <c>name (2)</c>.</summary>
public static class ConflictNaming
{
    public static string UniquePath(string directory, string name, bool isDirectory)
    {
        string stem = isDirectory ? name : Path.GetFileNameWithoutExtension(name);
        string ext = isDirectory ? "" : Path.GetExtension(name);
        // A dotfile such as ".bashrc" has no stem: treat the whole name as the stem.
        if (stem.Length == 0)
        {
            stem = name;
            ext = "";
        }
        string candidate = Path.Combine(directory, name);
        for (int n = 2; Exists(candidate); n++)
            candidate = Path.Combine(directory, $"{stem} ({n}){ext}");
        return candidate;
    }

    private static bool Exists(string path) => Directory.Exists(path) || File.Exists(path)
        || new FileInfo(path).LinkTarget is not null;
}
