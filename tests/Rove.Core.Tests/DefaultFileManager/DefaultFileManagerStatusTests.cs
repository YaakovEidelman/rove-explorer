using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class DefaultFileManagerStatusTests
{
    [Fact]
    public void NothingAtAllMeansNotInstalled()
    {
        using DesktopHome home = new();

        Assert.Equal(PortalStatus.NotInstalled, DefaultFileManager.CurrentStatus(home.Dirs, "rove.desktop"));
    }

    [Fact]
    public void ASystemDefaultMeansOwnedByOther()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.SystemMimeApps, "[Default Applications]\ninode/directory=folio.desktop\n");

        Assert.Equal(PortalStatus.OwnedByOther, DefaultFileManager.CurrentStatus(home.Dirs, "rove.desktop"));
    }

    [Fact]
    public void ADesktopSpecificUserListBeatsTheGenericOne()
    {
        using DesktopHome home = new();
        DesktopHome.Write(home.UserMimeApps(), "[Default Applications]\ninode/directory=rove.desktop;\n");
        DesktopHome.Write(home.UserMimeApps("hyprland-mimeapps.list"), "[Default Applications]\ninode/directory=folio.desktop\n");

        Assert.Equal(PortalStatus.OwnedByOther, DefaultFileManager.CurrentStatus(home.Dirs, "rove.desktop"));
    }
}
