using Rove.Core.Services;
using System.Runtime.Versioning;

namespace Rove.UI.Services;

/// <summary>
/// Makes Rove the default for folders, other apps' Open/Save dialogs and "Show in folder", and
/// gives all of it back. Every change touches only Rove's own lines and files, and records what
/// was there before. See docs/file-picker-portal.md.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class FilePickerPortal
{
    public const string ClaimWarning =
        "Make Rove the default for folders, other apps' Open/Save dialogs, and Show in Folder? "
        + "This restarts the desktop portal and closes a file manager that is running in the background.";

    private readonly DesktopDirs _dirs;
    private readonly string _statePath;
    private readonly string _askedPath;
    private readonly string _mimeStatePath;
    private readonly string _executable;
    private readonly string _desktopFileName;
    private readonly ISessionEnvironment _session;
    private readonly Action? _restartDesktopPortal;
    private readonly Action? _reclaimFileManagerBus;

    public FilePickerPortal() : this(
        DesktopDirs.ForHost(),
        RovePaths.StateDirectory,
        LinuxInstall.PortalBinaryPath(LinuxInstall.LibDirectory),
        LinuxInstall.AppId + ".desktop",
        new SystemdSessionEnvironment(),
        PortalInstall.RestartDesktopPortal,
        FileManagerBusInstall.ReclaimNow)
    {
    }

    public FilePickerPortal(
        DesktopDirs dirs, string stateDirectory, string executable, string desktopFileName,
        ISessionEnvironment session, Action? restartDesktopPortal = null, Action? reclaimFileManagerBus = null)
    {
        _dirs = dirs;
        _statePath = Path.Combine(stateDirectory, "portal-install.json");
        _askedPath = Path.Combine(stateDirectory, "portal-asked.json");
        _mimeStatePath = Path.Combine(stateDirectory, "mime-default.json");
        _executable = executable;
        _desktopFileName = desktopFileName;
        _session = session;
        _restartDesktopPortal = restartDesktopPortal;
        _reclaimFileManagerBus = reclaimFileManagerBus;
    }

    public PortalStatus Status
    {
        get
        {
            PortalStatus dialogs = PortalInstall.CurrentStatus(_dirs, PortalFiles.PreferredName);
            PortalStatus folders = DefaultFileManager.CurrentStatus(_dirs, _desktopFileName);
            if (dialogs == PortalStatus.OwnedByRove && folders == PortalStatus.OwnedByRove)
                return PortalStatus.OwnedByRove;
            if (dialogs == PortalStatus.OwnedByRove || folders == PortalStatus.OwnedByRove)
                return PortalStatus.PartlyRove;
            if (dialogs == PortalStatus.OwnedByOther || folders == PortalStatus.OwnedByOther)
                return PortalStatus.OwnedByOther;
            return PortalStatus.NotInstalled;
        }
    }

    public bool HasAskedAboutDefault => PortalInstall.HasAskedAboutDefault(_askedPath);

    public void MarkAskedAboutDefault() => PortalInstall.MarkAskedAboutDefault(_askedPath);

    // Folders and Show in Folder come first: claiming dialogs restarts the desktop portal, which
    // can start rove-portal straight away, and rove-portal only takes Show in Folder if its
    // service file is already there when it starts.
    public bool Enable()
    {
        bool folders = DefaultFileManager.Enable(_dirs, _mimeStatePath, _desktopFileName);
        if (DefaultFileManager.CurrentStatus(_dirs, _desktopFileName) == PortalStatus.OwnedByRove)
        {
            bool newlyInstalled = FileManagerBusInstall.Install(_dirs.DataHome, _executable);
            if (folders)
                _reclaimFileManagerBus?.Invoke();
            if (newlyInstalled)
                PortalInstall.StopRunning(_executable);
        }
        bool dialogs = PortalInstall.Enable(
            _dirs, _statePath, _executable, PortalFiles.PreferredName, _restartDesktopPortal);
        PortalEnvironment.Apply(_dirs.ConfigHome, _session);
        return dialogs || folders;
    }

    public bool Disable()
    {
        bool dialogs = PortalInstall.Disable(
            _dirs, _statePath, _executable, PortalFiles.PreferredName, _restartDesktopPortal);
        bool folders = DefaultFileManager.Disable(_dirs, _mimeStatePath, _desktopFileName);
        FileManagerBusInstall.Withdraw(_dirs.DataHome);
        PortalEnvironment.Remove(_dirs.ConfigHome, _session);
        return dialogs || folders;
    }

    public void AdvertiseInBackground()
    {
        PortalInstall.Advertise(_dirs.DataHome, _executable);
        if (DefaultFileManager.CurrentStatus(_dirs, _desktopFileName) == PortalStatus.OwnedByRove)
            FileManagerBusInstall.Install(_dirs.DataHome, _executable);
    }
}
