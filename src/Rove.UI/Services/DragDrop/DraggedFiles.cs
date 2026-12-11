using Avalonia.Input;
using Avalonia.Platform.Storage;

namespace Rove.UI.Services;

/// <summary>Reads the local file paths out of whatever another app (or Rove) is dragging.</summary>
public static class DraggedFiles
{
    public static string[] Read(IDataTransfer data)
    {
        List<string> paths = [];
        try
        {
            if (data.TryGetFiles() is { } files)
            {
                foreach (IStorageItem item in files)
                {
                    if (item.TryGetLocalPath() is { Length: > 0 } local)
                        paths.Add(local);
                }
            }
            if (paths.Count == 0 && data.TryGetText() is { Length: > 0 } text)
                paths.AddRange(FromText(text));
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or NotSupportedException)
        {
        }
        return [.. paths.Distinct(StringComparer.Ordinal)];
    }

    /// <summary>Paths from <c>text/uri-list</c> style text: file:// URIs, one per line (# lines are comments).</summary>
    public static IEnumerable<string> FromText(string text)
    {
        foreach (string raw in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string line = raw.TrimEnd('\r');
            if (line.StartsWith('#'))
                continue;
            if (line.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
                && Uri.TryCreate(line, UriKind.Absolute, out Uri? uri) && uri.IsFile)
                yield return uri.LocalPath;
            else if (line.StartsWith('/') && File.Exists(line) || line.StartsWith('/') && Directory.Exists(line))
                yield return line;
        }
    }

    /// <summary>What Rove puts on the drag when you pull items out of its list.</summary>
    public static async Task<DataTransfer> BuildAsync(IReadOnlyList<string> paths, IStorageProvider? storage)
    {
        DataTransfer transfer = new();
        if (storage is not null)
        {
            foreach (string path in paths)
            {
                IStorageItem? item = Directory.Exists(path)
                    ? await storage.TryGetFolderFromPathAsync(path)
                    : await storage.TryGetFileFromPathAsync(path);
                if (item is not null)
                    transfer.Add(DataTransferItem.CreateFile(item));
            }
        }
        return transfer;
    }
}
