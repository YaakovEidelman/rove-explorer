using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Xunit;

namespace Rove.UI.Tests;

public sealed class ConflictPromptTests : HeadlessTest
{
    private static void Fill(string root)
    {
        File.WriteAllText(Path.Combine(root, "a.txt"), "new-a");
        File.WriteAllText(Path.Combine(root, "b.txt"), "new-b");
        Directory.CreateDirectory(Path.Combine(root, "dest"));
        File.WriteAllText(Path.Combine(root, "dest", "a.txt"), "old-a");
        File.WriteAllText(Path.Combine(root, "dest", "b.txt"), "old-b");
        Directory.CreateDirectory(Path.Combine(root, "pics"));
        File.WriteAllText(Path.Combine(root, "pics", "x.png"), "new-x");
        Directory.CreateDirectory(Path.Combine(root, "dest", "pics"));
        File.WriteAllText(Path.Combine(root, "dest", "pics", "keep.png"), "keep");
    }

    private static void CopyThenPasteIntoDest(WindowHarness harness, params string[] names)
    {
        harness.Highlight(names[0]);
        harness.Press(Key.V);
        foreach (string name in names.Skip(1))
        {
            harness.Highlight(name);
            harness.Press(Key.V);
        }
        harness.Press(Key.Y);
        harness.GoTo(Path.Combine(harness.Root, "dest"));
        harness.Press(Key.P);
    }

    private static string Read(WindowHarness harness, string relative) =>
        File.ReadAllText(Path.Combine(harness.Root, relative));

    [Fact]
    public Task PastingOntoATakenNameAsksInsteadOfFailing() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt");

        Assert.True(harness.Model.Conflict.IsOpen);
        Assert.Equal(Rove.UI.Services.Mode.Conflict, harness.Model.GetCurrentMode());
        Assert.Contains("a.txt", harness.Model.Conflict.Message);
        Assert.Equal("old-a", Read(harness, "dest/a.txt"));
    });

    [Fact]
    public Task ReplaceKeyOverwrites() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt");
        harness.Press(Key.R);
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("new-a", Read(harness, "dest/a.txt"));
    });

    [Fact]
    public Task SkipKeyLeavesTheExistingFile() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt");
        harness.Press(Key.S);
        harness.Settle();

        Assert.Equal("old-a", Read(harness, "dest/a.txt"));
        Assert.Contains("Skipped", harness.Model.StatusLine);
    });

    [Fact]
    public Task KeepBothKeyWritesANumberedCopyAndUndoRemovesOnlyIt() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt");
        harness.Press(Key.K);
        harness.Settle();

        Assert.Equal("old-a", Read(harness, "dest/a.txt"));
        Assert.Equal("new-a", Read(harness, "dest/a (2).txt"));

        harness.Press(Key.U);
        harness.Settle();
        Assert.False(File.Exists(Path.Combine(harness.Root, "dest", "a (2).txt")));
        Assert.True(File.Exists(Path.Combine(harness.Root, "dest", "a.txt")));
    });

    [Fact]
    public Task EscapeCancelsTheWholeTransfer() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt", "b.txt");
        harness.Press(Key.Escape);
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("old-a", Read(harness, "dest/a.txt"));
        Assert.Equal("old-b", Read(harness, "dest/b.txt"));
    });

    [Fact]
    public Task WithoutApplyToAllEachConflictIsAskedInTurn() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt", "b.txt");
        Assert.True(harness.Model.Conflict.CanApplyToAll);

        harness.Press(Key.R);
        Assert.True(harness.Model.Conflict.IsOpen);
        Assert.False(harness.Model.Conflict.CanApplyToAll);
        harness.Press(Key.S);
        harness.Settle();

        Assert.Equal("new-a", Read(harness, "dest/a.txt"));
        Assert.Equal("old-b", Read(harness, "dest/b.txt"));
    });

    [Fact]
    public Task ApplyToAllAnswersTheRest() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt", "b.txt");
        harness.Press(Key.A);
        Assert.True(harness.Model.Conflict.ApplyToAll);
        harness.Press(Key.R);
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("new-a", Read(harness, "dest/a.txt"));
        Assert.Equal("new-b", Read(harness, "dest/b.txt"));
    });

    [Fact]
    public Task FolderOntoFolderSaysMergeAndKeepsWhatWasThere() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "pics");

        Assert.Equal("Merge", harness.Model.Conflict.ReplaceLabel);
        Assert.Contains("Merge", harness.Model.Conflict.Detail);
        harness.Press(Key.R);
        harness.Settle();

        Assert.Equal("keep", Read(harness, "dest/pics/keep.png"));
        Assert.Equal("new-x", Read(harness, "dest/pics/x.png"));
    });

    [Fact]
    public Task MergeIsNotUndoableSoUndoLeavesTheMergedFolder() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "pics");
        harness.Press(Key.R);
        harness.Settle();

        harness.Press(Key.U);
        harness.Settle();
        Assert.True(File.Exists(Path.Combine(harness.Root, "dest", "pics", "keep.png")));
    });

    [Fact]
    public Task TheButtonsOnTheCardAreClickable() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt");

        Button skip = harness.Window.GetVisualDescendants().OfType<Button>()
            .First(b => b.IsEffectivelyVisible && b.Content as string == "Skip");
        harness.Window.Click(skip.TranslatePoint(new(8, 8), harness.Window)!.Value);
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("old-a", Read(harness, "dest/a.txt"));
    });

    [Fact]
    public Task ClickingOutsideTheCardCancels() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        CopyThenPasteIntoDest(harness, "a.txt");

        harness.Window.Click(new Avalonia.Point(4, 300));
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("old-a", Read(harness, "dest/a.txt"));
    });

    [Fact]
    public Task CopyingIntoTheSameFolderMakesNumberedCopiesWithoutAsking() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Highlight("a.txt");
        harness.Press(Key.Y);
        harness.Press(Key.P);
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("new-a", Read(harness, "a (2).txt"));

        harness.Press(Key.U);
        harness.Settle();
        Assert.False(File.Exists(Path.Combine(harness.Root, "a (2).txt")));
    });

    [Fact]
    public Task CuttingAndPastingIntoTheSameFolderDoesNothing() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Highlight("a.txt");
        harness.Press(Key.X);
        harness.Press(Key.P);
        harness.Settle();

        Assert.False(harness.Model.Conflict.IsOpen);
        Assert.Equal("new-a", Read(harness, "a.txt"));
        Assert.DoesNotContain("a (2).txt", harness.Names());
    });

    [Fact]
    public Task MovingOntoATakenNameReplacesAndRemovesTheSource() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Highlight("a.txt");
        harness.Press(Key.X);
        harness.GoTo(Path.Combine(harness.Root, "dest"));
        harness.Press(Key.P);
        Assert.True(harness.Model.Conflict.IsOpen);
        harness.Press(Key.R);
        harness.Settle();

        Assert.Equal("new-a", Read(harness, "dest/a.txt"));
        Assert.False(File.Exists(Path.Combine(harness.Root, "a.txt")));
    });
}
