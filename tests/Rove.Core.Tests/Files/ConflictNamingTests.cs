using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class ConflictNamingTests
{
    [Fact]
    public void FreeName_IsReturnedUnchanged()
    {
        using TempDir tmp = new();
        Assert.Equal(tmp.Sub("a.txt"), ConflictNaming.UniquePath(tmp.Path, "a.txt", isDirectory: false));
    }

    [Fact]
    public void TakenFile_GetsNumberBeforeExtension()
    {
        using TempDir tmp = new();
        tmp.File("a.txt");
        Assert.Equal(tmp.Sub("a (2).txt"), ConflictNaming.UniquePath(tmp.Path, "a.txt", isDirectory: false));
    }

    [Fact]
    public void SkipsNumbersAlreadyTaken()
    {
        using TempDir tmp = new();
        tmp.File("a.txt");
        tmp.File("a (2).txt");
        Assert.Equal(tmp.Sub("a (3).txt"), ConflictNaming.UniquePath(tmp.Path, "a.txt", isDirectory: false));
    }

    [Fact]
    public void Folder_GetsNumberAtTheEnd_EvenWithDots()
    {
        using TempDir tmp = new();
        tmp.Dir("v1.2");
        Assert.Equal(tmp.Sub("v1.2 (2)"), ConflictNaming.UniquePath(tmp.Path, "v1.2", isDirectory: true));
    }

    [Fact]
    public void Dotfile_KeepsItsWholeNameAsTheStem()
    {
        using TempDir tmp = new();
        tmp.File(".bashrc");
        Assert.Equal(tmp.Sub(".bashrc (2)"), ConflictNaming.UniquePath(tmp.Path, ".bashrc", isDirectory: false));
    }
}
