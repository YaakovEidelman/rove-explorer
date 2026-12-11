using Rove.Core.Endpoints;
using Rove.Core.Protocol;
using Xunit;

namespace Rove.Core.Tests;

public class LinkItemsTests
{
    private readonly Actions _actions = new();

    [Fact]
    public void MakesASymlinkAndNumbersItWhenTheNameIsTaken()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "hi");
        string target = tmp.Dir("dest");

        CommandResult<OpResult[]> first = _actions.LinkItems(new([source], target));
        CommandResult<OpResult[]> second = _actions.LinkItems(new([source], target));

        Assert.True(first.IsOk && second.IsOk);
        Assert.Equal(source, new FileInfo(tmp.Sub("dest", "a.txt")).LinkTarget);
        Assert.Equal(source, new FileInfo(tmp.Sub("dest", "a (2).txt")).LinkTarget);
        Assert.Equal("hi", File.ReadAllText(tmp.Sub("dest", "a.txt")));
    }

    [Fact]
    public void LinksFolders()
    {
        using TempDir tmp = new();
        string source = tmp.Dir("folder");
        string target = tmp.Dir("dest");

        Assert.True(_actions.LinkItems(new([source], target)).IsOk);
        Assert.Equal(source, new DirectoryInfo(tmp.Sub("dest", "folder")).LinkTarget);
    }
}
