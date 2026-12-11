using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class FileSystemIdTests
{
    private static readonly List<(string, string)> Mounts =
    [
        ("/", "259:2"),
        ("/home", "259:3"),
        ("/run/media/me/usb", "8:1"),
    ];

    [Theory]
    [InlineData("/etc/passwd", "/usr/bin", true)]
    [InlineData("/home/me/a", "/home/me/b/c", true)]
    [InlineData("/home/me/a", "/etc", false)]
    [InlineData("/run/media/me/usb/x", "/home/me", false)]
    [InlineData("/run/media/me/usb/x", "/run/media/me/usb/y/z", true)]
    [InlineData("/homework", "/home/me", false)]
    public void ComparesTheMountEachPathLivesOn(string a, string b, bool same) =>
        Assert.Equal(same, FileSystemId.Same(a, b, Mounts));

    [Fact]
    public void TheRealMountTableCanBeRead() =>
        Assert.NotEmpty(FileSystemId.ReadMounts());
}
