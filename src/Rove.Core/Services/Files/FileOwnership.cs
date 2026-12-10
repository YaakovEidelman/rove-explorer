namespace Rove.Core.Services;

public readonly record struct FileOwnership(string? Owner, string? Group)
{
    public static FileOwnership Read(FileSystemInfo info)
    {
        if (OperatingSystem.IsLinux())
            return LinuxFileOwnership.Read(info.FullName);
        if (OperatingSystem.IsWindows())
            return WindowsFileOwnership.Read(info);
        return default;
    }
}
