using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Rove.UI.Models;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

/// <summary>Mouse handling for the file list: clicks, double clicks, rubber band, right click, column headers.</summary>
public partial class ContentView
{
    private const double MoveThreshold = 6;

    private ListViewItem? _pressedItem;
    private ListViewItem? _deferredPlainClick;
    private PointerPressedEventArgs? _pressArgs;
    private Point _pressPoint;
    private bool _dragging;
    private bool _rubberPending;
    private bool _rubberActive;
    private bool _rubberAdditive;
    private Point _rubberOrigin;
    private HashSet<ListViewItem> _rubberBaseline = [];

    private IWindowCommands? Commands => TopLevel.GetTopLevel(this)?.DataContext as IWindowCommands;

    private ContentViewModel? Vm => DataContext as ContentViewModel;

    private void WirePointer()
    {
        foreach (ListBox list in new[] { content_list, icon_list })
        {
            list.AddHandler(PointerPressedEvent, OnListPressed, RoutingStrategies.Tunnel);
            list.AddHandler(PointerMovedEvent, OnListMoved, RoutingStrategies.Tunnel);
            list.AddHandler(PointerReleasedEvent, OnListReleased, RoutingStrategies.Tunnel);
            list.AddHandler(PointerCaptureLostEvent, OnListCaptureLost, RoutingStrategies.Tunnel);
        }
        icon_list.AddHandler(PointerWheelChangedEvent, OnIconWheel, RoutingStrategies.Tunnel);
    }

    private static ListViewItem? ItemAt(ListBox list, object? source)
    {
        if (source is not Visual visual)
            return null;
        foreach (Visual ancestor in visual.GetSelfAndVisualAncestors())
        {
            if (ancestor is ListBoxItem { DataContext: ListViewItem item } && ReferenceEquals(ItemsOwner(ancestor), list))
                return item;
        }
        return null;
    }

    private static ListBox? ItemsOwner(Visual container) => container.FindAncestorOfType<ListBox>();

    private static bool InsideTextBox(object? source) =>
        source is Visual visual && visual.GetSelfAndVisualAncestors().OfType<TextBox>().Any();

