using System.Runtime.Versioning;

namespace Rove.Core.Services;

/// <summary>
/// Finds the portals.conf file xdg-desktop-portal actually reads, the way it does: folder by
/// folder from the user's config down to the system's, and within each folder the
/// desktop-specific file (hyprland-portals.conf) before the generic portals.conf. The first file
/// found wins outright, so a user file shadows the system one completely.
/// </summary>
[SupportedOSPlatform("linux")]
public static class PortalConfig
{
    public const string Section = "preferred";

    public const string FileChooserKey = "org.freedesktop.impl.portal.FileChooser";

    public const string DefaultKey = "default";

    private const string Folder = "xdg-desktop-portal";

    public static IEnumerable<string> SearchFolders(DesktopDirs dirs)
    {
        yield return UserFolder(dirs);
        foreach (string dir in dirs.ConfigDirs)
            yield return Path.Combine(dir, Folder);
        yield return Path.Combine(dirs.SysConfDir, Folder);
        yield return Path.Combine(dirs.DataHome, Folder);
        foreach (string dir in dirs.DataDirs)
            yield return Path.Combine(dir, Folder);
        yield return Path.Combine(dirs.SystemDataDir, Folder);
    }

    public static string UserFolder(DesktopDirs dirs) => Path.Combine(dirs.ConfigHome, Folder);

    public static IEnumerable<string> FileNames(DesktopDirs dirs)
    {
        foreach (string desktop in dirs.Desktops)
            yield return $"{desktop}-portals.conf";
        yield return "portals.conf";
    }

    /// <summary>The config file xdg-desktop-portal uses, or null when there is none anywhere.</summary>
    public static string? Effective(DesktopDirs dirs)
    {
        foreach (string folder in SearchFolders(dirs).Distinct(StringComparer.Ordinal))
        {
            foreach (string name in FileNames(dirs))
            {
                string path = Path.Combine(folder, name);
                if (File.Exists(path))
                    return path;
            }
        }
        return null;
    }

    /// <summary>
    /// The file Rove should edit: the effective one when it is already the user's own, otherwise a
    /// new user file for this desktop that starts as a copy of the effective one, so creating it
    /// changes nothing but the file chooser.
    /// </summary>
    public static string UserTarget(DesktopDirs dirs, string? effective)
    {
        string userFolder = UserFolder(dirs);
        if (effective is not null && Path.GetDirectoryName(effective) == userFolder)
            return effective;
        string name = dirs.Desktops.Count > 0 ? $"{dirs.Desktops[0]}-portals.conf" : "portals.conf";
        return Path.Combine(userFolder, name);
    }

    public static string? FileChooserValue(DesktopDirs dirs) =>
        Effective(dirs) is { } path && LinkedFile.ReadIfPresent(path) is { } text
            ? IniKeys.Get(text, Section, FileChooserKey)
            : null;

    /// <summary>
    /// Rove first, then whatever handled the file chooser before, so dialogs still open if Rove is
    /// ever removed without giving the default back.
    /// </summary>
    public static string ClaimValue(string roveName, string? priorChooser, string? priorDefault)
    {
        string[] fallback = IniKeys.Entries(priorChooser ?? priorDefault);
        return string.Join(';',
            new[] { roveName }
                .Concat(fallback.Where(entry => entry != roveName && entry != "none" && entry != "*"))
                .Distinct(StringComparer.Ordinal));
    }
}
