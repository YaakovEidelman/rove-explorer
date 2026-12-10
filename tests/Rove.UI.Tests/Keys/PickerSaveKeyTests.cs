using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Rove.UI.Services;
using Rove.UI.ViewModels;
using Xunit;

namespace Rove.UI.Tests;

public class PickerSaveKeyTests : HeadlessTest
{
    [Fact]
    public Task ASaveDialogOpensOnTheNameBoxAndEnterSavesThere() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, saveName: "report.pdf");

        Assert.True(harness.Model.InSaveName);
        Assert.Equal(Mode.PickerSaveName, harness.Model.GetCurrentMode());

        harness.Press(Key.Enter);

        Assert.Equal([0], harness.ExitCodes);
        Assert.Equal([Path.Combine(harness.Root, "report.pdf")], harness.OutputPaths());
    });

    [Fact]
    public Task AnExistingFileIsOnlyReplacedAfterConfirming() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(root =>
            File.WriteAllText(Path.Combine(root, "report.pdf"), "old"), saveName: "report.pdf");

        harness.Press(Key.Enter);
        Assert.Empty(harness.ExitCodes);
        Assert.True(harness.Model.Confirm.IsOpen);
        Border card = harness.Window.GetVisualDescendants().OfType<Border>().Single(b => b.Classes.Contains("confirmcard"));
        Assert.True(card.IsEffectivelyVisible);
        Assert.Contains("open", card.Classes);

        harness.Press(Key.N);
        Assert.Empty(harness.ExitCodes);

        harness.Press(Key.Enter);
        harness.Press(Key.Y);
        Assert.Equal([0], harness.ExitCodes);
        Assert.Equal([Path.Combine(harness.Root, "report.pdf")], harness.OutputPaths());
    });

    [Fact]
    public Task TypingAFolderNameOpensThatFolderAndKeepsTheSuggestedName() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(root =>
            Directory.CreateDirectory(Path.Combine(root, "Docs")), saveName: "report.pdf");
        harness.Model.SaveName = "Docs";

        harness.Press(Key.Enter);
        harness.Settle();

        Assert.Empty(harness.ExitCodes);
        Assert.Equal(Path.Combine(harness.Root, "Docs"), harness.Content.DirectoryListing.CurrentDir);
        Assert.Equal("report.pdf", harness.Model.SaveName);

        harness.Press(Key.Enter);
        Assert.Equal([Path.Combine(harness.Root, "Docs", "report.pdf")], harness.OutputPaths());
    });

    [Fact]
    public Task ARelativePathIntoAFolderThatDoesNotExistIsRefused() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, saveName: "report.pdf");
        harness.Model.SaveName = "nowhere/report.pdf";

        harness.Press(Key.Enter);

        Assert.Empty(harness.ExitCodes);
        Assert.Contains("no folder", harness.Model.StatusLine);
    });

    [Fact]
    public Task AnEmptyNameIsRefused() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, saveName: "report.pdf");
        harness.Model.SaveName = "  ";

        harness.Press(Key.Enter);

        Assert.Empty(harness.ExitCodes);
        Assert.True(harness.Model.IsErrorShown);
    });

    [Fact]
    public Task EscapeLeavesTheNameBoxAndASecondEscapeCancels() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, saveName: "report.pdf");

        harness.Press(Key.Escape);
        Assert.False(harness.Model.InSaveName);
        Assert.Empty(harness.ExitCodes);

        harness.Press(Key.Escape);
        Assert.Equal([PickerWindowViewModel.CancelExitCode], harness.ExitCodes);
    });

    [Fact]
    public Task TabSwitchesBetweenTheNameAndTheFileList() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, saveName: "report.pdf");

        harness.Press(Key.Tab);
        Assert.False(harness.Model.InSaveName);

        harness.Press(Key.Tab);
        Assert.True(harness.Model.InSaveName);
    });

    [Fact]
    public Task EnterOnAFileInTheListSavesOverItAfterConfirming() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(root =>
            File.WriteAllText(Path.Combine(root, "old.txt"), ""), saveName: "new.txt");
        harness.Press(Key.Tab);
        harness.Highlight("old.txt");

        harness.Press(Key.Enter);
        Assert.Equal("old.txt", harness.Model.SaveName);
        Assert.True(harness.Model.Confirm.IsOpen);

        harness.Press(Key.Y);
        Assert.Equal([Path.Combine(harness.Root, "old.txt")], harness.OutputPaths());
    });

    [Fact]
    public Task CtrlSSavesFromTheFileList() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, saveName: "a.txt");
        harness.Press(Key.Tab);

        harness.Press(Key.S, RawInputModifiers.Control);

        Assert.Equal([Path.Combine(harness.Root, "a.txt")], harness.OutputPaths());
    });

    [Fact]
    public Task TheFilterInUseIsReportedWithTheChoice() => OnUiThread(() =>
    {
        PickerFilter[] filters = [new("Text", ["*.txt"]), new("Markdown", ["*.md"])];
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { }, filters: filters, saveName: "a.md");

        harness.Press(Key.F, RawInputModifiers.Control);
        harness.Press(Key.Enter);

        Assert.Equal([Path.Combine(harness.Root, "a.md"), PickerWindowViewModel.FilterLinePrefix + "1"], harness.OutputLines());
    });

    [Fact]
    public Task SavingSeveralFilesAsksBeforeReplacingAnyThatExist() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(root =>
            File.WriteAllText(Path.Combine(root, "a.txt"), ""),
            directory: true, saveFileNames: ["a.txt", "b.txt"]);

        harness.Press(Key.O, RawInputModifiers.Control);
        Assert.True(harness.Model.Confirm.IsOpen);
        Assert.Empty(harness.ExitCodes);

        harness.Press(Key.Y);
        Assert.Equal([harness.Root], harness.OutputPaths());
    });

    [Fact]
    public Task AnOpenDialogHasNoNameBox() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(_ => { });

        Assert.False(harness.Model.IsSaveMode);
        harness.Press(Key.Tab);
        Assert.False(harness.Model.InSaveName);
    });
}
