using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Rove.UI.ViewModels;
using Xunit;

namespace Rove.UI.Tests;

public sealed class MouseOverlayTests : HeadlessTest
{
    private static void Fill(string root)
    {
        File.WriteAllText(Path.Combine(root, "a.txt"), "a");
        File.WriteAllText(Path.Combine(root, "b.txt"), "b");
        Directory.CreateDirectory(Path.Combine(root, "folder"));
    }

    private static Point CenterOfPaletteRow(WindowHarness harness, string title)
    {
        ListBoxItem row = harness.Window.GetVisualDescendants().OfType<ListBoxItem>()
            .First(i => i.IsEffectivelyVisible && i.DataContext is PaletteRow { Entry: { } entry }
                && entry.Command.Def.Title == title);
        return row.TranslatePoint(new(row.Bounds.Width / 2, row.Bounds.Height / 2), harness.Window)!.Value;
    }

    [Fact]
    public Task SingleClickOnAPaletteRowRunsIt() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        bool hiddenBefore = harness.Content.DirectoryListing.ShowHidden;
        harness.Press(Key.Space);
        Assert.True(harness.Model.Palette.IsPaletteOpen);

        harness.Window.Click(CenterOfPaletteRow(harness, "Toggle Hidden Files"));
        harness.Settle();

        Assert.False(harness.Model.Palette.IsPaletteOpen);
        Assert.NotEqual(hiddenBefore, harness.Content.DirectoryListing.ShowHidden);
    });

    [Fact]
    public Task ClickingOutsideAnOverlayClosesItLikeEscape() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Press(Key.Space);
        Assert.True(harness.Model.Palette.IsPaletteOpen);

        harness.Window.Click(new Point(6, 400));
        harness.Settle();

        Assert.False(harness.Model.Palette.IsPaletteOpen);
    });

    [Fact]
    public Task ClickingInsideTheCardDoesNotClose() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Press(Key.Space);
        Border card = harness.Window.GetVisualDescendants().OfType<Border>()
            .First(b => b.Classes.Contains("overlaycard") && b.IsEffectivelyVisible);

        harness.Window.Click(card.TranslatePoint(new(card.Bounds.Width - 8, 8), harness.Window)!.Value);

        Assert.True(harness.Model.Palette.IsPaletteOpen);
    });

    [Fact]
    public Task DoubleClickOnABookmarkGoesThere() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Bookmarks.Toggle(new(Path.Combine(harness.Root, "folder"), "folder", true));
        harness.Press(Key.B, RawInputModifiers.Shift);
        Assert.True(harness.Model.Bookmarks.IsOpen);

        ListBoxItem row = harness.Window.GetVisualDescendants().OfType<ListBoxItem>()
            .First(i => i.IsEffectivelyVisible && i.DataContext is BookmarkRow { IsAddNew: false });
        Point at = row.TranslatePoint(new(40, row.Bounds.Height / 2), harness.Window)!.Value;
        harness.Window.Click(at);
        Assert.True(harness.Model.Bookmarks.IsOpen);
        harness.Window.Click(at);
        harness.Settle();

        Assert.False(harness.Model.Bookmarks.IsOpen);
        Assert.Equal(Path.Combine(harness.Root, "folder"), harness.Content.DirectoryListing.CurrentDir);
    });

    [Fact]
    public Task TheConfirmCardButtonsAreClickable() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        bool accepted = false;
        harness.Model.Confirm.Request("Really?", () => accepted = true);
        harness.Settle();

        Button confirm = harness.Window.GetVisualDescendants().OfType<Button>()
            .First(b => b.IsEffectivelyVisible && b.Content as string == "Confirm");
        harness.Window.Click(confirm.TranslatePoint(new(10, 10), harness.Window)!.Value);

        Assert.True(accepted);
        Assert.False(harness.Model.Confirm.IsOpen);
    });

    [Fact]
    public Task MiddleClickOnATabClosesIt() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Press(Key.T, RawInputModifiers.Control);
        Assert.Equal(2, harness.Tabs.Items.Count);

        Button first = harness.Window.GetVisualDescendants().OfType<Button>()
            .First(b => b.Classes.Contains("tab") && b.IsEffectivelyVisible);
        harness.Window.Click(first.TranslatePoint(new(20, 10), harness.Window)!.Value, button: MouseButton.Middle);

        Assert.Single(harness.Tabs.Items);
    });

    [Fact]
    public Task ClickingATabSwitchesToIt() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Press(Key.T, RawInputModifiers.Control);
        Assert.Equal(1, harness.Tabs.ActiveIndex);

        Button first = harness.Window.GetVisualDescendants().OfType<Button>()
            .First(b => b.Classes.Contains("tab") && b.IsEffectivelyVisible);
        harness.Window.Click(first.TranslatePoint(new(20, 10), harness.Window)!.Value);

        Assert.Equal(0, harness.Tabs.ActiveIndex);
    });

    [Fact]
    public Task CtrlWheelInIconViewChangesTheIconSize() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        if (!harness.Content.IsIconView)
            harness.Content.SetViewMode(Rove.UI.Models.ContentViewMode.Icons);
        harness.Settle();
        Rove.UI.Models.IconSize before = harness.Content.IconSize;

        harness.Window.MouseWheel(harness.Window.CenterOf("a.txt"), new Vector(0, 1), RawInputModifiers.Control);

        Assert.NotEqual(before, harness.Content.IconSize);
    });

    [Fact]
    public Task ClickingASettingsSectionTabSwitchesSection() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(Fill);
        harness.Press(Key.OemComma);
        harness.Settle();
        int before = harness.Model.Settings.SelectedSectionIndex;

        Border tab = harness.Window.GetVisualDescendants().OfType<Border>()
            .Where(b => b.Classes.Contains("settingstab") && b.IsEffectivelyVisible)
            .First(b => b.DataContext is SettingsSectionTab { IsSelected: false });
        harness.Window.Click(tab.TranslatePoint(new(10, 8), harness.Window)!.Value);

        Assert.NotEqual(before, harness.Model.Settings.SelectedSectionIndex);
    });
}
