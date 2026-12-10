using System.Diagnostics;
using System.Runtime.Versioning;

namespace Rove.Core.Services;

[SupportedOSPlatform("linux")]
public static class PortalInstall
{
    public static string PortalFilePath(string dataHome) =>
        Path.Combine(dataHome, "xdg-desktop-portal", "portals", PortalFiles.PortalFileName);

    public static string ServiceFilePath(string dataHome) =>
        Path.Combine(dataHome, "dbus-1", "services", PortalFiles.ServiceFileName);

    public static void Advertise(string dataHome, string executable)
    {
        bool changed = AtomicFileWrite.WriteIfDifferent(PortalFilePath(dataHome), PortalFiles.PortalFileContents());
        changed |= AtomicFileWrite.WriteIfDifferent(ServiceFilePath(dataHome), PortalFiles.ServiceFileContents(executable));
        if (changed)
            SessionBus.ReloadConfig();
    }

    public static void Withdraw(string dataHome, string portalExecutable)
    {
        StopRunning(portalExecutable);
        bool changed = AtomicFileWrite.TryDelete(PortalFilePath(dataHome));
        changed |= AtomicFileWrite.TryDelete(ServiceFilePath(dataHome));
        if (changed)
            SessionBus.ReloadConfig();
    }

    public static PortalStatus CurrentStatus(DesktopDirs dirs, string roveName)
    {
        string? chooser = PortalConfig.FileChooserValue(dirs);
        return IniKeys.FirstEntry(chooser) == roveName ? PortalStatus.OwnedByRove
            : chooser is not null ? PortalStatus.OwnedByOther
            : PortalStatus.NotInstalled;
    }

    public static bool HasAskedAboutDefault(string askedPath) => File.Exists(askedPath);

    public static void MarkAskedAboutDefault(string askedPath)
    {
        try
        {
            if (Path.GetDirectoryName(askedPath) is { Length: > 0 } parent)
                Directory.CreateDirectory(parent);
            File.WriteAllText(askedPath, "");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static bool Enable(
        DesktopDirs dirs, string statePath, string executable, string roveName,
        Action? restartDesktopPortal = null)
    {
        Advertise(dirs.DataHome, executable);
        bool claimed = CurrentStatus(dirs, roveName) != PortalStatus.OwnedByRove
            && ClaimNow(dirs, statePath, roveName);
        if (claimed)
            restartDesktopPortal?.Invoke();
        return claimed;
    }

    public static bool Disable(
        DesktopDirs dirs, string statePath, string portalExecutable, string roveName,
        Action? restartDesktopPortal = null)
    {
        bool reverted = RevertBackend(dirs, statePath, roveName);
        Withdraw(dirs.DataHome, portalExecutable);
        if (reverted)
            restartDesktopPortal?.Invoke();
        return reverted;
    }

    /// <summary>
    /// Puts the file chooser back the way Rove found it. Only Rove's own line is touched: if
    /// something else has taken the file chooser since, it is left alone, and every other line in
    /// the file — added before or after the claim — stays.
    /// </summary>
    public static bool RevertBackend(DesktopDirs dirs, string statePath, string roveName)
    {
        PortalInstallState? state = PortalInstallState.Read(statePath);
        if (state is null)
            return false;

        bool reverted = state.IsWholeFileBackup
            ? RevertWholeFile(state, dirs)
            : RevertKey(state, roveName);
        if (reverted)
            PortalInstallState.Delete(statePath);
        return reverted;
    }

    private static bool RevertKey(PortalInstallState state, string roveName)
    {
        if (state.ConfigPath is not { Length: > 0 } target || LinkedFile.ReadIfPresent(target) is not { } current)
            return true;

        if (IniKeys.FirstEntry(IniKeys.Get(current, PortalConfig.Section, PortalConfig.FileChooserKey)) != roveName)
            return true;

        if (state.CreatedFile && current == state.WrittenContent)
            return LinkedFile.Delete(target);

        return LinkedFile.Write(target,
            IniKeys.Set(current, PortalConfig.Section, PortalConfig.FileChooserKey, state.PriorValue));
    }

    private static bool RevertWholeFile(PortalInstallState state, DesktopDirs dirs)
    {
        string target = state.ConfigPath is { Length: > 0 } claimed
            ? claimed
            : Path.Combine(PortalConfig.UserFolder(dirs), "portals.conf");
        return state.PriorContent is null ? LinkedFile.Delete(target) || !File.Exists(target)
            : LinkedFile.Write(target, state.PriorContent);
    }

    private static bool ClaimNow(DesktopDirs dirs, string statePath, string roveName)
    {
        string? effective = PortalConfig.Effective(dirs);
        string target = PortalConfig.UserTarget(dirs, effective);
        bool created = !File.Exists(target);
        string source = (created ? effective : target) is { } from ? LinkedFile.ReadIfPresent(from) ?? "" : "";

        string? priorInTarget = created ? null : IniKeys.Get(source, PortalConfig.Section, PortalConfig.FileChooserKey);
        string value = PortalConfig.ClaimValue(
            roveName,
            IniKeys.Get(source, PortalConfig.Section, PortalConfig.FileChooserKey),
            IniKeys.Get(source, PortalConfig.Section, PortalConfig.DefaultKey));
        string written = IniKeys.Set(source, PortalConfig.Section, PortalConfig.FileChooserKey, value);

        return PortalInstallState.ForKeyEdit(target, created, priorInTarget, written).Write(statePath)
            && LinkedFile.Write(target, written);
    }

    /// <summary>
    /// Stops any running rove-portal. The desktop starts it again on the next request, reading
    /// the current service files.
    /// </summary>
    public static void StopRunning(string portalExecutable)
    {
        try
        {
            foreach (string procDir in Directory.EnumerateDirectories("/proc"))
            {
                if (!int.TryParse(Path.GetFileName(procDir), out int pid))
                    continue;

                string? exe;
                try
                {
                    exe = new FileInfo(Path.Combine(procDir, "exe")).LinkTarget;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    continue;
                }

                if (exe != portalExecutable && exe != portalExecutable + " (deleted)")
                    continue;

                try
                {
                    Process.GetProcessById(pid).Kill();
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static void RestartDesktopPortal()
    {
        if (!SessionBus.RestartUserUnit("xdg-desktop-portal.service"))
            SessionBus.KillOwner("org.freedesktop.portal.Desktop");
    }
}
