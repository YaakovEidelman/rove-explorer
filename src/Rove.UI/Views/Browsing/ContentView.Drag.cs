using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Rove.Core.Services;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

/// <summary>Dragging items out of the list, and dropping things onto it or onto a folder in it.</summary>
public partial class ContentView
{
    private ListViewItem? _hoverTarget;
    private string[]? _incoming;

    private void WireDragDrop()
    {
        DragDrop.SetAllowDrop(content_root, true);
        content_root.AddHandler(DragDrop.DragEnterEvent, OnDragEnter);
        content_root.AddHandler(DragDrop.DragOverEvent, OnDragOver);
        content_root.AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        content_root.AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private async Task StartDragAsync(ContentViewModel vm, ListViewItem item, PointerPressedEventArgs trigger)
    {
        try
        {
            string[] paths = vm.DragPaths(item);
            DataTransfer data = await DraggedFiles.BuildAsync(paths, TopLevel.GetTopLevel(this)?.StorageProvider);
            if (data.Items.Count == 0)
                return;
            await DragDrop.DoDragDropAsync(
                trigger, data, DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link);
        }
        catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or IOException)
        {
            // The platform refused to start a drag; the click already did its job.
        }
        finally
        {
            _dragging = false;
            ResetPress();
        }
    }

    private void OnDragEnter(object? sender, DragEventArgs e)
    {
        _incoming = DraggedFiles.Read(e.DataTransfer);
        OnDragOver(sender, e);
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        if (Vm is not { } vm || Commands is not { } commands)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }
        _incoming ??= DraggedFiles.Read(e.DataTransfer);
        ListViewItem? folder = FolderUnder(vm, e);
        if (folder is not null && _incoming.Contains(folder.Item.FullPath, StringComparer.Ordinal))
            folder = null;

        DropPlan? plan = PlanFor(vm, commands, _incoming, folder, e);
        e.DragEffects = plan?.Effect ?? DragDropEffects.None;
        e.Handled = true;
        Highlight(vm, plan is null ? null : folder, intoCurrent: plan is not null && folder is null);
    }

    private DropPlan? PlanFor(
        ContentViewModel vm, IWindowCommands commands, string[] sources, ListViewItem? folder, DragEventArgs e)
    {
        string target = folder?.Item.FullPath ?? vm.DirectoryListing.CurrentDir;
        if (!commands.DropsAreFileOperations)
            return sources.Length > 0 ? new DropPlan(target, DragDropEffects.Copy) : null;
        if (sources.Length == 0)
            return null;
        if (vm.InArchive || vm.InTrash || vm.IsAdminView)
            return null;
        return DropPlanner.Plan(sources, target, e.KeyModifiers, e.DragEffects, FileSystemId.Same);
    }

    private ListViewItem? FolderUnder(ContentViewModel vm, DragEventArgs e)
    {
        ListBox list = vm.IsIconView ? icon_list : content_list;
        Visual? hit = list.GetVisualAt(e.GetPosition(list));
        if (hit is null)
            return null;
        foreach (Visual ancestor in hit.GetSelfAndVisualAncestors())
        {
            if (ancestor is ListBoxItem { DataContext: ListViewItem { Item.IsDirectory: true } item })
                return item;
        }
        return null;
    }

    private void Highlight(ContentViewModel vm, ListViewItem? folder, bool intoCurrent)
    {
        if (!ReferenceEquals(_hoverTarget, folder))
        {
            if (_hoverTarget is not null)
                _hoverTarget.IsDropTarget = false;
            _hoverTarget = folder;
            if (folder is not null)
                folder.IsDropTarget = true;
        }
        vm.IsDropIntoFolder = intoCurrent;
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        _incoming = null;
        if (Vm is { } vm)
            Highlight(vm, null, intoCurrent: false);
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (Vm is not { } vm || Commands is not { } commands)
            return;
        string[] sources = _incoming is { Length: > 0 } cached ? cached : DraggedFiles.Read(e.DataTransfer);
        ListViewItem? folder = FolderUnder(vm, e);
        if (folder is not null && sources.Contains(folder.Item.FullPath, StringComparer.Ordinal))
            folder = null;
        DropPlan? plan = PlanFor(vm, commands, sources, folder, e);
        Highlight(vm, null, intoCurrent: false);
        _incoming = null;
        e.Handled = true;
        if (plan is not { } chosen)
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }
        e.DragEffects = chosen.Effect;
        if (!commands.DropsAreFileOperations)
        {
            commands.ReceiveDrop(sources);
            return;
        }
        _ = vm.DropAsync(sources, chosen.TargetDirectory, chosen.Effect);
    }
}
