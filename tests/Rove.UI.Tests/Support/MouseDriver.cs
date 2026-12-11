using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Rove.UI.ViewModels;

namespace Rove.UI.Tests;

/// <summary>Mouse input for headless windows, aimed at items by name instead of by pixel.</summary>
internal static class MouseDriver
{
    public static ListBoxItem RowOf(this TopLevel window, string name) =>
        window.GetVisualDescendants().OfType<ListBoxItem>()
            .First(i => i.IsEffectivelyVisible && i.DataContext is ListViewItem item && item.Name == name);

    public static Point CenterOf(this TopLevel window, string name)
    {
        ListBoxItem row = window.RowOf(name);
        return row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), window)!.Value;
    }

    /// <summary>A point inside the file list but below every row.</summary>
    public static Point EmptySpace(this TopLevel window)
    {
        ListBox list = window.GetVisualDescendants().OfType<ListBox>()
            .First(l => l.IsEffectivelyVisible && (l.Name == "content_list" || l.Name == "icon_list"));
        return list.TranslatePoint(new Point(list.Bounds.Width / 2, list.Bounds.Height - 6), window)!.Value;
    }

    public static void Click(
        this TopLevel window, Point at, RawInputModifiers mods = RawInputModifiers.None,
        MouseButton button = MouseButton.Left)
    {
        window.MouseMove(at, mods);
        window.MouseDown(at, button, mods);
        window.MouseUp(at, button, mods);
        Dispatcher.UIThread.RunJobs();
    }

    public static void Click(
        this TopLevel window, string name, RawInputModifiers mods = RawInputModifiers.None,
        MouseButton button = MouseButton.Left) =>
        window.Click(window.CenterOf(name), mods, button);

    public static void DoubleClick(this TopLevel window, string name)
    {
        Point at = window.CenterOf(name);
        window.Click(at);
        window.Click(at);
    }

    public static void Drag(this TopLevel window, Point from, Point to, RawInputModifiers mods = RawInputModifiers.None)
    {
        window.MouseMove(from, mods);
        window.MouseDown(from, MouseButton.Left, mods);
        const int steps = 6;
        for (int i = 1; i <= steps; i++)
        {
            Point p = new(from.X + (to.X - from.X) * i / steps, from.Y + (to.Y - from.Y) * i / steps);
            window.MouseMove(p, mods | RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }
        window.MouseUp(to, MouseButton.Left, mods);
        Dispatcher.UIThread.RunJobs();
    }

    public static string[] Marked(this ContentViewModel content) =>
        [.. content.DirectoryListing.Items.Where(i => i.IsMarked).Select(i => i.Name)];
}
