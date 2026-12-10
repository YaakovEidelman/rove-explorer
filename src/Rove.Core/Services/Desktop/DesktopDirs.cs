using System.Runtime.Versioning;

namespace Rove.Core.Services;

/// <summary>
/// Where the desktop keeps the files that decide which app handles what: the user's own config
/// and data folders, the system-wide ones below them, and which desktop is running. Everything
/// that reads or changes those defaults takes one of these, so tests can point it at a scratch
/// folder instead of the real system.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed record DesktopDirs(
    string ConfigHome,
    string DataHome,
    IReadOnlyList<string> ConfigDirs,
    IReadOnlyList<string> DataDirs,
    string SysConfDir,
    string SystemDataDir,
    IReadOnlyList<string> Desktops)
{
    public static DesktopDirs ForHost() => new(
        XdgPaths.ConfigHome,
        XdgPaths.DataHome,
        SplitDirs(Environment.GetEnvironmentVariable("XDG_CONFIG_DIRS"), "/etc/xdg"),
        SplitDirs(Environment.GetEnvironmentVariable("XDG_DATA_DIRS"), "/usr/local/share:/usr/share"),
        "/etc",
        "/usr/share",
        DesktopNames(XdgPaths.CurrentDesktop));

    public static IReadOnlyList<string> DesktopNames(string? currentDesktop) =>
    [
        .. (currentDesktop ?? "")
            .Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(name => name.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal),
    ];

    private static IReadOnlyList<string> SplitDirs(string? value, string fallback) =>
        (value is { Length: > 0 } ? value : fallback).Split(':', StringSplitOptions.RemoveEmptyEntries);
}
