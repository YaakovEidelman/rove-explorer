using Rove.Core.Protocol;

namespace Rove.Core.Services;

public static class TrashService
{
    public static bool IsSupported => OperatingSystem.IsLinux();

    public static string DisplayName => "Trash";

    public static string? BrowsePath => OperatingSystem.IsLinux() ? LinuxTrash.BrowsePath() : null;

    public static CommandResult<OpResult[]> RestoreTrashedPaths(string[] paths)
    {
        if (!OperatingSystem.IsLinux())
        {
            return CommandResult<OpResult[]>.Fail("trash_unsupported",
                $"The {DisplayName} cannot be put back from here on this system.");
        }
        return CommandResult<OpResult[]>.Ok(LinuxTrash.RestoreTrashedPaths(paths));
    }

    public static void ForgetRecord(string path)
    {
        if (OperatingSystem.IsLinux())
            LinuxTrash.ForgetRecord(path);
    }

    public static CommandResult<string?> MoveToTrash(string[] paths)
    {
        if (paths.Length == 0)
            return CommandResult<string?>.Ok(null);
        if (OperatingSystem.IsLinux())
            return LinuxTrash.MoveToTrash(paths);
        return CommandResult<string?>.Fail("trash_unsupported", "There is no trash to use on this system.");
    }

    public static CommandResult<string[]> RestoreFromTrash(string[] paths)
    {
        if (paths.Length == 0)
            return CommandResult<string[]>.Ok([]);
        if (OperatingSystem.IsLinux())
            return LinuxTrash.RestoreFromTrash(paths);
        return CommandResult<string[]>.Fail("trash_unsupported", "There is no trash to use on this system.");
    }
}
