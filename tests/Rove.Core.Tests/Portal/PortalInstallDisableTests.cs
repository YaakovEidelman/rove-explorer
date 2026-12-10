using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class PortalInstallDisableTests
{
    private const string Rove = "org.freedesktop.impl.portal.Rove";
    private const string Exe = "/opt/rove/rove-portal";

    private static bool Enable(DesktopHome home) => PortalInstall.Enable(home.Dirs, home.PortalStatePath, Exe, Rove);

    private static bool Disable(DesktopHome home, Action? restart = null) =>
        PortalInstall.Disable(home.Dirs, home.PortalStatePath, Exe, Rove, restart);

    [Fact]
    public void UndoingAClaimOnNothingDeletesTheFileItCreatedAndWithdraws()
    {
        using DesktopHome home = new();
        Enable(home);

        Assert.True(Disable(home));

        Assert.False(File.Exists(home.UserPortalFile()));
        Assert.False(File.Exists(home.PortalStatePath));
        Assert.False(File.Exists(PortalInstall.PortalFilePath(home.Dirs.DataHome)));
        Assert.False(File.Exists(PortalInstall.ServiceFilePath(home.Dirs.DataHome)));
    }

    [Fact]
    public void UndoingPutsThePreviousChooserBackAndKeepsLinesAddedSince()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile(),
            "[preferred]\ndefault=hyprland;gtk\norg.freedesktop.impl.portal.FileChooser=folio;gtk\n");
        Enable(home);
        File.AppendAllText(home.UserPortalFile(), "org.freedesktop.impl.portal.Secret=gnome-keyring\n");

        Assert.True(Disable(home));

        Assert.Equal(
            "[preferred]\ndefault=hyprland;gtk\norg.freedesktop.impl.portal.FileChooser=folio;gtk\n"
            + "org.freedesktop.impl.portal.Secret=gnome-keyring\n",
            File.ReadAllText(home.UserPortalFile()));
    }

    [Fact]
    public void ACopiedFileTheUserHasSinceEditedIsKeptWithJustRovesLineRemoved()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.SystemPortalFile(), "[preferred]\ndefault=hyprland;gtk\n");
        Enable(home);
        File.AppendAllText(home.UserPortalFile(), "org.freedesktop.impl.portal.Secret=gnome-keyring\n");

        Disable(home);

        Assert.Equal(
            "[preferred]\ndefault=hyprland;gtk\norg.freedesktop.impl.portal.Secret=gnome-keyring\n",
            File.ReadAllText(home.UserPortalFile()));
    }

    [Fact]
    public void AChooserSomethingElseSetSinceIsLeftAlone()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserPortalFile(), "[preferred]\ndefault=gtk\n");
        Enable(home);
        DesktopHome.Write(home.UserPortalFile(), "[preferred]\ndefault=gtk\norg.freedesktop.impl.portal.FileChooser=kde\n");

        Disable(home);

        Assert.Equal("[preferred]\ndefault=gtk\norg.freedesktop.impl.portal.FileChooser=kde\n", File.ReadAllText(home.UserPortalFile()));
        Assert.False(File.Exists(home.PortalStatePath));
    }

    [Fact]
    public void AClaimFromAnOlderRoveThatReplacedTheWholeFileIsUndoneWholesale()
    {
        using DesktopHome home = new();
        string path = home.UserPortalFile();
        DesktopHome.Write(path, $"[preferred]\norg.freedesktop.impl.portal.FileChooser={Rove}\n");
        DesktopHome.Write(home.PortalStatePath,
            $$"""{ "priorContent": "[preferred]\ndefault=hyprland;gtk\n", "configPath": "{{path.Replace("\\", "\\\\")}}" }""");

        Assert.True(Disable(home));

        Assert.Equal("[preferred]\ndefault=hyprland;gtk\n", File.ReadAllText(path));
    }

    [Fact]
    public void WithNothingToUndoItSaysSoAndDoesNotRestart()
    {
        using DesktopHome home = new();
        int restarts = 0;

        Assert.False(Disable(home, () => restarts++));
        Assert.Equal(0, restarts);

        Enable(home);
        Assert.True(Disable(home, () => restarts++));
        Assert.Equal(1, restarts);
    }
}
