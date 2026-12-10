using Rove.Core.Services;

namespace Rove.Core.Tests;

/// <summary>
/// A scratch stand-in for a whole desktop's config: the user's config and data folders plus
/// system-wide ones (/etc/xdg, /etc, /usr/share), all under one temp folder, on Hyprland.
/// </summary>
public sealed class DesktopHome : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "rove-desktop-" + Guid.NewGuid().ToString("N"));

    public DesktopDirs Dirs { get; }

    public DesktopHome(params string[] desktops)
    {
        Dirs = new DesktopDirs(
            ConfigHome: Path.Combine(Root, "home", ".config"),
            DataHome: Path.Combine(Root, "home", ".local", "share"),
            ConfigDirs: [Path.Combine(Root, "etc", "xdg")],
            DataDirs: [Path.Combine(Root, "usr", "local", "share"), Path.Combine(Root, "usr", "share")],
            SysConfDir: Path.Combine(Root, "etc"),
            SystemDataDir: Path.Combine(Root, "usr", "share"),
            Desktops: desktops.Length > 0 ? desktops : ["hyprland"]);
    }

    public string StateDirectory => Path.Combine(Root, "home", ".local", "state", "rove");

    public string PortalStatePath => Path.Combine(StateDirectory, "portal-install.json");

    public string MimeStatePath => Path.Combine(StateDirectory, "mime-default.json");

    public string UserPortalFile(string name = "hyprland-portals.conf") =>
        Path.Combine(Dirs.ConfigHome, "xdg-desktop-portal", name);

    public string SystemPortalFile(string name = "hyprland-portals.conf") =>
        Path.Combine(Root, "usr", "share", "xdg-desktop-portal", name);

    public string UserMimeApps(string name = "mimeapps.list") => Path.Combine(Dirs.ConfigHome, name);

    public string SystemMimeApps => Path.Combine(Root, "usr", "share", "applications", "mimeapps.list");

    public static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch
        {
        }
    }
}
