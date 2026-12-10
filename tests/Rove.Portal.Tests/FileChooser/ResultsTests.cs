using Tmds.DBus.Protocol;
using Xunit;
using static Rove.Portal.Tests.PortalOptions;

namespace Rove.Portal.Tests;

public class ResultsTests
{
    [Fact]
    public void ACancelledPickHasNoResults()
    {
        FileChooserHandler.FileChooserCall call = Call("OpenFile", []);

        Assert.Null(FileChooserHandler.Results(call, FileChooserHandler.BuildOpenFile(call), PickerOutcome.Cancelled));
    }

    [Fact]
    public void ChosenPathsComeBackAsFileUris()
    {
        FileChooserHandler.FileChooserCall call = Call("OpenFile", []);

        Dictionary<string, VariantValue> results = FileChooserHandler.Results(
            call, FileChooserHandler.BuildOpenFile(call), new PickerOutcome(["/home/u/a b.txt", "/home/u/c.txt"], null, false))!;

        Assert.Equal(["file:///home/u/a%20b.txt", "file:///home/u/c.txt"], results["uris"].GetArray<string>());
        Assert.False(results.ContainsKey("current_filter"));
    }

    [Fact]
    public void TheFilterInUseWhenPickingIsReportedBack()
    {
        VariantValue text = Group("Text", Glob("*.txt"));
        FileChooserHandler.FileChooserCall call = Call("OpenFile", new()
        {
            ["filters"] = Arr(Group("All", Glob("*")), text),
        });

        Dictionary<string, VariantValue> results = FileChooserHandler.Results(
            call, FileChooserHandler.BuildOpenFile(call), new PickerOutcome(["/a.txt"], 1, false))!;

        Assert.Equal("Text", results["current_filter"].GetItem(0).GetString());
    }

    [Fact]
    public void SaveFilesPutsEachNameInTheChosenFolder()
    {
        FileChooserHandler.FileChooserCall call = Call("SaveFiles", new()
        {
            ["files"] = Arr(Path("a.txt"), Path("b.txt")),
        });

        Dictionary<string, VariantValue> results = FileChooserHandler.Results(
            call, FileChooserHandler.BuildSaveFiles(call), new PickerOutcome(["/home/u/out"], null, false))!;

        Assert.Equal(["file:///home/u/out/a.txt", "file:///home/u/out/b.txt"], results["uris"].GetArray<string>());
    }

    [Fact]
    public void ChoicesAreAnsweredWithTheirDefaults()
    {
        FileChooserHandler.FileChooserCall call = Call("SaveFile", new()
        {
            ["choices"] = Arr(Choice("encoding", "utf8", "utf8", "latin1")),
        });

        Dictionary<string, VariantValue> results = FileChooserHandler.Results(
            call, FileChooserHandler.BuildSaveFile(call), new PickerOutcome(["/home/u/x.txt"], null, false))!;

        VariantValue choice = results["choices"].GetArray<VariantValue>()[0];
        Assert.Equal("encoding", choice.GetItem(0).GetString());
        Assert.Equal("utf8", choice.GetItem(1).GetString());
    }

    [Fact]
    public void PickerOutputReadsPathsAndTheFilterLine()
    {
        PickerOutcome outcome = PickerOutcome.Parse(["/a.txt", "", "#filter 2"]);

        Assert.Equal(["/a.txt"], outcome.Chosen!);
        Assert.Equal(2, outcome.FilterIndex);
        Assert.Same(PickerOutcome.Cancelled, PickerOutcome.Parse(["#filter 0"]));
    }
}
