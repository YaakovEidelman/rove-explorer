using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class PortalConfigTests
{
    [Fact]
    public void TheUsersDesktopFileWinsOverTheirGenericOneAndAnySystemFile()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile("portals.conf"), "");
        DesktopHome.Write(home.UserPortalFile(), "");
        DesktopHome.Write(home.SystemPortalFile(), "");

        Assert.Equal(home.UserPortalFile(), PortalConfig.Effective(home.Dirs));
    }

    [Fact]
    public void AUserGenericFileWinsOverASystemDesktopFile()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile("portals.conf"), "");
        DesktopHome.Write(home.SystemPortalFile(), "");

        Assert.Equal(home.UserPortalFile("portals.conf"), PortalConfig.Effective(home.Dirs));
    }

    [Fact]
    public void EtcXdgComesBeforeUsrShare()
    {
        using DesktopHome home = new();
        string etc = Path.Combine(home.Root, "etc", "xdg", "xdg-desktop-portal", "portals.conf");
        DesktopHome.Write(etc, "");
        DesktopHome.Write(home.SystemPortalFile(), "");

        Assert.Equal(etc, PortalConfig.Effective(home.Dirs));
    }

    [Fact]
    public void WithoutADesktopTheNewUserFileIsTheGenericOne()
    {
        using DesktopHome home = new();
        DesktopDirs dirs = home.Dirs with { Desktops = [] };

        Assert.Equal(home.UserPortalFile("portals.conf"), PortalConfig.UserTarget(dirs, null));
    }

    [Fact]
    public void DesktopNamesAreLowercasedAndSplitOnColons()
    {
        Assert.Equal(["ubuntu", "gnome"], DesktopDirs.DesktopNames("ubuntu:GNOME"));
        Assert.Empty(DesktopDirs.DesktopNames(null));
    }

    [Theory]
    [InlineData("folio;gtk", "hyprland;gtk", "rove;folio;gtk")]
    [InlineData(null, "hyprland;gtk", "rove;hyprland;gtk")]
    [InlineData(null, null, "rove")]
    [InlineData("none", null, "rove")]
    [InlineData("rove;gtk", null, "rove;gtk")]
    public void TheClaimPutsRoveFirstAndKeepsWhatCameBeforeAsAFallback(string? chooser, string? fallback, string expected)
    {
        Assert.Equal(expected, PortalConfig.ClaimValue("rove", chooser, fallback));
    }
}
