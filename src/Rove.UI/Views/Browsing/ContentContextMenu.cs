using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Rove.Core.Services;
using Rove.UI.Models;
using Rove.UI.Services;
using Rove.UI.ViewModels;

namespace Rove.UI.Views;

/// <summary>
/// Builds the right-click menus. Every entry runs the command the key runs (by id, through the window's
/// command registry) or a ContentViewModel method; the shortcut shown on the right is looked up from the keymap.
/// </summary>
public sealed class ContentContextMenu
{
    private readonly ContentViewModel _content;
    private readonly IWindowCommands _commands;
    private readonly ContextMenu _menu = new() { Classes = { "rovemenu" } };
    private readonly List<MenuItem> _pasteEntries = [];

    private ContentContextMenu(ContentViewModel content, IWindowCommands commands)
    {
        _content = content;
        _commands = commands;
    }

    /// <summary>
    /// The menu for a right click on an item (call <see cref="ContentViewModel.PrepareContextItem"/> first).
    /// <paramref name="clipboardHasFiles"/> may still be running (asking the system clipboard can take a
    /// moment); the menu opens at once with its paste entries greyed out and enables them when it answers.
    /// </summary>
    public static ContextMenu ForItem(
        ContentViewModel content, IWindowCommands commands, ListViewItem item, Task<bool> clipboardHasFiles)
    {
        ContentContextMenu builder = new(content, commands);
        builder.BuildItem(item);
        builder.EnablePaste(clipboardHasFiles);
        return builder._menu;
    }

    /// <summary>The menu for a right click on empty space; see <see cref="ForItem"/> for the clipboard task.</summary>
    public static ContextMenu ForBackground(
        ContentViewModel content, IWindowCommands commands, Task<bool> clipboardHasFiles)
    {
        ContentContextMenu builder = new(content, commands);
        builder.BuildBackground();
        builder.EnablePaste(clipboardHasFiles);
        return builder._menu;
    }

    private void EnablePaste(Task<bool> clipboardHasFiles)
    {
        foreach (MenuItem entry in _pasteEntries)
            entry.IsEnabled = clipboardHasFiles.IsCompletedSuccessfully && clipboardHasFiles.Result;
        if (!clipboardHasFiles.IsCompleted && _pasteEntries.Count > 0)
            _ = EnablePasteWhenKnownAsync(clipboardHasFiles);
    }

    private async Task EnablePasteWhenKnownAsync(Task<bool> clipboardHasFiles)
    {
        bool hasFiles;
        try
        {
            hasFiles = await clipboardHasFiles;
        }
        catch (Exception)
        {
            // The system clipboard could not be read; there is nothing to paste from it.
            hasFiles = false;
        }
        foreach (MenuItem entry in _pasteEntries)
            entry.IsEnabled = hasFiles;
    }

    private void BuildItem(ListViewItem item)
    {
        bool folder = item.Item.IsDirectory;
        bool single = _content.ContextTargets().Count <= 1;
        string path = item.Item.FullPath;

        if (_content.InTrash)
        {
            Command(CommandDef.RestoreTrashedItems.Id, "Put Back");
            AddSeparator();
            Command(CommandDef.DeleteItemsPermanent.Id, "Delete Permanently…");
            return;
        }

        Command(CommandDef.ContentGetItem.Id, "Open", visible: single);
        Command(CommandDef.OpenWith.Id, "Open With…", visible: single && !folder);
        Command(CommandDef.OpenInNewTab.Id, "Open in New Tab", visible: single && folder);
        Custom(_commands.CanRunCommand(CommandDef.OpenTerminal.Id) && folder && single,
            "Open Terminal Here", CommandDef.OpenTerminal.Id, () => _content.OpenTerminalIn(path));
        AddSeparator();
        Command(CommandDef.CutItems.Id, "Cut");
        Command(CommandDef.CopyItems.Id, "Copy");
        MenuItem? pasteInto = Custom(folder && single && _commands.CanRunCommand(CommandDef.PasteItems.Id),
            "Paste into Folder", CommandDef.PasteItems.Id, () => _content.PasteIntoFolder(path));
        if (pasteInto is not null)
            _pasteEntries.Add(pasteInto);
        Command(CommandDef.CopyPath.Id, "Copy Path");
        Command(CommandDef.ContentDuplicate.Id, "Duplicate");
        AddSeparator();
        Command(CommandDef.ToggleRenameItem.Id, "Rename", visible: single);
        Command(CommandDef.MoveToHere.Id, "Move to…");
        Command(CommandDef.CopyToHere.Id, "Copy to…");
        AddSeparator();
        Command(CommandDef.ExtractArchives.Id, "Extract Here");
        Command(CommandDef.CompressItems.Id, "Compress to Zip");
        Command(CommandDef.CompressItemsTarGz.Id, "Compress to tar.gz");
        AddSeparator();
        Command(CommandDef.DeleteItems.Id, $"Move to {TrashService.DisplayName}");
        Command(CommandDef.DeleteItemsPermanent.Id, "Delete Permanently…");
        AddSeparator();
        if (single && folder && _commands.CanRunCommand(CommandDef.ToggleBookmark.Id))
        {
            Command(CommandDef.ToggleBookmark.Id,
                _content.IsBookmarked(path) ? "Remove Bookmark" : "Add Bookmark");
        }
        Command(CommandDef.ShowProperties.Id, "Properties", visible: single);
        Tidy();
    }

