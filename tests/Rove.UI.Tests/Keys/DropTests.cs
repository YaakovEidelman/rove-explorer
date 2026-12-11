using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Threading;
using Xunit;

namespace Rove.UI.Tests;

public sealed class DropTests : HeadlessTest
{
    private static void Fill(string root)
    {
        File.WriteAllText(Path.Combine(root, "a.txt"), "a");
        Directory.CreateDirectory(Path.Combine(root, "target"));
        Directory.CreateDirectory(Path.Combine(root, "other"));
        File.WriteAllText(Path.Combine(root, "other", "from-outside.txt"), "o");
    }

    private static DataTransfer UriList(params string[] paths)
    {
        DataTransfer transfer = new();
        transfer.Add(DataTransferItem.CreateText(string.Join("\r\n", paths.Select(p => new Uri(p).AbsoluteUri))));
        return transfer;
    }

    private static void DropOn(
        WindowHarness harness, Point at, DataTransfer data, RawInputModifiers mods = RawInputModifiers.None,
        DragDropEffects offered = DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link)
    {
        harness.Window.DragDrop(at, RawDragEventType.DragEnter, data, offered, mods);
        harness.Window.DragDrop(at, RawDragEventType.DragOver, data, offered, mods);
        Dispatcher.UIThread.RunJobs();
        harness.Window.DragDrop(at, RawDragEventType.Drop, data, offered, mods);
        harness.Settle();
    }

    [Fact]
    public Task DroppingAFileOnAFolderRowMovesItInOnTheSameFilesystem() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        DropOn(harness, harness.Window.CenterOf("target"), UriList(outside));

        Assert.True(File.Exists(Path.Combine(harness.Root, "target", "from-outside.txt")));
        Assert.False(File.Exists(outside));
    });

    [Fact]
    public Task CtrlDropCopiesInstead() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        DropOn(harness, harness.Window.CenterOf("target"), UriList(outside), RawInputModifiers.Control);

        Assert.True(File.Exists(Path.Combine(harness.Root, "target", "from-outside.txt")));
        Assert.True(File.Exists(outside));
    });

    [Fact]
    public Task DroppingOnEmptySpaceGoesIntoTheCurrentFolder() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        DropOn(harness, harness.Window.EmptySpace(), UriList(outside));

        Assert.True(File.Exists(Path.Combine(harness.Root, "from-outside.txt")));
        Assert.Contains("from-outside.txt", harness.Names());
    });

    [Fact]
    public Task DroppingWhereTheItemAlreadyLivesDoesNothing() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string here = Path.Combine(harness.Root, "a.txt");

        DropOn(harness, harness.Window.EmptySpace(), UriList(here));

        Assert.Equal(["a.txt"], harness.Names().Where(n => n.StartsWith('a')));
        Assert.False(harness.Model.Conflict.IsOpen);
    });

    [Fact]
    public Task DroppingAFolderOnItselfIsRefused() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string target = Path.Combine(harness.Root, "target");

        DropOn(harness, harness.Window.CenterOf("target"), UriList(target));

        Assert.True(Directory.Exists(target));
        Assert.False(Directory.Exists(Path.Combine(target, "target")));
    });

    [Fact]
    public Task DroppingOntoATakenNameAsks() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        File.WriteAllText(Path.Combine(harness.Root, "target", "from-outside.txt"), "old");
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        DropOn(harness, harness.Window.CenterOf("target"), UriList(outside), RawInputModifiers.Control);
        Assert.True(harness.Model.Conflict.IsOpen);

        harness.Press(Key.K);
        harness.Settle();
        Assert.Equal("old", File.ReadAllText(Path.Combine(harness.Root, "target", "from-outside.txt")));
        Assert.True(File.Exists(Path.Combine(harness.Root, "target", "from-outside (2).txt")));
    });

    [Fact]
    public Task DroppingOnATabPutsTheFilesInThatTabsFolder() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Press(Key.T, RawInputModifiers.Control);
        harness.GoTo(Path.Combine(harness.Root, "target"));
        harness.Press(Key.D1, RawInputModifiers.Alt);

        Avalonia.Controls.Button tab = Avalonia.VisualTree.VisualExtensions
            .GetVisualDescendants(harness.Window).OfType<Avalonia.Controls.Button>()
            .Where(b => b.Classes.Contains("tab") && b.IsEffectivelyVisible)
            .First(b => ((Rove.UI.ViewModels.FolderTab)b.DataContext!).Content.DirectoryListing.CurrentDir
                == Path.Combine(harness.Root, "target"));
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        DropOn(harness, tab.TranslatePoint(new(20, 10), harness.Window)!.Value, UriList(outside), RawInputModifiers.Control);

        Assert.True(File.Exists(Path.Combine(harness.Root, "target", "from-outside.txt")));
    });

    [Fact]
    public Task DroppingOnAPathSegmentPutsTheFilesThere() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string inside = Path.Combine(harness.Root, "target");
        harness.GoTo(inside);
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        Avalonia.Controls.Border crumb = Avalonia.VisualTree.VisualExtensions
            .GetVisualDescendants(harness.Window).OfType<Avalonia.Controls.Border>()
            .Where(b => b.Classes.Contains("crumb") && b.IsEffectivelyVisible)
            .First(b => b.DataContext is Rove.Core.Services.PathCrumb c && c.FullPath == harness.Root);

        DropOn(harness, crumb.TranslatePoint(new(4, 4), harness.Window)!.Value, UriList(outside));

        Assert.True(File.Exists(Path.Combine(harness.Root, "from-outside.txt")));
    });

    [Fact]
    public Task CtrlShiftDropMakesASymlink() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string outside = Path.Combine(harness.Root, "other", "from-outside.txt");

        DropOn(harness, harness.Window.CenterOf("target"), UriList(outside),
            RawInputModifiers.Control | RawInputModifiers.Shift);

        FileInfo link = new(Path.Combine(harness.Root, "target", "from-outside.txt"));
        Assert.NotNull(link.LinkTarget);
        Assert.True(File.Exists(outside));
    });
}
