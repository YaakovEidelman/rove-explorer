using Avalonia;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Avalonia.Input;
using Rove.UI.Services;
using Xunit;

namespace Rove.UI.Tests;

public sealed class MouseClickTests : HeadlessTest
{
    private static void Fill(string root)
    {
        foreach (string name in new[] { "a.txt", "b.txt", "c.txt", "d.txt", "e.txt" })
            File.WriteAllText(Path.Combine(root, name), name);
        Directory.CreateDirectory(Path.Combine(root, "alpha"));
        Directory.CreateDirectory(Path.Combine(root, "beta"));
        File.WriteAllText(Path.Combine(root, "beta", "inner.txt"), "x");
    }

    [Fact]
    public Task ClickMovesTheCursorAndLeavesNothingMarked() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("c.txt");

        Assert.Equal("c.txt", harness.Content.HighlightedItem!.Name);
        Assert.Empty(harness.Content.Marked());
    });

    [Fact]
    public Task CtrlClickTogglesMarksAndIncludesTheItemTheCursorWasOn() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("b.txt");
        harness.Window.Click("d.txt", RawInputModifiers.Control);

        Assert.Equal(["b.txt", "d.txt"], harness.Content.Marked().Order());

        harness.Window.Click("b.txt", RawInputModifiers.Control);
        Assert.Equal(["d.txt"], harness.Content.Marked());
    });

    [Fact]
    public Task ARubberBandDrawnUpwardKeepsTheMarkedCountInTheStatusBarCurrent() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string[] names = harness.Names();
        string shown = harness.Model.ItemSummary;
        harness.Model.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(harness.Model.ItemSummary))
                shown = harness.Model.ItemSummary;
        };

        // Drawn upward, the cursor stays on the last row while more rows join the band, so only
        // the marks change; the status bar must still hear about it.
        harness.Window.Drag(harness.Window.EmptySpace(), harness.Window.CenterOf(names[0]));

        Assert.Equal(names.Length, harness.Content.Marked().Length);
        Assert.Contains($"{names.Length} marked", shown);
    });

    [Fact]
    public Task ShiftClickSelectsTheRangeFromTheAnchor() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string[] names = harness.Names();
        harness.Window.Click(names[1]);
        harness.Window.Click(names[4], RawInputModifiers.Shift);

        Assert.Equal(names[1..5].Order(), harness.Content.Marked().Order());

        // The anchor stays put, so shifting back shrinks the range.
        harness.Window.Click(names[2], RawInputModifiers.Shift);
        Assert.Equal(names[1..3].Order(), harness.Content.Marked().Order());
    });

    [Fact]
    public Task CtrlShiftClickAddsARangeToWhatIsAlreadyMarked() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string[] names = harness.Names();
        harness.Window.Click(names[0]);
        harness.Window.Click(names[1], RawInputModifiers.Control);
        harness.Window.Click(names[4], RawInputModifiers.Control);
        harness.Window.Click(names[6], RawInputModifiers.Control | RawInputModifiers.Shift);

        Assert.Contains(names[0], harness.Content.Marked());
        Assert.Contains(names[1], harness.Content.Marked());
        Assert.Contains(names[5], harness.Content.Marked());
        Assert.Contains(names[6], harness.Content.Marked());
        Assert.DoesNotContain(names[2], harness.Content.Marked());
    });

    [Fact]
    public Task DoubleClickOnAFolderGoesIn() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.DoubleClick("beta");
        harness.Settle();

        Assert.Equal(Path.Combine(harness.Root, "beta"), harness.Content.DirectoryListing.CurrentDir);
        Assert.Equal(["inner.txt"], harness.Names());
    });

    [Fact]
    public Task ClickingEmptySpaceClearsTheMarksAndTheSelection() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt");
        harness.Window.Click("c.txt", RawInputModifiers.Control);
        Assert.NotEmpty(harness.Content.Marked());

        harness.Window.Click(harness.Window.EmptySpace());

        Assert.Empty(harness.Content.Marked());
        Assert.Null(harness.Content.HighlightedItem);
    });

    [Fact]
    public Task DraggingARectangleFromEmptySpaceMarksTheRowsItTouches() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        string[] names = harness.Names();
        Avalonia.Point bottom = harness.Window.EmptySpace();
        Avalonia.Point first = harness.Window.CenterOf(names[1]);
        Avalonia.Point third = harness.Window.CenterOf(names[3]);

        harness.Window.Drag(new(bottom.X, bottom.Y), new(first.X, (first.Y + third.Y) / 2 + 8));

        Assert.Contains(names[3], harness.Content.Marked());
        Assert.Contains(names[4], harness.Content.Marked());
        Assert.DoesNotContain(names[1], harness.Content.Marked());
    });

    [Fact]
    public Task MiddleClickOnAFolderOpensItInANewTab() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("beta", button: MouseButton.Middle);
        harness.Settle();

        Assert.Equal(2, harness.Tabs.Items.Count);
        Assert.Equal(Path.Combine(harness.Root, "beta"), harness.Content.DirectoryListing.CurrentDir);
    });

    [Fact]
    public Task MiddleClickOnAFileDoesNothing() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt", button: MouseButton.Middle);

        Assert.Single(harness.Tabs.Items);
    });

    [Fact]
    public Task MouseBackAndForwardButtonsWalkHistory() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.GoTo(Path.Combine(harness.Root, "beta"));
        Avalonia.Point anywhere = harness.Window.EmptySpace();

        harness.Window.Click(anywhere, button: MouseButton.XButton1);
        harness.Settle();
        Assert.Equal(harness.Root, harness.Content.DirectoryListing.CurrentDir);

        harness.Window.Click(anywhere, button: MouseButton.XButton2);
        harness.Settle();
        Assert.Equal(Path.Combine(harness.Root, "beta"), harness.Content.DirectoryListing.CurrentDir);
    });

    [Fact]
    public Task ClickingAnAlreadyMarkedItemKeepsTheMarksUntilYouRelease() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt");
        harness.Window.Click("b.txt", RawInputModifiers.Control);
        harness.Window.Click("c.txt", RawInputModifiers.Control);
        Assert.Equal(3, harness.Content.Marked().Length);

        Avalonia.Point at = harness.Window.CenterOf("b.txt");
        harness.Window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
        Assert.Equal(3, harness.Content.Marked().Length);
        harness.Window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);

        Assert.Empty(harness.Content.Marked());
        Assert.Equal("b.txt", harness.Content.HighlightedItem!.Name);
    });

    [Fact]
    public Task ClickingAColumnHeaderSortsAndAgainReverses() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        Assert.False(harness.Content.DirectoryListing.SortDescending);

        Avalonia.Controls.Border sizeHeader = Avalonia.VisualTree.VisualExtensions
            .GetVisualDescendants(harness.Window).OfType<Avalonia.Controls.Border>()
            .First(b => b.Classes.Contains("colcell") && (string?)b.Tag == "2");
        Avalonia.Point at = sizeHeader.TranslatePoint(new(10, 10), harness.Window)!.Value;

        harness.Window.Click(at);
        Assert.Equal(Rove.UI.Models.SortKey.Size, harness.Content.DirectoryListing.SortBy);
        bool first = harness.Content.DirectoryListing.SortDescending;

        harness.Window.Click(at);
        Assert.NotEqual(first, harness.Content.DirectoryListing.SortDescending);
    });

    [Fact]
    public Task ClickingAPathSegmentGoesThere() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.GoTo(Path.Combine(harness.Root, "beta"));

        Avalonia.Controls.Border crumb = Avalonia.VisualTree.VisualExtensions
            .GetVisualDescendants(harness.Window).OfType<Avalonia.Controls.Border>()
            .Where(b => b.Classes.Contains("crumb") && b.IsEffectivelyVisible)
            .First(b => b.DataContext is Rove.Core.Services.PathCrumb { IsLast: false } c
                && string.Equals(c.FullPath, harness.Root, StringComparison.Ordinal));
        harness.Window.Click(crumb.TranslatePoint(new(4, 4), harness.Window)!.Value);
        harness.Settle();

        Assert.Equal(harness.Root, harness.Content.DirectoryListing.CurrentDir);
    });

    [Fact]
    public Task ClickingEmptyPathBarSpaceStartsEditingThePath() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        Avalonia.Controls.Border bar = Avalonia.VisualTree.VisualExtensions
            .GetVisualDescendants(harness.Window).OfType<Avalonia.Controls.Border>()
            .First(b => b.Name == "crumb_background");
        harness.Window.Click(bar.TranslatePoint(new(bar.Bounds.Width - 10, bar.Bounds.Height / 2), harness.Window)!.Value);

        Assert.True(harness.Content.InEditPath);
    });
}
