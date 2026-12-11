using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Xunit;

namespace Rove.UI.Tests;

public sealed class PickerMouseTests : HeadlessTest
{
    private static void Fill(string root)
    {
        File.WriteAllText(Path.Combine(root, "a.txt"), "a");
        File.WriteAllText(Path.Combine(root, "b.txt"), "b");
        Directory.CreateDirectory(Path.Combine(root, "folder"));
        File.WriteAllText(Path.Combine(root, "folder", "inner.txt"), "i");
    }

    [Fact]
    public Task SingleClickOnlySelects() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill);
        harness.Window.Click("b.txt");

        Assert.Equal("b.txt", harness.Content.HighlightedItem!.Name);
        Assert.Empty(harness.ExitCodes);
    });

    [Fact]
    public Task DoubleClickOnAFileChoosesIt() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill);
        harness.Window.DoubleClick("b.txt");

        Assert.Equal([0], harness.ExitCodes);
        Assert.Equal([Path.Combine(harness.Root, "b.txt")], harness.OutputPaths());
    });

    [Fact]
    public Task DoubleClickOnAFolderEntersIt() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill);
        harness.Window.DoubleClick("folder");
        harness.Settle();

        Assert.Empty(harness.ExitCodes);
        Assert.Equal(["inner.txt"], harness.Names());
    });

    [Fact]
    public Task DoubleClickInASaveDialogFillsTheNameAndSaves() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill, saveName: "new.txt");
        harness.Window.DoubleClick("a.txt");
        harness.Settle();

        // The file already exists, so saving over it asks first.
        Assert.True(harness.Model.Confirm.IsOpen);
        Assert.Empty(harness.ExitCodes);
    });

    [Fact]
    public Task MouseBackReturnsToThePreviousFolder() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill);
        harness.GoTo(Path.Combine(harness.Root, "folder"));

        harness.Window.Click(new Point(300, 300), button: MouseButton.XButton1);
        harness.Settle();

        Assert.Equal(harness.Root, harness.Content.DirectoryListing.CurrentDir);
    });

    [Fact]
    public Task CtrlClickMarksSeveralInAMultiplePicker() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill, multiple: true);
        harness.Window.Click("a.txt");
        harness.Window.Click("b.txt", RawInputModifiers.Control);
        harness.Press(Key.Enter, RawInputModifiers.None);

        // Enter on the highlighted file picks the marked set.
        Assert.Equal(["a.txt", "b.txt"], harness.Content.Marked().Order());
    });

    [Fact]
    public Task DroppingAFileOnAnOpenDialogChoosesIt() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill);
        string dropped = Path.Combine(harness.Root, "folder", "inner.txt");
        DataTransfer data = new();
        data.Add(DataTransferItem.CreateText(new Uri(dropped).AbsoluteUri));

        harness.Window.DragDrop(harness.Window.EmptySpace(), RawDragEventType.DragEnter, data, DragDropEffects.Copy, RawInputModifiers.None);
        harness.Window.DragDrop(harness.Window.EmptySpace(), RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
        harness.Settle();

        Assert.Equal([0], harness.ExitCodes);
        Assert.Equal([dropped], harness.OutputPaths());
        Assert.True(File.Exists(dropped));
    });

    [Fact]
    public Task DroppingOnASaveDialogDoesNotChooseOrCopyAnything() => OnUiThread(() =>
    {
        using PickerWindowHarness harness = PickerWindowHarness.Open(Fill, saveName: "new.txt");
        string dropped = Path.Combine(harness.Root, "folder", "inner.txt");
        DataTransfer data = new();
        data.Add(DataTransferItem.CreateText(new Uri(dropped).AbsoluteUri));

        harness.Window.DragDrop(harness.Window.EmptySpace(), RawDragEventType.DragEnter, data, DragDropEffects.Copy, RawInputModifiers.None);
        harness.Window.DragDrop(harness.Window.EmptySpace(), RawDragEventType.Drop, data, DragDropEffects.Copy, RawInputModifiers.None);
        harness.Settle();

        Assert.Empty(harness.ExitCodes);
        Assert.False(File.Exists(Path.Combine(harness.Root, "inner.txt")));
    });
}
