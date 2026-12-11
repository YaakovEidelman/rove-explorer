using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Rove.UI.Services;

namespace Rove.UI.Behaviors;

/// <summary>
/// Makes a list in an overlay respond to the mouse: clicking selects (the list already does that), and a
/// double click (or a single click, for menu-like lists) runs the command Enter would run.
/// </summary>
public static class ListActivation
{
    public static readonly AttachedProperty<string?> CommandIdProperty =
        AvaloniaProperty.RegisterAttached<ListBox, ListBox, string?>("CommandId");

    public static readonly AttachedProperty<bool> SingleClickProperty =
        AvaloniaProperty.RegisterAttached<ListBox, ListBox, bool>("SingleClick");

    static ListActivation()
    {
        CommandIdProperty.Changed.AddClassHandler<ListBox>(OnChanged);
    }

    public static string? GetCommandId(ListBox list) => list.GetValue(CommandIdProperty);

    public static void SetCommandId(ListBox list, string? value) => list.SetValue(CommandIdProperty, value);

    public static bool GetSingleClick(ListBox list) => list.GetValue(SingleClickProperty);

    public static void SetSingleClick(ListBox list, bool value) => list.SetValue(SingleClickProperty, value);

    private static void OnChanged(ListBox list, AvaloniaPropertyChangedEventArgs e)
    {
        list.Tapped -= OnTapped;
        list.DoubleTapped -= OnDoubleTapped;
        if (e.NewValue is not string)
            return;
        list.Tapped += OnTapped;
        list.DoubleTapped += OnDoubleTapped;
    }

    private static void OnTapped(object? sender, TappedEventArgs e)
    {
        if (sender is ListBox list && GetSingleClick(list))
            Run(list, e);
    }

    private static void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is ListBox list && !GetSingleClick(list))
            Run(list, e);
    }

    private static void Run(ListBox list, RoutedEventArgs e)
    {
        if (GetCommandId(list) is not { } id || e.Source is not Visual source)
            return;
        bool onItem = source.GetSelfAndVisualAncestors().OfType<ListBoxItem>().Any();
        if (!onItem)
            return;
        if (TopLevel.GetTopLevel(list)?.DataContext is IWindowCommands commands)
        {
            commands.RunCommand(id);
            e.Handled = true;
        }
    }
}