    private void OnListPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not ListBox list || Vm is not { } vm || InsideTextBox(e.Source))
            return;
        PointerUpdateKind kind = e.GetCurrentPoint(list).Properties.PointerUpdateKind;
        ListViewItem? item = ItemAt(list, e.Source);
        KeyModifiers mods = e.KeyModifiers;

        switch (kind)
        {
            case PointerUpdateKind.RightButtonPressed:
                e.Handled = true;
                ShowContextMenu(list, item);
                return;

            case PointerUpdateKind.MiddleButtonPressed:
                e.Handled = true;
                if (item is { Item.IsDirectory: true })
                {
                    vm.ClickItem(item, KeyModifiers.None);
                    Commands?.RunCommand(CommandDef.OpenInNewTab.Id);
                }
                return;

            case PointerUpdateKind.LeftButtonPressed:
                break;

            default:
                return;
        }

        e.Handled = true;
        ResetPress();
        if (item is not null)
        {
            if (e.ClickCount >= 2 && (mods & (KeyModifiers.Control | KeyModifiers.Shift)) == 0)
            {
                vm.ClickItem(item, KeyModifiers.None);
                Commands?.RunCommand(CommandDef.ContentGetItem.Id);
                return;
            }
            bool inMultiSelection = mods == KeyModifiers.None && item.IsMarked
                && vm.DirectoryListing.Items.Count(i => i.IsMarked) > 1;
            if (inMultiSelection)
                _deferredPlainClick = item;
            else
                vm.ClickItem(item, mods);
            _pressedItem = item;
            _pressPoint = e.GetPosition(list);
            _pressArgs = e;
            return;
        }

        _rubberAdditive = mods.HasFlag(KeyModifiers.Control) || mods.HasFlag(KeyModifiers.Shift);
        if (!_rubberAdditive)
            vm.ClickEmptySpace();
        _rubberBaseline = _rubberAdditive ? [.. vm.DirectoryListing.Items.Where(i => i.IsMarked)] : [];
        _rubberOrigin = e.GetPosition(list);
        _rubberPending = true;
        e.Pointer.Capture(list);
    }

    private void OnListMoved(object? sender, PointerEventArgs e)
    {
        if (sender is not ListBox list || Vm is not { } vm)
            return;
        Point point = e.GetPosition(list);

        if (_pressedItem is { } item && !_dragging && _pressArgs is { } args
            && e.GetCurrentPoint(list).Properties.IsLeftButtonPressed
            && Distance(point, _pressPoint) >= MoveThreshold)
        {
            _dragging = true;
            _deferredPlainClick = null;
            _ = StartDragAsync(vm, item, args);
            return;
        }

        if ((_rubberPending || _rubberActive) && e.GetCurrentPoint(list).Properties.IsLeftButtonPressed)
        {
            if (!_rubberActive && Distance(point, _rubberOrigin) < MoveThreshold)
                return;
            _rubberActive = true;
            UpdateRubber(list, vm, point);
        }
    }

    private void OnListReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (Vm is { } vm && _deferredPlainClick is { } deferred && !_dragging)
            vm.ClickItem(deferred, KeyModifiers.None);
        if (_rubberPending || _rubberActive)
            e.Pointer.Capture(null);
        ResetPress();
    }

    private void OnListCaptureLost(object? sender, PointerCaptureLostEventArgs e) => ResetPress();

    private void ResetPress()
    {
        _pressedItem = null;
        _deferredPlainClick = null;
        _pressArgs = null;
        _rubberPending = false;
        _rubberActive = false;
        rubber_band.IsVisible = false;
    }

    private static double Distance(Point a, Point b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    private void UpdateRubber(ListBox list, ContentViewModel vm, Point point)
    {
        double left = Math.Max(0, Math.Min(_rubberOrigin.X, point.X));
        double top = Math.Max(0, Math.Min(_rubberOrigin.Y, point.Y));
        double right = Math.Min(list.Bounds.Width, Math.Max(_rubberOrigin.X, point.X));
        double bottom = Math.Min(list.Bounds.Height, Math.Max(_rubberOrigin.Y, point.Y));
        Rect band = new(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top));

        rubber_band.Margin = new Thickness(band.X, band.Y, 0, 0);
        rubber_band.Width = band.Width;
        rubber_band.Height = band.Height;
        rubber_band.IsVisible = true;

        HashSet<ListViewItem> chosen = [.. _rubberBaseline];
        IList<ListViewItem> items = vm.DirectoryListing.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (list.ContainerFromIndex(i) is not Control container)
                continue;
            Point? origin = container.TranslatePoint(default, list);
            if (origin is null)
                continue;
            if (band.Intersects(new Rect(origin.Value, container.Bounds.Size)))
                chosen.Add(items[i]);
        }
        vm.SelectByRectangle([.. chosen], additive: false);
    }

    private void OnIconWheel(object? sender, PointerWheelEventArgs e)
    {
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || Vm is not { } vm || e.Delta.Y == 0)
            return;
        if (vm.StepIconSize(e.Delta.Y > 0 ? 1 : -1))
            e.Handled = true;
    }

    private void ShowContextMenu(ListBox list, ListViewItem? item)
    {
        if (Vm is not { } vm || Commands is not { } commands)
            return;
        Task<bool> hasFiles = vm.ClipboardHasFilesAsync();
        ContextMenu menu;
        if (item is not null)
        {
            vm.PrepareContextItem(item);
            menu = ContentContextMenu.ForItem(vm, commands, item, hasFiles);
        }
        else
        {
            vm.ClickEmptySpace();
            menu = ContentContextMenu.ForBackground(vm, commands, hasFiles);
        }
        list.ContextMenu = menu;
        if (menu.Items.Count > 0)
            menu.Open(list);
    }

    private static readonly string[] _sortCommandIds =
    [
        CommandDef.SortByName.Id, CommandDef.SortByType.Id, CommandDef.SortBySize.Id, CommandDef.SortByModified.Id,
    ];

    private void OnHeaderPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control { Tag: string tag } || !int.TryParse(tag, out int column)
            || column < 0 || column >= _sortCommandIds.Length)
            return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        e.Handled = true;
        Commands?.RunCommand(_sortCommandIds[column]);
    }

    private void OnColumnDragDelta(object? sender, VectorEventArgs e)
    {
        if (sender is Thumb { Tag: string tag } && int.TryParse(tag, out int column)
            && Vm is { } vm && column >= 0 && column < vm.Columns.Count)
            vm.Columns[column].ResizeBy(e.Vector.X);
    }

    private void OnColumnGripDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Thumb { Tag: string tag } && int.TryParse(tag, out int column)
            && Vm is { } vm && column >= 0 && column < vm.Columns.Count)
            vm.Columns[column].ResetWidth();
    }
}
