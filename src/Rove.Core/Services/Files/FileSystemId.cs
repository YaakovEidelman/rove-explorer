namespace Rove.Core.Services;

/// <summary>Tells whether two paths live on the same mounted filesystem (so a move is a cheap rename).</summary>
public static class FileSystemId
{
    private const string MountInfo = "/proc/self/mountinfo";

    public static bool Same(string a, string b) => Same(a, b, ReadMounts());

    public static bool Same(string a, string b, IReadOnlyList<(string MountPoint, string Device)> mounts)
    {
        string? first = DeviceOf(a, mounts);
        string? second = DeviceOf(b, mounts);
        return first is not null && first == second;
    }

    /// <summary>The device (major:minor) of the longest mount point that contains <paramref name="path"/>.</summary>
    public static string? DeviceOf(string path, IReadOnlyList<(string MountPoint, string Device)> mounts)
    {
        string full;
        try
        {
            full = Path.GetFullPath(path);
        }
        catch (ArgumentException)
        {
            return null;
        }
        // Resolve what exists, so a not-yet-created destination still lands on its parent's mount.
        string? best = null;
        string? device = null;
        foreach ((string mountPoint, string dev) in mounts)
        {
            bool inside = mountPoint == "/"
                || full == mountPoint
                || full.StartsWith(mountPoint + "/", StringComparison.Ordinal);
            if (inside && (best is null || mountPoint.Length >= best.Length))
            {
                best = mountPoint;
                device = dev;
            }
        }
        return device;
    }

    public static List<(string MountPoint, string Device)> ReadMounts()
    {
        List<(string, string)> mounts = [];
        try
        {
            foreach (string line in File.ReadLines(MountInfo))
            {
                // id parent major:minor root mountpoint options ...
                string[] fields = line.Split(' ');
                if (fields.Length > 4)
                    mounts.Add((Unescape(fields[4]), fields[2]));
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return mounts;
    }

    private static string Unescape(string field) => field
        .Replace("\\040", " ", StringComparison.Ordinal)
        .Replace("\\011", "\t", StringComparison.Ordinal)
        .Replace("\\012", "\n", StringComparison.Ordinal)
        .Replace("\\134", "\\", StringComparison.Ordinal);
}
