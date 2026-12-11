using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Rove.UI.ViewModels;
using Xunit;

namespace Rove.UI.Tests;

public sealed class ContextMenuTests : HeadlessTest
{
    private static void Fill(string root)
    {
        File.WriteAllText(Path.Combine(root, "a.txt"), "a");
        File.WriteAllText(Path.Combine(root, "b.txt"), "b");
        Directory.CreateDirectory(Path.Combine(root, "folder"));
    }

    private static ContextMenu MenuOf(WindowHarness harness) =>
        harness.Window.GetVisualDescendants().OfType<ListBox>().First(l => l.IsEffectivelyVisible).ContextMenu!;

    private static MenuItem Entry(ContextMenu menu, string label) =>
        menu.Items.OfType<MenuItem>().First(i => LabelOf(i) == label);

    private static string[] Labels(ContextMenu menu) =>
        [.. menu.Items.OfType<MenuItem>().Select(LabelOf)];

    private static string LabelOf(MenuItem item) =>
        item.Header is Grid grid ? grid.Children.OfType<TextBlock>().First().Text ?? "" : item.Header?.ToString() ?? "";

    private static string ShortcutOf(MenuItem item) =>
        item.Header is Grid grid && grid.Children.OfType<TextBlock>().Skip(1).FirstOrDefault() is { } hint
            ? hint.Text ?? ""
            : "";

    private static void Invoke(ContextMenu menu, string label) =>
        menu.Items.OfType<MenuItem>().First(i => LabelOf(i) == label).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

    [Fact]
    public Task RightClickOnAFileSelectsItAndOffersFileEntriesWithShortcuts() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt", button: MouseButton.Right);
        harness.Settle();

        Assert.Equal("a.txt", harness.Content.HighlightedItem!.Name);
        ContextMenu menu = MenuOf(harness);
        Assert.True(menu.IsOpen);
        string[] labels = Labels(menu);
        Assert.Contains("Open", labels);
        Assert.Contains("Open With…", labels);
        Assert.Contains("Cut", labels);
        Assert.Contains("Copy", labels);
        Assert.Contains("Rename", labels);
        Assert.Contains("Properties", labels);
        Assert.DoesNotContain("Open in New Tab", labels);
        Assert.DoesNotContain("Add Bookmark", labels);

        MenuItem copy = menu.Items.OfType<MenuItem>().First(i => LabelOf(i) == "Copy");
        Assert.Equal(harness.Registry.HintFor("content.copy"), ShortcutOf(copy));
        Assert.NotEqual("", ShortcutOf(copy));
    });

    [Fact]
    public Task RightClickOnAFolderOffersFolderEntries() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("folder", button: MouseButton.Right);
        harness.Settle();

        string[] labels = Labels(MenuOf(harness));
        Assert.Contains("Open in New Tab", labels);
        Assert.Contains("Open Terminal Here", labels);
        Assert.Contains("Add Bookmark", labels);
        Assert.DoesNotContain("Open With…", labels);
    });

    [Fact]
    public Task RightClickInsideTheMarkedSetKeepsItAndActsOnAll() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt");
        harness.Window.Click("b.txt", RawInputModifiers.Control);

        harness.Window.Click("a.txt", button: MouseButton.Right);
        harness.Settle();

        Assert.Equal(["a.txt", "b.txt"], harness.Content.Marked().Order());
        Assert.DoesNotContain("Rename", Labels(MenuOf(harness)));
    });

    [Fact]
    public Task RightClickOutsideTheMarkedSetSelectsJustThatItem() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt");
        harness.Window.Click("b.txt", RawInputModifiers.Control);

        harness.Window.Click("folder", button: MouseButton.Right);
        harness.Settle();

        Assert.Empty(harness.Content.Marked());
        Assert.Equal("folder", harness.Content.HighlightedItem!.Name);
    });

    [Fact]
    public Task ChoosingAnEntryRunsTheSameCommandAsTheKey() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt", button: MouseButton.Right);
        harness.Settle();

        Invoke(MenuOf(harness), "Copy");
        harness.Settle();

        Assert.Contains("Copied 1 item", harness.Model.StatusLine);
    });

    [Fact]
    public Task RightClickOnEmptySpaceOffersCreateAndViewEntries() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click(harness.Window.EmptySpace(), button: MouseButton.Right);
        harness.Settle();

        ContextMenu menu = MenuOf(harness);
        string[] labels = Labels(menu);
        Assert.Contains("New Folder", labels);
        Assert.Contains("New File", labels);
        Assert.Contains("Select All", labels);
        Assert.Contains("Open Terminal Here", labels);
        Assert.Contains("Show Hidden Files", labels);
        Assert.Contains("Sort by", labels);
        Assert.Contains("View", labels);
        Assert.Contains("Properties", labels);
        // Paste is always listed, greyed out while there is nothing to paste.
        Assert.False(Entry(menu, "Paste").IsEnabled);

        MenuItem sort = menu.Items.OfType<MenuItem>().First(i => LabelOf(i) == "Sort by");
        MenuItem byName = sort.Items.OfType<MenuItem>().First(i => LabelOf(i) == "Name");
        Assert.True(byName.IsChecked);

        MenuItem hidden = menu.Items.OfType<MenuItem>().First(i => LabelOf(i) == "Show Hidden Files");
        Assert.False(hidden.IsChecked);
    });

    [Fact]
    public Task EmptySpaceMenuTogglesHiddenFilesAndSwitchesView() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click(harness.Window.EmptySpace(), button: MouseButton.Right);
        harness.Settle();
        bool before = harness.Content.DirectoryListing.ShowHidden;

        Invoke(MenuOf(harness), "Show Hidden Files");
        Assert.NotEqual(before, harness.Content.DirectoryListing.ShowHidden);

        MenuItem view = MenuOf(harness).Items.OfType<MenuItem>().First(i => LabelOf(i) == "View");
        view.Items.OfType<MenuItem>().First(i => LabelOf(i) == "Icons").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.True(harness.Content.IsIconView);
    });

    [Fact]
    public Task PasteIntoFolderIsEnabledOnlyOnceSomethingIsCopied() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("folder", button: MouseButton.Right);
        harness.Settle();
        Assert.False(Entry(MenuOf(harness), "Paste into Folder").IsEnabled);
        MenuOf(harness).Close();

        harness.Highlight("a.txt");
        harness.Press(Key.Y);
        harness.Window.Click("folder", button: MouseButton.Right);
        harness.Settle();
        Assert.True(Entry(MenuOf(harness), "Paste into Folder").IsEnabled);

        Invoke(MenuOf(harness), "Paste into Folder");
        harness.Settle();
        Assert.True(File.Exists(Path.Combine(harness.Root, "folder", "a.txt")));
    });

    [Fact]
    public Task TheKeyboardStillWorksAfterAMenuIsDismissed() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Window.Click("a.txt", button: MouseButton.Right);
        harness.Settle();
        MenuOf(harness).Close();

        Assert.Equal(Rove.UI.Services.Mode.Browse, harness.Model.GetCurrentMode());
        string before = harness.Content.HighlightedItem!.Name;
        harness.Press(Key.J);
        Assert.NotEqual(before, harness.Content.HighlightedItem!.Name);
    });

    [Fact]
    public Task InTheTrashTheMenuOffersPutBackAndDeletePermanently() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Content.InTrash = true;
        harness.Window.Click("a.txt", button: MouseButton.Right);
        harness.Settle();

        string[] labels = Labels(MenuOf(harness));
        Assert.Contains("Put Back", labels);
        Assert.Contains("Delete Permanently…", labels);
        Assert.DoesNotContain("Cut", labels);
    });
}
