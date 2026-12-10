using Tmds.DBus.Protocol;
using Xunit;
using static Rove.Portal.Tests.PortalOptions;

namespace Rove.Portal.Tests;

public class BuildPickerRequestTests
{
    private static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    [Fact]
    public void OpenFileStartsInTheGivenFolderWithItsFilters()
    {
        string folder = Directory.CreateTempSubdirectory("rove-open-").FullName;
        try
        {
            PickerRequest request = FileChooserHandler.BuildOpenFile(Call("OpenFile", new()
            {
                ["current_folder"] = Path(folder),
                ["multiple"] = VariantValue.Bool(true),
                ["filters"] = Arr(Group("Text", Glob("*.txt"))),
            }));

            Assert.Equal(folder, request.StartDirectory);
            Assert.True(request.Multiple);
            Assert.Single(request.Filters);
            Assert.Null(request.SaveName);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void AFolderThatDoesNotExistStartsAtHome()
    {
        PickerRequest request = FileChooserHandler.BuildOpenFile(Call("OpenFile", new()
        {
            ["current_folder"] = Path("/does/not/exist"),
        }));

        Assert.Equal(Home, request.StartDirectory);
    }

    [Fact]
    public void ChoosingAFolderDropsFileFilters()
    {
        PickerRequest request = FileChooserHandler.BuildOpenFile(Call("OpenFile", new()
        {
            ["directory"] = VariantValue.Bool(true),
            ["filters"] = Arr(Group("Text", Glob("*.txt"))),
        }));

        Assert.True(request.Directory);
        Assert.Empty(request.Filters);
    }

    [Fact]
    public void SaveFileSuggestsTheNameTheAppGave()
    {
        PickerRequest request = FileChooserHandler.BuildSaveFile(Call("SaveFile", new()
        {
            ["current_name"] = VariantValue.String("report.pdf"),
        }));

        Assert.Equal("report.pdf", request.SaveName);
        Assert.False(request.Directory);
    }

    [Fact]
    public void SaveFileOverAnExistingFileStartsBesideItWithItsName()
    {
        string folder = Directory.CreateTempSubdirectory("rove-save-").FullName;
        try
        {
            PickerRequest request = FileChooserHandler.BuildSaveFile(Call("SaveFile", new()
            {
                ["current_file"] = Path(System.IO.Path.Combine(folder, "notes.txt")),
            }));

            Assert.Equal(folder, request.StartDirectory);
            Assert.Equal("notes.txt", request.SaveName);
        }
        finally
        {
            Directory.Delete(folder);
        }
    }

    [Fact]
    public void SaveFileWithNoNameAtAllSuggestsUntitled()
    {
        Assert.Equal("Untitled", FileChooserHandler.BuildSaveFile(Call("SaveFile", [])).SaveName);
    }

    [Fact]
    public void SaveFilesChoosesAFolderAndCarriesTheNames()
    {
        PickerRequest request = FileChooserHandler.BuildSaveFiles(Call("SaveFiles", new()
        {
            ["files"] = Arr(Path("a.txt"), Path("b.txt")),
        }));

        Assert.True(request.Directory);
        Assert.Equal(["a.txt", "b.txt"], request.SaveFileNames!);
    }

    [Fact]
    public void TheRequestBecomesPickerArguments()
    {
        PickerRequest request = new("/home/u", false, false, [("Text", ["*.txt", "*.md"])], 0, "x11:1a", "Save As",
            SaveName: "a.txt");

        Assert.Equal(
            [
                "--picker", "--start-dir", "/home/u", "--out", "/tmp/o", "--parent-window", "x11:1a",
                "--title", "Save As", "--save-name", "a.txt",
                "--filter-name", "Text", "--filter-pattern", "*.txt", "--filter-pattern", "*.md",
                "--filter-selected", "0",
            ],
            request.Arguments("/tmp/o"));
    }
}
