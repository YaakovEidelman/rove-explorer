using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class DefaultFileManagerEnableTests
{
    [Fact]
    public void WithNoDefaultAnywhereItWritesTheUsersMimeApps()
    {
        using DesktopHome home = new();

        Assert.True(DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop"));

        Assert.Equal("[Default Applications]\ninode/directory=rove.desktop;\n", File.ReadAllText(home.UserMimeApps()));
        Assert.Equal(PortalStatus.OwnedByRove, DefaultFileManager.CurrentStatus(home.Dirs, "rove.desktop"));
    }

    [Fact]
    public void ASystemDefaultIsKeptAsTheFallbackAndOtherEntriesAreUntouched()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.SystemMimeApps, "[Default Applications]\ninode/directory=folio.desktop\n");
        DesktopHome.Write(home.UserMimeApps(),
            "[Default Applications]\ntext/plain=gedit.desktop\n\n[Added Associations]\ntext/plain=gedit.desktop;\n");

        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");

        Assert.Equal(
            "[Default Applications]\ntext/plain=gedit.desktop\ninode/directory=rove.desktop;folio.desktop;\n\n"
            + "[Added Associations]\ntext/plain=gedit.desktop;\n",
            File.ReadAllText(home.UserMimeApps()));
    }

    [Fact]
    public void ADesktopSpecificUserListThatNamesADefaultIsTheOneEdited()
    {
        using DesktopHome home = new();
        string desktopList = home.UserMimeApps("hyprland-mimeapps.list");
        DesktopHome.Write(desktopList, "[Default Applications]\ninode/directory=org.gnome.Nautilus.desktop\n");

        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");

        Assert.Contains("inode/directory=rove.desktop;org.gnome.Nautilus.desktop;", File.ReadAllText(desktopList));
        Assert.False(File.Exists(home.UserMimeApps()));
        Assert.Equal(PortalStatus.OwnedByRove, DefaultFileManager.CurrentStatus(home.Dirs, "rove.desktop"));
    }

    [Fact]
    public void EnablingWhatsAlreadyOursDoesNothingFurther()
    {
        using DesktopHome home = new();
        DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop");

        Assert.False(DefaultFileManager.Enable(home.Dirs, home.MimeStatePath, "rove.desktop"));
    }
}
