using System.Runtime.Versioning;

namespace Rove.Core.Services;

/// <summary>
/// The default app for folders (<c>inode/directory</c>), as xdg-open and GLib resolve it: the
/// first mimeapps.list that names one wins, checking the desktop-specific file
/// (hyprland-mimeapps.list) before the generic one in each folder, the user's config first and
/// the system's last. Claiming edits only that one line, in the user file that wins.
/// </summary>
[SupportedOSPlatform("linux")]
public static class DefaultFileManager
{
    public const string Section = "Default Applications";
    public const string DirectoryKey = "inode/directory";

    public static string MimeAppsPath(string configHome) => Path.Combine(configHome, "mimeapps.list");

    public static IEnumerable<string> LookupFiles(DesktopDirs dirs)
    {
        IEnumerable<string> folders =
        [
            dirs.ConfigHome,
            .. dirs.ConfigDirs,
            Path.Combine(dirs.DataHome, "applications"),
            .. dirs.DataDirs.Select(dir => Path.Combine(dir, "applications")),
        ];
        foreach (string folder in folders.Distinct(StringComparer.Ordinal))
        {
            foreach (string desktop in dirs.Desktops)
                yield return Path.Combine(folder, $"{desktop}-mimeapps.list");
            yield return Path.Combine(folder, "mimeapps.list");
        }
    }

    private static IEnumerable<string> UserFiles(DesktopDirs dirs)
    {
        foreach (string desktop in dirs.Desktops)
            yield return Path.Combine(dirs.ConfigHome, $"{desktop}-mimeapps.list");
        yield return MimeAppsPath(dirs.ConfigHome);
    }

    public static string? CurrentDefault(DesktopDirs dirs)
    {
        foreach (string file in LookupFiles(dirs))
        {
            if (ValueIn(file) is { } value)
                return value;
        }
        return null;
    }

    public static PortalStatus CurrentStatus(DesktopDirs dirs, string desktopFileName)
    {
        string? current = CurrentDefault(dirs);
        return IniKeys.FirstEntry(current) == desktopFileName ? PortalStatus.OwnedByRove
            : current is not null ? PortalStatus.OwnedByOther
            : PortalStatus.NotInstalled;
    }

    public static bool Enable(DesktopDirs dirs, string statePath, string desktopFileName) =>
        CurrentStatus(dirs, desktopFileName) != PortalStatus.OwnedByRove
            && Claim(dirs, statePath, desktopFileName);

    public static bool Disable(DesktopDirs dirs, string statePath, string desktopFileName)
    {
        DefaultFileManagerState? state = DefaultFileManagerState.Read(statePath);
        if (state is null)
            return false;

        string target = state.MimeAppsPath ?? MimeAppsPath(dirs.ConfigHome);
        string text = LinkedFile.ReadIfPresent(target) ?? "";
        bool stillOurs = IniKeys.FirstEntry(IniKeys.Get(text, Section, DirectoryKey)) == desktopFileName;
        if (stillOurs && !LinkedFile.Write(target, IniKeys.Set(text, Section, DirectoryKey, state.PriorDefault)))
            return false;

        DefaultFileManagerState.Delete(statePath);
        return true;
    }

    private static bool Claim(DesktopDirs dirs, string statePath, string desktopFileName)
    {
        string target = UserFiles(dirs).FirstOrDefault(file => ValueIn(file) is not null)
            ?? MimeAppsPath(dirs.ConfigHome);
        string text = LinkedFile.ReadIfPresent(target) ?? "";
        string? priorInTarget = IniKeys.Get(text, Section, DirectoryKey);

        string[] fallback = IniKeys.Entries(CurrentDefault(dirs));
        string value = string.Join(';',
            new[] { desktopFileName }.Concat(fallback.Where(entry => entry != desktopFileName))
                .Distinct(StringComparer.Ordinal)) + ";";

        return DefaultFileManagerState.For(priorInTarget, target).Write(statePath)
            && LinkedFile.Write(target, IniKeys.Set(text, Section, DirectoryKey, value));
    }

    private static string? ValueIn(string file) =>
        LinkedFile.ReadIfPresent(file) is { } text ? IniKeys.Get(text, Section, DirectoryKey) : null;
}
