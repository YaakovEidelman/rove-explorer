using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class DefaultFileManagerDisableTests
{
    [Fact]
    public void UndoingAClaimOnNothingRemovesTheLine()
    {
        using DesktopHome home = new();
        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");

        Assert.True(DefaultFileManager.Disable(home.Dirs, home.MimeStatePath, "rove.desktop"));

        Assert.Null(DefaultFileManager.CurrentDefault(home.Dirs));
        Assert.False(File.Exists(home.MimeStatePath));
    }

    [Fact]
    public void UndoingRestoresTheUsersOwnLineExactly()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserMimeApps(), "[Default Applications]\ninode/directory=org.gnome.Nautilus.desktop\n");
        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");

        DefaultFileManager.Disable(home.Dirs, home.MimeStatePath, "rove.desktop");

        Assert.Equal("[Default Applications]\ninode/directory=org.gnome.Nautilus.desktop\n", File.ReadAllText(home.UserMimeApps()));
    }

    [Fact]
    public void UndoingOverASystemDefaultLetsTheSystemDefaultShowThroughAgain()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.SystemMimeApps, "[Default Applications]\ninode/directory=folio.desktop\n");
        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");

        DefaultFileManager.Disable(home.Dirs, home.MimeStatePath, "rove.desktop");

        Assert.Equal("folio.desktop", DefaultFileManager.CurrentDefault(home.Dirs));
    }

    [Fact]
    public void ADefaultSomethingElseSetSinceIsLeftAlone()
    {
        using DesktopHome home = new();
        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");
        DesktopHome.Write(home.UserMimeApps(), "[Default Applications]\ninode/directory=thunar.desktop\n");

        Assert.True(DefaultFileManager.Disable(home.Dirs, home.MimeStatePath, "rove.desktop"));

        Assert.Equal("thunar.desktop", DefaultFileManager.CurrentDefault(home.Dirs));
    }

    [Fact]
    public void AClaimFromAnOlderRoveIsUndoneInTheUsersMimeApps()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserMimeApps(), "[Default Applications]\ninode/directory=rove.desktop\n");
        DesktopHome.Write(home.MimeStatePath, """{ "priorDefault": "org.gnome.Nautilus.desktop" }""");

        Assert.True(DefaultFileManager.Disable(home.Dirs, home.MimeStatePath, "rove.desktop"));

        Assert.Equal("org.gnome.Nautilus.desktop", DefaultFileManager.CurrentDefault(home.Dirs));
    }

    [Fact]
    public void WithNothingToRevertItSaysSo()
    {
        using DesktopHome home = new();

        Assert.False(DefaultFileManager.Disable(home.Dirs, home.MimeStatePath, "rove.desktop"));
    }
}
