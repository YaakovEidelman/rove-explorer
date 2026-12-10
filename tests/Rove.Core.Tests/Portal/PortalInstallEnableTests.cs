using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class PortalInstallEnableTests
{
    private const string Rove = "org.freedesktop.impl.portal.Rove";
    private const string Exe = "/opt/rove/rove-portal";

    private static bool Enable(DesktopHome home, Action? restart = null) =>
        PortalInstall.Enable(home.Dirs, home.PortalStatePath, Exe, Rove, restart);

    [Fact]
    public void WithNoConfigAnywhereItWritesOnlyTheFileChooserForThisDesktop()
    {
        using DesktopHome home = new();

        Assert.True(Enable(home));

        Assert.Equal($"[preferred]\norg.freedesktop.impl.portal.FileChooser={Rove}\n", File.ReadAllText(home.UserPortalFile()));
        Assert.Equal(PortalStatus.OwnedByRove, PortalInstall.CurrentStatus(home.Dirs, Rove));
        Assert.True(File.Exists(PortalInstall.PortalFilePath(home.Dirs.DataHome)));
        Assert.True(File.Exists(PortalInstall.ServiceFilePath(home.Dirs.DataHome)));
    }

    [Fact]
    public void EditingTheUsersFileKeepsEveryOtherLineAndFallsBackToThePreviousChooser()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile(),
            "[preferred]\n"
            + "default=hyprland;gtk\n"
            + "org.freedesktop.impl.portal.FileChooser=folio;gtk\n"
            + "org.freedesktop.impl.portal.Secret=gnome-keyring\n");

        Assert.True(Enable(home));

        Assert.Equal(
            "[preferred]\n"
            + "default=hyprland;gtk\n"
            + $"org.freedesktop.impl.portal.FileChooser={Rove};folio;gtk\n"
            + "org.freedesktop.impl.portal.Secret=gnome-keyring\n",
            File.ReadAllText(home.UserPortalFile()));
    }

    [Fact]
    public void WithOnlyASystemConfigItCopiesItSoNothingButTheChooserChanges()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.SystemPortalFile(), "[preferred]\ndefault=hyprland;gtk\n");

        Assert.True(Enable(home));

        Assert.Equal(
            $"[preferred]\ndefault=hyprland;gtk\norg.freedesktop.impl.portal.FileChooser={Rove};hyprland;gtk\n",
            File.ReadAllText(home.UserPortalFile()));
        Assert.Equal("[preferred]\ndefault=hyprland;gtk\n", File.ReadAllText(home.SystemPortalFile()));
    }

    [Fact]
    public void AUserGenericFileIsTheOneInEffectSoItIsTheOneEdited()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile("portals.conf"), "[preferred]\ndefault=gtk\n");
        DesktopHome.Write(home.SystemPortalFile(), "[preferred]\ndefault=hyprland;gtk\n");

        Assert.True(Enable(home));

        Assert.Contains($"FileChooser={Rove};gtk", File.ReadAllText(home.UserPortalFile("portals.conf")));
        Assert.False(File.Exists(home.UserPortalFile()));
    }

    [Fact]
    public void ASymlinkedConfigStaysALinkAndItsTargetIsEdited()
    {
        using DesktopHome home = new();
        string real = Path.Combine(home.Root, "dotfiles", "hyprland-portals.conf");
        DesktopHome.Write(real, "[preferred]\ndefault=gtk\n");
        Directory.CreateDirectory(Path.GetDirectoryName(home.UserPortalFile())!);
        File.CreateSymbolicLink(home.UserPortalFile(), real);

        Assert.True(Enable(home));

        Assert.NotNull(new FileInfo(home.UserPortalFile()).LinkTarget);
        Assert.Contains($"FileChooser={Rove};gtk", File.ReadAllText(real));
    }

    [Fact]
    public void ItRestartsThePortalOnlyWhenItActuallyClaims()
    {
        using DesktopHome home = new();
        int restarts = 0;

        Assert.True(Enable(home, () => restarts++));
        Assert.False(Enable(home, () => restarts++));

        Assert.Equal(1, restarts);
    }

    [Fact]
    public void AClaimSomethingElseTookBackIsMadeAgain()
    {
        using DesktopHome home = new();
        Enable(home);
        DesktopHome.Write(home.UserPortalFile(), "[preferred]\norg.freedesktop.impl.portal.FileChooser=folio;gtk\n");

        Assert.True(Enable(home));

        Assert.Equal(PortalStatus.OwnedByRove, PortalInstall.CurrentStatus(home.Dirs, Rove));
        PortalInstall.Disable(home.Dirs, home.PortalStatePath, Exe, Rove);
        Assert.Equal("[preferred]\norg.freedesktop.impl.portal.FileChooser=folio;gtk\n", File.ReadAllText(home.UserPortalFile()));
    }
}
