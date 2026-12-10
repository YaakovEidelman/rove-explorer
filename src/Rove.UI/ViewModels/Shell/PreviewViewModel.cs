using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Rove.Core;
using Rove.Core.Protocol;
using Rove.UI.Services;
using System.Collections.ObjectModel;

namespace Rove.UI.ViewModels;

public partial class PreviewViewModel : ViewModelBase
{
    private const int TextPreviewBytes = 16 * 1024;
    private const long MaxPreviewFileBytes = 4 * 1024 * 1024;
    private const long MaxPreviewImageBytes = 64 * 1024 * 1024;

    private const int ImagePreviewWidth = 288;

    private readonly RoveCore _core;
    private readonly IImagePreviewLoader _images;
    private CancellationTokenSource? _cts;
    private FolderItem? _current;
    private bool _currentViaAdmin;

    public PreviewViewModel(CommandRegistry registry, RoveCore core, IImagePreviewLoader images)
    {
        _core = core;
        _images = images;
        registry.Register(CommandDef.TogglePreview, Toggle);
    }

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _kind = string.Empty;

    [ObservableProperty]
    private ObservableCollection<MetaRow> _rows = [];

    [ObservableProperty]
    private string _previewText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreviewBody))]
    private bool _hasTextPreview;

    [ObservableProperty]
    private IImage? _previewImage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPreviewBody))]
    private bool _hasImagePreview;

    [ObservableProperty]
    private bool _isLoading;

    public bool HasPreviewBody => HasTextPreview || HasImagePreview;

    public void Toggle()
    {
        IsOpen = !IsOpen;
        if (IsOpen && _current is not null)
            _ = LoadAsync(_current, _currentViaAdmin);
    }

    public void ShowFor(FolderItem? item, bool viaAdmin = false)
    {
        _current = item;
        _currentViaAdmin = viaAdmin;
        if (!IsOpen)
            return;
        if (item is null)
        {
            ClearDisplay();
            return;
        }
        _ = LoadAsync(item, viaAdmin);
    }

    private void ClearDisplay()
    {
        Title = string.Empty;
        Kind = string.Empty;
        Rows = [];
        ClearBody();
    }

    private void ClearBody()
    {
        PreviewText = string.Empty;
        HasTextPreview = false;
        PreviewImage = null;
        HasImagePreview = false;
    }

    private async Task LoadAsync(FolderItem item, bool viaAdmin)
    {
        _cts?.Cancel();
        CancellationTokenSource cts = new();
        _cts = cts;

        Title = item.Name;
        Kind = MetaRows.KindOf(item);
        IsLoading = true;
        ClearBody();

        try
        {
            if (viaAdmin)
            {
                Rows = [.. BuildAdminRows(item)];
                if (!item.IsDirectory)
                    await LoadAdminBodyAsync(item, cts.Token);
                return;
            }

            CommandResult<ItemMetadata?> result =
                await _core.Actions.GetMetadataAsync(new(item.FullPath), cts.Token);
            if (cts.Token.IsCancellationRequested)
                return;

            if (!result.IsOk || result.Data is null)
            {
                Rows = [new MetaRow("Error", result.Message ?? "Could not read metadata.")];
                return;
            }
            Rows = [.. MetaRows.Build(result.Data)];

            if (!item.IsDirectory)
                await LoadBodyAsync(item, cts.Token);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (ReferenceEquals(_cts, cts))
                IsLoading = false;
        }
    }

    private async Task LoadBodyAsync(FolderItem item, CancellationToken ct)
    {
        long size = item.Size ?? 0;

        if (_images.CanPreview(item.Extension))
        {
            if (size > MaxPreviewImageBytes)
                return;
            IImage? image = await _images.LoadAsync(item.FullPath, ImagePreviewWidth, ct);
            if (ct.IsCancellationRequested || image is null)
                return;
            PreviewImage = image;
            HasImagePreview = true;
            return;
        }

        if (size > MaxPreviewFileBytes)
            return;

        string? text = await TryReadTextAsync(item.FullPath, ct);
        if (ct.IsCancellationRequested || text is null)
            return;
        PreviewText = text;
        HasTextPreview = true;
    }

    private static MetaRow[] BuildAdminRows(FolderItem item)
    {
        List<MetaRow> rows = [new("Location", item.FullPath)];
        if (item.Size is { } size)
            rows.Add(new("Size", $"{ColumnDefaults.FormatSize(size)} ({size:N0} bytes)"));
        rows.Add(new("Modified", item.LastWriteTime.ToString("g")));
        rows.Add(new("Access", "administrator (read-only)"));
        return [.. rows];
    }

    private async Task LoadAdminBodyAsync(FolderItem item, CancellationToken ct)
    {
        if (_core.Admin is not { } admin)
            return;

        bool isImage = _images.CanPreview(item.Extension);
        long size = item.Size ?? 0;
        if (size > (isImage ? MaxPreviewImageBytes : MaxPreviewFileBytes))
            return;

        CommandResult<string> copy = await admin.CopyToTempAsync(
            item.FullPath, isImage ? MaxPreviewImageBytes : TextPreviewBytes, ct);
        if (!copy.IsOk || copy.Data is null)
        {
            Rows = [.. Rows, new MetaRow("Error", copy.Message ?? "Could not read the file.")];
            return;
        }

        try
        {
            if (ct.IsCancellationRequested)
                return;
            await LoadBodyAsync(FolderItem.FromPath(copy.Data), ct);
        }
        finally
        {
            admin.Discard(copy.Data);
        }
    }

    private static async Task<string?> TryReadTextAsync(string path, CancellationToken ct)
    {
        try
        {
            await using FileStream fs = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            byte[] buffer = new byte[Math.Min(TextPreviewBytes, (int)Math.Min(fs.Length, int.MaxValue))];
            int read = await fs.ReadAsync(buffer.AsMemory(), ct);
            if (read == 0)
                return "";
            if (buffer.Take(read).Any(b => b == 0))
                return null;
            return System.Text.Encoding.UTF8.GetString(buffer, 0, read);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
