using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

public partial class PickerWindow : Window
{
    private readonly KeyRepeatPacer _repeat;

    public bool ExitOnClose { get; set; } = true;

    public PickerWindow()
    {
        InitializeComponent();
        if (LoadIcon() is { } icon)
            Icon = icon;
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
        DataContextChanged += (_, _) => WatchSaveName();
        Closed += (_, _) =>
        {
            if (ExitOnClose)
                Environment.Exit(PickerWindowViewModel.CancelExitCode);
        };
    }

    // The name box selects the name without its extension when it takes focus, the way save
    // dialogs usually do, and hands focus back to the window when you leave it so typed keys go
    // to the file list again.
    private void WatchSaveName()
    {
        if (DataContext is not PickerWindowViewModel vm)
            return;
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(PickerWindowViewModel.InSaveName))
                return;
            if (vm.InSaveName)
                Dispatcher.UIThread.Post(SelectNameStem, DispatcherPriority.Input);
            else
                Focus();
        };
        if (vm.InSaveName)
            Opened += (_, _) => Dispatcher.UIThread.Post(SelectNameStem, DispatcherPriority.Input);
    }

    private void SelectNameStem()
    {
        string text = save_name_box.Text ?? "";
        int dot = text.LastIndexOf('.');
        save_name_box.Focus();
        save_name_box.SelectionStart = 0;
        save_name_box.SelectionEnd = dot > 0 ? dot : text.Length;
    }

    private static WindowIcon? LoadIcon()
    {
        using Stream? stream = typeof(PickerWindow).Assembly.GetManifestResourceStream("png/rove-256.png");
        return stream is null ? null : new WindowIcon(stream);
    }

    private void OnWindowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not PickerWindowViewModel vm)
            return;
        PointerUpdateKind kind = e.GetCurrentPoint(this).Properties.PointerUpdateKind;
        if (kind is not (PointerUpdateKind.XButton1Pressed or PointerUpdateKind.XButton2Pressed))
            return;
        if (vm.GetCurrentMode() is Mode.Browse or Mode.PickerSaveName)
        {
            vm.RunCommand(kind == PointerUpdateKind.XButton1Pressed
                ? CommandDef.ContentGoBack.Id
                : CommandDef.ContentGoForward.Id);
        }
        e.Handled = true;
    }

    // Clicking the dimmed area outside the confirm card cancels it, like Esc.
    private void OnDimPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender) && DataContext is PickerWindowViewModel vm)
        {
            vm.HandleKey(Key.Escape, KeyModifiers.None);
            e.Handled = true;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is PickerWindowViewModel vm)
            e.Handled = _repeat.Press(new(e.Key, e.KeyModifiers), () => vm.HandleKey(e.Key, e.KeyModifiers));
    }
}
