using CommunityToolkit.Mvvm.ComponentModel;
using Rove.Core;
using Rove.Core.Protocol;
using Rove.Core.Services;
using Rove.UI.Services;
using System.Collections.ObjectModel;

namespace Rove.UI.ViewModels;

public partial class PropertiesViewModel : ViewModelBase
{
    private readonly RoveCore _core;
    private CancellationTokenSource? _cts;
    private ItemMetadata? _meta;

    public event Action<string>? ErrorRaised;

    public event Action? Changed;

    public PropertiesViewModel(ICommandTarget registry, RoveCore core)
    {
        _core = core;
        registry.Register(CommandDef.PropertiesMoveUp, MoveUp);
        registry.Register(CommandDef.PropertiesMoveDown, MoveDown);
        registry.Register(CommandDef.PropertiesNext, () => Change(1));
        registry.Register(CommandDef.PropertiesPrevious, () => Change(-1));
        registry.Register(CommandDef.PropertiesClose, Close);
    }

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _kind = string.Empty;

    [ObservableProperty]
    private ObservableCollection<MetaRow> _infoRows = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAccessRows))]
    private ObservableCollection<PermissionRow> _accessRows = [];

    [ObservableProperty]
    private int _selectedIndex = -1;

    public bool HasAccessRows => AccessRows.Count > 0;

    public void Open(FolderItem item)
    {
        Title = item.Name;
        Kind = MetaRows.KindOf(item);
        _meta = null;
        InfoRows = [];
        AccessRows = [];
        SelectedIndex = -1;
        IsOpen = true;
        _ = LoadAsync(item.FullPath);
    }

    public void Close()
    {
        _cts?.Cancel();
        IsOpen = false;
        IsLoading = false;
    }

    private async Task LoadAsync(string path)
    {
        _cts?.Cancel();
        CancellationTokenSource cts = new();
        _cts = cts;
        IsLoading = true;
        try
        {
            CommandResult<ItemMetadata?> result = await _core.Actions.GetMetadataAsync(new(path), cts.Token);
            if (cts.Token.IsCancellationRequested)
                return;
            if (!result.IsOk || result.Data is null)
            {
                InfoRows = [new MetaRow("Error", result.Message ?? "Could not read the properties.")];
                return;
            }
            Show(result.Data);
            SelectedIndex = AccessRows.Count > 0 ? 0 : -1;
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

    private void Show(ItemMetadata meta)
    {
        _meta = meta;
        InfoRows = [.. MetaRows.Build(meta)];
        AccessRows = [.. BuildAccessRows(meta)];
    }

    private static IEnumerable<PermissionRow> BuildAccessRows(ItemMetadata m)
    {
        if (m.UnixMode is { } mode)
        {
            yield return new(PermissionRowKind.Owner, "Owner access", UnixAccess.Describe(mode, AccessClass.Owner, m.IsDirectory));
            yield return new(PermissionRowKind.Group, "Group access", UnixAccess.Describe(mode, AccessClass.Group, m.IsDirectory));
            yield return new(PermissionRowKind.Others, "Others access", UnixAccess.Describe(mode, AccessClass.Others, m.IsDirectory));
            if (!m.IsDirectory)
            {
                bool executable = UnixAccess.IsExecutable(mode);
                yield return new(PermissionRowKind.Executable, "Allow running as a program",
                    executable ? "On" : "Off", isToggle: true, isOn: executable);
            }
        }
        else if (!m.IsDirectory)
        {
            yield return new(PermissionRowKind.ReadOnly, "Read-only", m.IsReadOnly ? "On" : "Off",
                isToggle: true, isOn: m.IsReadOnly);
        }
    }

    public void MoveUp()
    {
        if (AccessRows.Count == 0)
            return;
        SelectedIndex = SelectedIndex <= 0 ? AccessRows.Count - 1 : SelectedIndex - 1;
    }

    public void MoveDown()
    {
        if (AccessRows.Count == 0)
            return;
        SelectedIndex = SelectedIndex >= AccessRows.Count - 1 ? 0 : SelectedIndex + 1;
    }

    private void Change(int direction)
    {
        if (_meta is not { } meta || SelectedIndex < 0 || SelectedIndex >= AccessRows.Count)
            return;

        PermissionRowKind kind = AccessRows[SelectedIndex].Kind;
        if (kind == PermissionRowKind.ReadOnly)
        {
            bool readOnly = !meta.IsReadOnly;
            FileAttributes attributes = readOnly
                ? meta.Attributes | FileAttributes.ReadOnly
                : meta.Attributes & ~FileAttributes.ReadOnly;
            Apply(_core.Actions.SetReadOnly(new(meta.FullPath, readOnly)),
                meta with { IsReadOnly = readOnly, Attributes = attributes });
            return;
        }

        if (meta.UnixMode is not { } mode)
            return;
        UnixFileMode next = kind switch
        {
            PermissionRowKind.Owner => UnixAccess.Step(mode, AccessClass.Owner, meta.IsDirectory, direction),
            PermissionRowKind.Group => UnixAccess.Step(mode, AccessClass.Group, meta.IsDirectory, direction),
            PermissionRowKind.Others => UnixAccess.Step(mode, AccessClass.Others, meta.IsDirectory, direction),
            _ => UnixAccess.WithExecutable(mode, !UnixAccess.IsExecutable(mode)),
        };
        Apply(_core.Actions.SetUnixMode(new(meta.FullPath, next)), meta with { UnixMode = next });
    }

    private void Apply(CommandResult<string?> result, ItemMetadata updated)
    {
        if (!result.IsOk)
        {
            ErrorRaised?.Invoke(result.Message ?? "Could not change the permissions.");
            return;
        }
        int selected = SelectedIndex;
        Show(updated);
        SelectedIndex = selected;
        Changed?.Invoke();
    }
}
