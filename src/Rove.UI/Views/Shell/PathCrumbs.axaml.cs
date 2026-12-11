using Avalonia.Controls;
using Avalonia.Input;
using Rove.Core.Services;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

/// <summary>The clickable path in the top bar. Click a segment to go there, click empty space to type a path.</summary>
public partial class PathCrumbs : UserControl
{
    public PathCrumbs()
    {
        InitializeComponent();
    }

    private IWindowCommands? Commands => TopLevel.GetTopLevel(this)?.DataContext as IWindowCommands;

    private ContentViewModel? Vm => DataContext as ContentViewModel;

    private static PathCrumb? CrumbOf(object? sender) =>
        sender is Control { DataContext: PathCrumb crumb } ? crumb : null;

    private void OnCrumbPressed(object? sender, PointerPressedEventArgs e)
    {
        if (CrumbOf(sender) is not { } crumb || Vm is not { } vm)
            return;
        e.Handled = true;
        PointerUpdateKind kind = e.GetCurrentPoint(this).Properties.PointerUpdateKind;
        if (kind == PointerUpdateKind.LeftButtonPressed)
            _ = vm.SetCurrentDirectoryAsync(crumb.FullPath);
        else if (kind == PointerUpdateKind.MiddleButtonPressed)
            Commands?.RunCommand(CommandDef.NewTab.Id);
    }

    private void OnBackgroundPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        e.Handled = true;
        Commands?.RunCommand(CommandDef.ToggleEditPath.Id);
    }

    private void OnCrumbDragOver(object? sender, DragEventArgs e)
    {
        if (CrumbOf(sender) is { } crumb)
            FolderDropTarget.Over(sender, e, crumb.FullPath, Commands);
    }

    private void OnCrumbDragLeave(object? sender, DragEventArgs e) => FolderDropTarget.Leave(sender);

    private void OnCrumbDrop(object? sender, DragEventArgs e)
    {
        if (CrumbOf(sender) is { } crumb && Vm is { } vm)
            FolderDropTarget.Drop(sender, e, crumb.FullPath, Commands, vm);
    }
}