    private void BuildBackground()
    {
        string here = _content.DirectoryListing.CurrentDir;
        if (_content.InTrash)
        {
            Command(CommandDef.RestoreAllTrashedItems.Id, "Put Everything Back");
            Command(CommandDef.EmptyTrash.Id, $"Empty the {TrashService.DisplayName}…");
            AddSeparator();
            Command(CommandDef.ContentSelectAll.Id, "Select All");
            Tidy();
            return;
        }

        Command(CommandDef.ToggleCreateFolder.Id, "New Folder");
        Command(CommandDef.ToggleCreateFile.Id, "New File");
        AddSeparator();
        if (Command(CommandDef.PasteItems.Id, "Paste") is { } paste)
            _pasteEntries.Add(paste);
        Command(CommandDef.ContentSelectAll.Id, "Select All");
        AddSeparator();
        Command(CommandDef.OpenTerminal.Id, "Open Terminal Here");
        AddSeparator();
        Command(CommandDef.ToggleShowHidden.Id, "Show Hidden Files", isChecked: _content.DirectoryListing.ShowHidden);

        MenuItem sort = Parent("Sort by");
        SortEntry(sort, CommandDef.SortByName.Id, "Name", SortKey.Name);
        SortEntry(sort, CommandDef.SortByType.Id, "Type", SortKey.Type);
        SortEntry(sort, CommandDef.SortBySize.Id, "Size", SortKey.Size);
        SortEntry(sort, CommandDef.SortByModified.Id, "Modified", SortKey.Modified);
        if (_content.IsListView)
            _menu.Items.Add(sort);

        MenuItem view = Parent("View");
        ViewEntry(view, "List", ContentViewMode.List);
        ViewEntry(view, "Icons", ContentViewMode.Icons);
        _menu.Items.Add(view);

        AddSeparator();
        if (!_content.InArchive && !_content.IsAdminView)
        {
            MenuItem props = Entry("Properties", "");
            props.Click += (_, _) => _commands.ShowPropertiesOf(here);
            _menu.Items.Add(props);
        }
        Tidy();
    }

    private void SortEntry(MenuItem parent, string commandId, string label, SortKey key)
    {
        MenuItem entry = Entry(label, "", ToggleCheck(_content.CurrentSort == key));
        entry.Click += (_, _) => _commands.RunCommand(commandId);
        parent.Items.Add(entry);
    }

    private void ViewEntry(MenuItem parent, string label, ContentViewMode mode)
    {
        MenuItem entry = Entry(label, "", ToggleCheck(_content.ViewMode == mode));
        entry.Click += (_, _) => _content.SetViewMode(mode);
        parent.Items.Add(entry);
    }

    private static bool? ToggleCheck(bool on) => on;

    private MenuItem? Command(string commandId, string label, bool visible = true, bool? isChecked = null)
    {
        if (!visible || !_commands.CanRunCommand(commandId))
            return null;
        MenuItem entry = Entry(label, _commands.ShortcutFor(commandId), isChecked);
        entry.Click += (_, _) => _commands.RunCommand(commandId);
        _menu.Items.Add(entry);
        return entry;
    }

    private MenuItem? Custom(bool visible, string label, string shortcutOf, System.Action run)
    {
        if (!visible)
            return null;
        MenuItem entry = Entry(label, _commands.ShortcutFor(shortcutOf));
        entry.Click += (_, _) => run();
        _menu.Items.Add(entry);
        return entry;
    }

    private MenuItem Parent(string label) => Entry(label, "");

    private static MenuItem Entry(string label, string shortcut, bool? isChecked = null)
    {
        Grid header = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            MinWidth = 190,
        };
        header.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        if (shortcut.Length > 0)
        {
            TextBlock hint = new()
            {
                Text = shortcut,
                FontSize = 11,
                Margin = new Thickness(24, 0, 0, 0),
                Opacity = 0.6,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetColumn(hint, 1);
            header.Children.Add(hint);
        }
        MenuItem entry = new() { Header = header };
        if (isChecked is { } on)
        {
            entry.ToggleType = MenuItemToggleType.CheckBox;
            entry.IsChecked = on;
        }
        return entry;
    }

    private void AddSeparator()
    {
        if (_menu.Items.Count > 0 && _menu.Items[^1] is not Avalonia.Controls.Separator)
            _menu.Items.Add(new Avalonia.Controls.Separator());
    }

    /// <summary>Drops separators that ended up first, last or doubled because their entries were hidden.</summary>
    private void Tidy()
    {
        while (_menu.Items.Count > 0 && _menu.Items[^1] is Avalonia.Controls.Separator)
            _menu.Items.RemoveAt(_menu.Items.Count - 1);
        while (_menu.Items.Count > 0 && _menu.Items[0] is Avalonia.Controls.Separator)
            _menu.Items.RemoveAt(0);
    }
}
