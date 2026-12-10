using Rove.Core.Services;
using Rove.UI.Services;
using Rove.UI.ViewModels;
using Xunit;

namespace Rove.UI.Tests;

public sealed class SettingsPortalConfirmTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "rove-settings-portal-confirm-" + Guid.NewGuid().ToString("N"));

    private SettingsViewModel New(out FilePickerPortal portal, out ConfirmViewModel confirm)
    {
        portal = new FilePickerPortal(
            new DesktopDirs(
                ConfigHome: Path.Combine(_root, "config"),
                DataHome: Path.Combine(_root, "share"),
                ConfigDirs: [Path.Combine(_root, "etc", "xdg")],
                DataDirs: [Path.Combine(_root, "usr", "share")],
                SysConfDir: Path.Combine(_root, "etc"),
                SystemDataDir: Path.Combine(_root, "usr", "share"),
                Desktops: ["hyprland"]),
            Path.Combine(_root, "state"),
            "/opt/rove/rove-portal",
            "rove.desktop",
            new FakeSessionEnvironment());
        SettingsStore store = new(Path.Combine(_root, "settings.json"));
        CommandRegistry registry = new(KeymapLoad.Empty);
        confirm = new ConfirmViewModel(registry);
        return new SettingsViewModel(registry, store, portal, confirm);
    }

    [Fact]
    public void ActivatingItAsksBeforeClaimingAnything()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out FilePickerPortal portal, out ConfirmViewModel confirm);
        settings.Toggle();
        settings.PreviousSection();

        settings.Activate();

        Assert.True(confirm.IsOpen);
        Assert.Equal(PortalStatus.NotInstalled, portal.Status);
    }

    [Fact]
    public void AcceptingTheWarningClaimsIt()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out FilePickerPortal portal, out ConfirmViewModel confirm);
        settings.Toggle();
        settings.PreviousSection();
        settings.Activate();

        confirm.Accept();

        Assert.Equal(PortalStatus.OwnedByRove, portal.Status);
        Assert.Equal("Rove", settings.Rows[^1].Value);
    }

    [Fact]
    public void CancellingTheWarningLeavesItUnclaimed()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out FilePickerPortal portal, out ConfirmViewModel confirm);
        settings.Toggle();
        settings.PreviousSection();
        settings.Activate();

        confirm.Cancel();

        Assert.Equal(PortalStatus.NotInstalled, portal.Status);
    }

    [Fact]
    public void RevertingAlreadyClaimedDoesNotAskFirst()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out FilePickerPortal portal, out ConfirmViewModel confirm);
        settings.Toggle();
        settings.PreviousSection();
        settings.Activate();
        confirm.Accept();

        settings.Activate();

        Assert.False(confirm.IsOpen);
        Assert.Equal(PortalStatus.NotInstalled, portal.Status);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
