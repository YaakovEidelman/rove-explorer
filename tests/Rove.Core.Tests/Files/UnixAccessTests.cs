using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class UnixAccessTests
{
    private const UnixFileMode Rw_r__r__ = (UnixFileMode)0b110_100_100;
    private const UnixFileMode Rwxr_xr_x = (UnixFileMode)0b111_101_101;

    [Fact]
    public void DescribesFileAccessPerClass()
    {
        Assert.Equal("Read and write", UnixAccess.Describe(Rw_r__r__, AccessClass.Owner, isDirectory: false));
        Assert.Equal("Read-only", UnixAccess.Describe(Rw_r__r__, AccessClass.Group, isDirectory: false));
        Assert.Equal("Read-only", UnixAccess.Describe(Rw_r__r__, AccessClass.Others, isDirectory: false));
    }

    [Fact]
    public void DescribesFolderAccessPerClass()
    {
        Assert.Equal("Create and delete files", UnixAccess.Describe(Rwxr_xr_x, AccessClass.Owner, isDirectory: true));
        Assert.Equal("Access files", UnixAccess.Describe(Rwxr_xr_x, AccessClass.Group, isDirectory: true));
    }

    [Fact]
    public void UnusualBitsShowAsCustom()
    {
        UnixFileMode writeOnly = UnixFileMode.OtherWrite;

        Assert.Equal("Custom (-w-)", UnixAccess.Describe(writeOnly, AccessClass.Others, isDirectory: true));
    }

    [Fact]
    public void StepWrapsThroughTheFileLevelsAndKeepsExecute()
    {
        UnixFileMode mode = Rwxr_xr_x;

        UnixFileMode next = UnixAccess.Step(mode, AccessClass.Owner, isDirectory: false, direction: 1);

        Assert.Equal((UnixFileMode)0b001_101_101, next);
        Assert.Equal("None", UnixAccess.Describe(next, AccessClass.Owner, isDirectory: false));
    }

    [Fact]
    public void StepBackwardOnAFolderGoesDownOneLevel()
    {
        UnixFileMode next = UnixAccess.Step(Rwxr_xr_x, AccessClass.Group, isDirectory: true, direction: -1);

        Assert.Equal((UnixFileMode)0b111_100_101, next);
    }

    [Fact]
    public void MakingExecutableAddsItOnlyWhereReadingIsAllowed()
    {
        UnixFileMode mode = (UnixFileMode)0b110_100_000;

        UnixFileMode executable = UnixAccess.WithExecutable(mode, true);

        Assert.Equal((UnixFileMode)0b111_101_000, executable);
        Assert.Equal(mode, UnixAccess.WithExecutable(executable, false));
    }

    [Fact]
    public void FormatShowsBitsAndOctal()
    {
        Assert.Equal("rwxr-xr-x (755)", UnixAccess.Format(Rwxr_xr_x));
    }
}
