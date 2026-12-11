using Avalonia.Input;
using Rove.Core.Protocol;

namespace Rove.UI.ViewModels;

/// <summary>What a mouse does to the file list: click, Ctrl/Shift click, empty space, rubber band.</summary>
public partial class ContentViewModel
{
    /// <summary>Raised after a mouse action changed the marks, which no command run reports.</summary>
    public event Action? MarksChanged;

    /// <summary>
    /// A left click on <paramref name="item"/>. Plain: select it alone. Ctrl: toggle it in the marked
    /// set. Shift: select the range from the anchor (Ctrl+Shift adds that range to the marks).
    /// </summary>
    public void ClickItem(ListViewItem item, KeyModifiers modifiers)
    {
        ListSelection selection = DirectoryListing.ListSelection;
        int index = IndexOfItem(item);
        if (index < 0)
            return;
        bool ctrl = modifiers.HasFlag(KeyModifiers.Control);
        bool shift = modifiers.HasFlag(KeyModifiers.Shift);

        if (shift)
        {
            int anchor = selection.RangeAnchor >= 0 ? selection.RangeAnchor : Math.Max(0, selection.Position);
            if (!ctrl)
                ClearMarks();
            MarkRange(anchor, index);
            selection.Extend(index);
        }
        else if (ctrl)
        {
            ListViewItem? cursor = HighlightedItem;
            if (cursor is not null && !ReferenceEquals(cursor, item) && !DirectoryListing.Items.Any(i => i.IsMarked))
                cursor.IsMarked = true;
            item.IsMarked = !item.IsMarked;
            selection.Select(index);
        }
        else
        {
            ClearMarks();
            selection.Select(index);
        }
        MarksChanged?.Invoke();
    }

    /// <summary>A right click: act on the whole marked set if the item is in it, else select just the item.</summary>
    public void PrepareContextItem(ListViewItem item)
    {
        if (!item.IsMarked)
            ClearMarks();
        DirectoryListing.ListSelection.Select(IndexOfItem(item));
        MarksChanged?.Invoke();
    }

    /// <summary>A click on empty space: forget the marks and the selection.</summary>
    public void ClickEmptySpace()
    {
        ClearMarks();
        DirectoryListing.ListSelection.Clear();
        MarksChanged?.Invoke();
    }

    /// <summary>The result of a rubber band: exactly these items are marked (plus the old marks if additive).</summary>
    public void SelectByRectangle(IReadOnlyCollection<ListViewItem> hit, bool additive)
    {
        if (!additive)
            ClearMarks();
        foreach (ListViewItem item in hit)
            item.IsMarked = true;
        if (hit.Count > 0)
        {
            ListViewItem last = hit.Last();
            DirectoryListing.ListSelection.Select(IndexOfItem(last));
        }
        MarksChanged?.Invoke();
    }

    private void MarkRange(int from, int to)
    {
        int low = Math.Min(from, to);
        int high = Math.Max(from, to);
        for (int i = low; i <= high && i < DirectoryListing.Items.Count; i++)
            DirectoryListing.Items[i].IsMarked = true;
    }

    private int IndexOfItem(ListViewItem item)
    {
        for (int i = 0; i < DirectoryListing.Items.Count; i++)
        {
            if (ReferenceEquals(DirectoryListing.Items[i], item))
                return i;
        }
        return -1;
    }

    /// <summary>The paths a drag started on <paramref name="item"/> should carry (the marked set if it is in it).</summary>
    public string[] DragPaths(ListViewItem item)
    {
        if (item.IsMarked)
            return [.. DirectoryListing.Items.Where(i => i.IsMarked).Select(i => i.Item.FullPath)];
        return [item.Item.FullPath];
    }
}
