using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

public partial class MainWindow : Window
{
    private readonly KeyRepeatPacer _repeat;

    public MainWindow()
    {
        InitializeComponent();
        if (LoadIcon() is { } icon)
            Icon = icon;
        if (LoadBrandIcon() is { } brand)
            brand_icon.Source = brand;
        _repeat = new(() => WaylandKeyRepeat.RateOf(this), () => Environment.TickCount64);
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AddHandler(PointerPressedEvent, OnWindowPointerPressed, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, (_, e) => _repeat.Release(e.Key), RoutingStrategies.Tunnel);
        Deactivated += (_, _) => _repeat.Reset();
        completion_list.SelectionChanged += (_, _) =>
        {
            if (completion_list.SelectedIndex >= 0)
                completion_list.ScrollIntoView(completion_list.SelectedIndex);
        };
        tabs_scroll.LayoutUpdated += (_, _) => UpdateTabOverflow();
    }

    private void UpdateTabOverflow()
    {
        int count = tabs_items.ItemCount;
        double available = tabs_scroll.Viewport.Width;
        if (count == 0 || available <= 0)
            return;

        const double spacing = 4;
        double newTabWidth = tabnew_button.Bounds.Width;

        int visible = FitCount(count, available - spacing - newTabWidth, spacing);
        bool overflowing = visible < count;
        if (overflowing)
        {
            double reserved = spacing + newTabWidth + spacing + tabs_overflow_toggle.Bounds.Width;
            visible = FitCount(count, available - reserved, spacing);
        }

        for (int i = 0; i < count; i++)
        {
            if (tabs_items.ContainerFromIndex(i) is not Control container)
                continue;
            bool shouldShow = i < visible;
            if (container.IsVisible != shouldShow)
                container.IsVisible = shouldShow;
        }

        if (tabs_overflow_toggle.IsVisible != overflowing)
            tabs_overflow_toggle.IsVisible = overflowing;
        if (tabs_end_marker.IsVisible != overflowing)
            tabs_end_marker.IsVisible = overflowing;
    }

    private int FitCount(int count, double budget, double spacing)
    {
        double used = 0;
        int visible = 0;
        for (int i = 0; i < count; i++)
        {
            if (tabs_items.ContainerFromIndex(i) is not Control container)
                break;
            double next = used + (visible > 0 ? spacing : 0) + container.Bounds.Width;
            if (next > budget)
                break;
            used = next;
            visible++;
        }
        return visible;
    }

    private void OnOverflowItemClick(object? sender, RoutedEventArgs e) =>
        tabs_overflow_toggle.IsChecked = false;

    private void OnTabDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Control { DataContext: FolderTab tab })
            tab.BeginRename();
    }

    private static readonly TimeSpan TabCloseFadeDuration = TimeSpan.FromMilliseconds(200);

    private async void OnTabCloseClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: FolderTab tab } closeButton)
            return;

        if (closeButton.GetVisualAncestors().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("tab"))
            is { } tabButton)
        {
            tabButton.Classes.Add("closing");
            await Task.Delay(TabCloseFadeDuration);
        }

        tab.CloseCommand.Execute(null);
    }

    private static WindowIcon? LoadIcon()
    {
        using Stream? stream = typeof(MainWindow).Assembly.GetManifestResourceStream("png/rove-256.png");
        return stream is null ? null : new WindowIcon(stream);
    }

    private static Bitmap? LoadBrandIcon()
    {
        using Stream? stream = typeof(MainWindow).Assembly.GetManifestResourceStream("png/rove-32.png");
        return stream is null ? null : new Bitmap(stream);
    }

    // Mouse back/forward buttons move through history; the middle button closes a tab.
    private void OnWindowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;
        PointerUpdateKind kind = e.GetCurrentPoint(this).Properties.PointerUpdateKind;
        if (kind is PointerUpdateKind.XButton1Pressed or PointerUpdateKind.XButton2Pressed)
        {
            if (vm.GetCurrentMode() == Mode.Browse)
            {
                vm.RunCommand(kind == PointerUpdateKind.XButton1Pressed
                    ? CommandDef.ContentGoBack.Id
                    : CommandDef.ContentGoForward.Id);
            }
            e.Handled = true;
        }
        else if (kind == PointerUpdateKind.MiddleButtonPressed && e.Source is Visual source
            && source.GetSelfAndVisualAncestors().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("tab"))
                is { DataContext: FolderTab tab })
        {
            e.Handled = true;
            tab.CloseCommand.Execute(null);
        }
    }

    // Clicking the dimmed area outside an overlay closes it, like Esc.
    private void OnDimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && DataContext is MainWindowViewModel vm)
        {
            vm.HandleKey(Key.Escape, KeyModifiers.None);
            e.Handled = true;
        }
    }

    private void OnTabDragOver(object? sender, DragEventArgs e)
    {
        if (sender is Control { DataContext: FolderTab tab })
            FolderDropTarget.Over(sender, e, tab.Content.DirectoryListing.CurrentDir, DataContext as IWindowCommands);
    }

    private void OnTabDragLeave(object? sender, DragEventArgs e) => FolderDropTarget.Leave(sender);

    private void OnTabDrop(object? sender, DragEventArgs e)
    {
        if (sender is Control { DataContext: FolderTab tab })
        {
            FolderDropTarget.Drop(
                sender, e, tab.Content.DirectoryListing.CurrentDir, DataContext as IWindowCommands, tab.Content);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
            e.Handled = _repeat.Press(new(e.Key, e.KeyModifiers), () => vm.HandleKey(e.Key, e.KeyModifiers));
    }
}
