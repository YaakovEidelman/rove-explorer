using Avalonia.Controls;
using Avalonia.Input;
using Rove.Core.Services;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

/// <summary>Drop handling shared by things that stand for a folder: tabs and path-bar segments.</summary>
internal static class FolderDropTarget
{
    private static IDataTransfer? _lastData;
    private static string[] _lastPaths = [];

    private static string[] SourcesOf(DragEventArgs e)
    {
        if (!ReferenceEquals(_lastData, e.DataTransfer))
        {
            _lastData = e.DataTransfer;
            _lastPaths = DraggedFiles.Read(e.DataTransfer);
        }
        return _lastPaths;
    }

    public static void Over(object? sender, DragEventArgs e, string folder, IWindowCommands? commands)
    {
        DropPlan? plan = commands is { DropsAreFileOperations: true }
            ? DropPlanner.Plan(SourcesOf(e), folder, e.KeyModifiers, e.DragEffects, FileSystemId.Same)
            : null;
        e.DragEffects = plan?.Effect ?? DragDropEffects.None;
        e.Handled = true;
        if (sender is Control control)
            control.Classes.Set("droptarget", plan is not null);
    }

    public static void Leave(object? sender)
    {
        if (sender is Control control)
            control.Classes.Set("droptarget", false);
    }

    public static void Drop(object? sender, DragEventArgs e, string folder, IWindowCommands? commands, ContentViewModel owner)
    {
        Leave(sender);
        e.Handled = true;
        DropPlan? plan = commands is { DropsAreFileOperations: true }
            ? DropPlanner.Plan(SourcesOf(e), folder, e.KeyModifiers, e.DragEffects, FileSystemId.Same)
            : null;
        if (plan is not { } chosen)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }
        e.DragEffects = chosen.Effect;
        _ = owner.DropAsync(SourcesOf(e), chosen.TargetDirectory, chosen.Effect);
    }
}
