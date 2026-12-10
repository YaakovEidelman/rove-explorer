using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class PortalInstallStatusTests
{
    private const string Rove = "org.freedesktop.impl.portal.Rove";

    [Fact]
    public void NoChooserConfiguredAnywhereMeansNotInstalled()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.SystemPortalFile(), "[preferred]\ndefault=hyprland;gtk\n");

        Assert.Equal(PortalStatus.NotInstalled, PortalInstall.CurrentStatus(home.Dirs, Rove));
    }

    [Fact]
    public void RoveFirstInTheFileInEffectMeansOwnedByRove()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile(), $"[preferred]\norg.freedesktop.impl.portal.FileChooser={Rove};gtk\n");

        Assert.Equal(PortalStatus.OwnedByRove, PortalInstall.CurrentStatus(home.Dirs, Rove));
    }

    [Fact]
    public void AnotherChooserMeansOwnedByOtherEvenIfRoveOnceClaimedIt()
    {
        using DesktopHome home = new();
        PortalInstall.Enable(home.Dirs, home.PortalStatePath, "/opt/rove/rove-portal", Rove);
        DesktopHome.Write(home.UserPortalFile(), "[preferred]\norg.freedesktop.impl.portal.FileChooser=folio;gtk\n");

        Assert.Equal(PortalStatus.OwnedByOther, PortalInstall.CurrentStatus(home.Dirs, Rove));
    }

    [Fact]
    public void RoveInAFileThatIsShadowedDoesNotCount()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile(), "[preferred]\norg.freedesktop.impl.portal.FileChooser=gtk\n");
        DesktopHome.Write(home.UserPortalFile("portals.conf"), $"[preferred]\norg.freedesktop.impl.portal.FileChooser={Rove}\n");

        Assert.Equal(PortalStatus.OwnedByOther, PortalInstall.CurrentStatus(home.Dirs, Rove));
    }
}
