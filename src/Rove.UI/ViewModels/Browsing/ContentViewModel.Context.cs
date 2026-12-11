using CommunityToolkit.Mvvm.ComponentModel;
using Rove.Core.Services;
using Rove.UI.Models;

namespace Rove.UI.ViewModels;

/// <summary>What the right-click menu needs to know that the keys never had to ask.</summary>
public partial class ContentViewModel
{
    /// <summary>A drag is hovering over this folder's own list (dropping here puts items in it).</summary>
    [ObservableProperty]
    private bool _isDropIntoFolder;

    public bool IsBookmarked(string path) => _bookmarks.Contains(path);

    public SortKey CurrentSort => DirectoryListing.SortBy;

    public void SetViewMode(ContentViewMode mode)
    {
        if (mode == ContentViewMode.Icons && IsListView)
            ViewMode = ContentViewMode.Icons;
        else if (mode == ContentViewMode.List)
            ViewMode = ContentViewMode.List;
    }

    /// <summary>Whether Paste has anything to paste: Rove's own clipboard, or files another app copied.</summary>
    public async Task<bool> ClipboardHasFilesAsync()
    {
        if (_clipboard.HasItems)
            return true;
        return await _systemClipboard.TryGetFilesAsync() is not null;
    }

    public IReadOnlyList<ListViewItem> ContextTargets() => Targets();
}
