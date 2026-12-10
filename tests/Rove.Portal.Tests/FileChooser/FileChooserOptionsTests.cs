using Tmds.DBus.Protocol;
using Xunit;
using static Rove.Portal.Tests.PortalOptions;

namespace Rove.Portal.Tests;

public class FileChooserOptionsTests
{
    [Fact]
    public void NoOptionsMeansPlainDefaults()
    {
        FileChooserOptions o = Read([]);

        Assert.False(o.Multiple);
        Assert.False(o.Directory);
        Assert.Null(o.CurrentFolder);
        Assert.Empty(o.Filters);
        Assert.Equal(0, o.SelectedFilter);
    }

    [Fact]
    public void GlobsPassThroughAndMimeTypesBecomeExtensions()
    {
        FileChooserOptions o = Read(new()
        {
            ["filters"] = Arr(Group("Images", Glob("*.gif"), Mime("image/png"))),
        });

        Assert.Equal("Images", o.Filters[0].Name);
        Assert.Equal(["*.gif", "*.png"], o.Filters[0].Patterns);
    }

    [Fact]
    public void TheCurrentFilterPicksItsGroupByNameAndAnUnknownOneFallsBackToTheFirst()
    {
        VariantValue filters = Arr(Group("All", Glob("*")), Group("Text", Glob("*.txt")));

        Assert.Equal(1, Read(new() { ["filters"] = filters, ["current_filter"] = Group("Text", Glob("*.txt")) }).SelectedFilter);
        Assert.Equal(0, Read(new() { ["filters"] = filters, ["current_filter"] = Group("Nope", Glob("*")) }).SelectedFilter);
    }

    [Fact]
    public void PathOptionsDecodeFromNullTerminatedBytes()
    {
        FileChooserOptions o = Read(new()
        {
            ["current_folder"] = Path("/home/user/Pictures"),
            ["current_file"] = Path("/home/user/Pictures/cat.png"),
            ["current_name"] = VariantValue.String("dog.png"),
        });

        Assert.Equal("/home/user/Pictures", o.CurrentFolder);
        Assert.Equal("/home/user/Pictures/cat.png", o.CurrentFile);
        Assert.Equal("dog.png", o.CurrentName);
    }

    [Fact]
    public void OptionsOfTheWrongTypeAreIgnoredInsteadOfFailingTheDialog()
    {
        FileChooserOptions o = Read(new()
        {
            ["multiple"] = VariantValue.String("yes"),
            ["directory"] = VariantValue.UInt32(1),
            ["current_folder"] = VariantValue.String("/home/user"),
            ["current_name"] = VariantValue.Array(new byte[] { 65 }),
            ["filters"] = VariantValue.String("*.txt"),
            ["choices"] = VariantValue.Bool(true),
        });

        Assert.False(o.Multiple);
        Assert.False(o.Directory);
        Assert.Null(o.CurrentFolder);
        Assert.Null(o.CurrentName);
        Assert.Empty(o.Filters);
        Assert.Empty(o.ChoiceDefaults);
    }

    [Fact]
    public void SaveFilesNamesAreTheFileNamesOnly()
    {
        FileChooserOptions o = Read(new()
        {
            ["files"] = Arr(Path("a.txt"), Path("/tmp/b.txt")),
        });

        Assert.Equal(["a.txt", "b.txt"], o.SaveFileNames);
    }

    [Fact]
    public void ChoicesKeepTheirDefaults()
    {
        FileChooserOptions o = Read(new()
        {
            ["choices"] = Arr(Choice("encoding", "utf8", "utf8", "latin1"), Choice("reencode", "")),
        });

        Assert.Equal([("encoding", "utf8"), ("reencode", "false")], o.ChoiceDefaults);
    }
}
