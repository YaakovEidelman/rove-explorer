using Rove.Core.Services;
using Rove.UI.Services;
using Rove.UI.ViewModels;
using Xunit;

namespace Rove.UI.Tests;

public sealed class SettingsPortalRowTests : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "rove-settings-portal-" + Guid.NewGuid().ToString("N"));

    private SettingsViewModel New(out FilePickerPortal portal)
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
        return new SettingsViewModel(new CommandRegistry(KeymapLoad.Empty), store, portal);
    }

    [Fact]
    public void TheRowStartsNotInstalled()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out _);
        settings.Toggle();
        settings.PreviousSection();

        Assert.Equal("Not installed", settings.Rows[^1].Value);
    }

    [Fact]
    public void ActivatingItClaimsTheFileChooserPreference()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out FilePickerPortal portal);
        settings.Toggle();
        settings.PreviousSection();

        settings.Activate();

        Assert.Equal(PortalStatus.OwnedByRove, portal.Status);
        Assert.Equal("Rove", settings.Rows[^1].Value);
    }

    [Fact]
    public void ActivatingItAgainRevertsIt()
    {
        if (!OperatingSystem.IsLinux())
            return;
        SettingsViewModel settings = New(out FilePickerPortal portal);
        settings.Toggle();
        settings.PreviousSection();
        settings.Activate();

        settings.Activate();

        Assert.Equal(PortalStatus.NotInstalled, portal.Status);
        Assert.Equal("Not installed", settings.Rows[^1].Value);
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
