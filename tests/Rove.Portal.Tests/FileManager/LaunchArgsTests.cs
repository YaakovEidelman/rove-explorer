using Rove.Core.Services;
using Xunit;

namespace Rove.Portal.Tests;

public class LaunchArgsTests
{
    [Fact]
    public void ShowingAnExistingItemOpensItsFolderWithItHighlighted()
    {
        string folder = Directory.CreateTempSubdirectory("rove-show-").FullName;
        string file = Path.Combine(folder, "report.pdf");
        File.WriteAllText(file, "");
        try
        {
            Assert.Equal([StartLocation.SelectFlag, file], FileManagerHandler.ItemLaunchArgs(new Uri(file).AbsoluteUri)!);
            Assert.Equal([StartLocation.SelectFlag, folder], FileManagerHandler.ItemLaunchArgs(new Uri(folder).AbsoluteUri)!);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void ShowingAnItemThatIsGoneOpensItsFolder()
    {
        Assert.Equal(["/home/user/Downloads"], FileManagerHandler.ItemLaunchArgs("file:///home/user/Downloads/gone.pdf")!);
    }

    [Fact]
    public void ShowingAFolderOpensItOrItsParentWhenItIsGone()
    {
        string folder = Directory.CreateTempSubdirectory("rove-show-").FullName;
        try
        {
            Assert.Equal([folder], FileManagerHandler.FolderLaunchArgs(new Uri(folder).AbsoluteUri)!);
            Assert.Equal(["/home/user"], FileManagerHandler.FolderLaunchArgs("file:///home/user/gone/")!);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void NonFileUrisAreIgnored()
    {
        Assert.Null(FileManagerHandler.ItemLaunchArgs("http://example.com/report.pdf")!);
        Assert.Null(FileManagerHandler.FolderLaunchArgs("sftp://host/dir")!);
    }
}
