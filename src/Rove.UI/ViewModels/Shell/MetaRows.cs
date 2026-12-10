using Rove.Core.Protocol;
using Rove.Core.Services;
using Rove.UI.Services;

namespace Rove.UI.ViewModels;

public static class MetaRows
{
    public static MetaRow[] Build(ItemMetadata m)
    {
        List<MetaRow> rows = [new("Location", m.FullPath)];

        if (m.IsDirectory)
        {
            string suffix = m.Truncated ? "+" : "";
            rows.Add(new("Contains", $"{m.FileCount}{suffix} files, {m.DirectoryCount}{suffix} folders"));
            if (m.TotalSizeBytes is { } total)
                rows.Add(new("Size", $"{ColumnDefaults.FormatSize(total)}{suffix}"));
        }
        else if (m.SizeBytes is { } size)
        {
            rows.Add(new("Size", $"{ColumnDefaults.FormatSize(size)} ({size:N0} bytes)"));
        }

        rows.Add(new("Modified", m.ModifiedUtc.ToLocalTime().ToString("g")));
        rows.Add(new("Created", m.CreatedUtc.ToLocalTime().ToString("g")));
        rows.Add(new("Accessed", m.AccessedUtc.ToLocalTime().ToString("g")));

        if (m.Owner is not null)
            rows.Add(new("Owner", m.Owner));
        if (m.Group is not null)
            rows.Add(new("Group", m.Group));
        if (m.UnixMode is { } mode)
            rows.Add(new("Permissions", UnixAccess.Format(mode)));

        List<string> attrs = [];
        if (m.IsReadOnly) attrs.Add("Read-only");
        if (m.IsHidden) attrs.Add("Hidden");
        if (m.IsSystem) attrs.Add("System");
        if (m.IsReparsePoint) attrs.Add("Link");
        if (attrs.Count > 0)
            rows.Add(new("Attributes", string.Join(", ", attrs)));
        if (m.LinkTarget is not null)
            rows.Add(new("Target", m.LinkTarget));

        return [.. rows];
    }

    public static string KindOf(FolderItem item) =>
        item.IsDirectory
            ? "Folder"
            : string.IsNullOrEmpty(item.Extension) ? "File" : $"{item.Extension.TrimStart('.').ToUpperInvariant()} file";
}
