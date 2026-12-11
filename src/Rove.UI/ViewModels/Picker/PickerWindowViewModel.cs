using Avalonia;
using Avalonia.Input;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using Rove.UI.Services;
using System.ComponentModel;

namespace Rove.UI.ViewModels;

public sealed partial class PickerWindowViewModel : ViewModelBase, IWindowCommands
{
    public const int CancelExitCode = 1;

    private readonly CommandRegistry _registry;
    private readonly FileClipboard _clipboard;
    private readonly bool _directoryMode;
    private readonly bool _multiple;
    private readonly string _outputFile;
    private readonly PickerFilter[] _filters;
    private readonly Action<int> _exit;
    private readonly string? _suggestedName;
    private readonly string[] _saveFileNames;
    private int _filterIndex;

    public ContentViewModel ContentPage { get; }
    public ConfirmViewModel Confirm { get; }
    public ConflictViewModel Conflict { get; }
    public FileOperationViewModel FileOperation { get; }

    [ObservableProperty]
    private string _statusError = string.Empty;

    [ObservableProperty]
    private string _statusInfo = string.Empty;

    /// <summary>The file name being saved, in save mode (an app's Save dialog).</summary>
    [ObservableProperty]
    private string _saveName = string.Empty;

    /// <summary>Whether keys go to the file-name box rather than the file list.</summary>
    [ObservableProperty]
    private bool _inSaveName;

    public bool IsSaveMode => _suggestedName is not null;

    partial void OnInSaveNameChanged(bool value) => RefreshStatusBar();

    public string StatusLine =>
        StatusError.Length > 0 ? StatusError
        : StatusInfo.Length > 0 ? StatusInfo
        : ModeHint;

    public bool IsErrorShown => StatusError.Length > 0;

    partial void OnStatusErrorChanged(string value) => RefreshStatusBar();

    partial void OnStatusInfoChanged(string value) => RefreshStatusBar();

    public PickerWindowViewModel(
        CommandRegistry registry,
        ContentViewModel content,
        ConfirmViewModel confirm,
        FileClipboard clipboard,
        FileOperationViewModel fileOperation,
        bool directoryMode,
        bool multiple,
        string outputFile,
        PickerFilter[]? filters = null,
        int filterIndex = 0,
        Action<int>? exit = null,
        string? saveName = null,
        string[]? saveFileNames = null)
    {
        _registry = registry;
        _clipboard = clipboard;
        _directoryMode = directoryMode;
        _multiple = multiple;
        _outputFile = outputFile;
        _filters = filters is { Length: > 0 } ? filters : [];
        _exit = exit ?? Environment.Exit;
        _filterIndex = _filters.Length > 0 ? Math.Clamp(filterIndex, 0, _filters.Length - 1) : 0;
        _suggestedName = directoryMode ? null : saveName;
        _saveFileNames = directoryMode ? saveFileNames ?? [] : [];
        _saveName = _suggestedName ?? string.Empty;
        _inSaveName = IsSaveMode;
        ContentPage = content;
        Confirm = confirm;
        Conflict = new(registry);
        ContentPage.ConflictResolver = Conflict.AskAsync;
        FileOperation = fileOperation;

        _registry.Register(CommandDef.CloseApp, Cancel);
        _registry.Register(CommandDef.ToggleTheme, ToggleTheme);
        _registry.Register(CommandDef.ContentGetItem, ConfirmOrNavigate);
        _registry.Register(CommandDef.EscapeBrowse, Cancel);
        if (_directoryMode)
            _registry.Register(CommandDef.PickerSelectFolder, ConfirmFolder);
        if (_filters.Length > 1)
            _registry.Register(CommandDef.PickerCycleFilter, CycleFilter);
        if (IsSaveMode)
        {
            _registry.Register(CommandDef.PickerSave, Save);
            _registry.Register(CommandDef.PickerEditName, () => InSaveName = true);
            _registry.Register(CommandDef.PickerBrowseFiles, () => InSaveName = false);
        }

        ContentPage.ErrorRaised += message => StatusError = message;
        ContentPage.InfoRaised += message => StatusInfo = message;
        ContentPage.ConfirmRequested += Confirm.Request;

        FileOperation.InfoRaised += message => StatusInfo = message;
        FileOperation.PropertyChanged += OnSurfaceChanged;
        Confirm.PropertyChanged += OnSurfaceChanged;
        Conflict.PropertyChanged += OnSurfaceChanged;
        ContentPage.PropertyChanged += OnSurfaceChanged;
        ContentPage.DirectoryListing.PropertyChanged += OnSurfaceChanged;
        _clipboard.Changed += RefreshStatusBar;
    }

    public bool RunCommand(string commandId)
    {
        StatusError = string.Empty;
        StatusInfo = string.Empty;
        try
        {
            bool ran = _registry.Run(commandId);
            RefreshStatusBar();
            return ran;
        }
        catch (Exception ex)
        {
            StatusError = ex.Message;
            return true;
        }
    }

    public bool DropsAreFileOperations => false;

    /// <summary>Files dropped on an open dialog choose them (files only; a Save or folder dialog ignores drops).</summary>
    public void ReceiveDrop(string[] paths)
    {
        if (_directoryMode || IsSaveMode || paths.Length == 0)
            return;
        string[] files = [.. paths.Where(File.Exists)];
        if (files.Length == 0)
            return;
        WriteResultAndExit(_multiple ? files : [files[0]]);
    }

    public bool ShowPropertiesOf(string path) => false;

    public bool CanRunCommand(string commandId) => _registry.CanRun(commandId);

    public string ShortcutFor(string commandId) => _registry.HintFor(commandId);

    private void OnSurfaceChanged(object? sender, PropertyChangedEventArgs e) => RefreshStatusBar();

    public bool HandleKey(Key key, KeyModifiers keyModifiers)
    {
        KeyStroke stroke = new(key, keyModifiers);
        Mode mode = GetCurrentMode();
        StatusError = string.Empty;
        StatusInfo = string.Empty;
        try
        {
            bool handled = _registry.TryExecute(mode, stroke);
            RefreshStatusBar();
            return handled;
        }
        catch (Exception ex)
        {
            StatusError = ex.Message;
            return true;
        }
    }

    public Mode GetCurrentMode()
    {
        if (Conflict.IsOpen)
            return Mode.Conflict;
        if (Confirm.IsOpen)
            return Mode.Confirm;
        if (InSaveName)
            return Mode.PickerSaveName;
        if (ContentPage.DirectoryListing.InLocalSearch)
            return Mode.LocalSearch;
        if (ContentPage.Completions.IsOpen)
            return Mode.PathCompletion;
        if (ContentPage.InEditPath)
            return Mode.EditPath;
        if (ContentPage.HighlightedItem is { IsRenaming: true })
            return Mode.RenameItem;
        if (ContentPage.InCreateItem)
            return Mode.CreateItem;
        if (ContentPage.InResizeColumns)
            return Mode.ResizeColumns;
        return Mode.Browse;
    }

    public string ModeHint => GetCurrentMode() switch
    {
        Mode.PickerSaveName => "type a name · Enter save · Tab or Esc to the file list"
            + (_filters.Length > 1 ? " · Ctrl+F switch type" : ""),
        Mode.Browse when IsSaveMode =>
            "j/k move · Enter open folder or use a file's name · Tab edit name · Ctrl+S save · Esc cancel",
        Mode.Browse => _directoryMode
            ? (_multiple
                ? "j/k move · Enter open folder · v mark folders · Ctrl+O choose marked (or highlighted) · Esc cancel"
                : "j/k move · Enter open folder · Ctrl+O choose highlighted folder · Esc cancel")
            : "j/k move · Enter choose · v mark multiple · Esc cancel" + (_filters.Length > 1
                ? " · Ctrl+F switch filter"
                : ""),
        Mode.LocalSearch => "type to filter · Enter keeps filter, back to browsing · Esc clears",
        Mode.EditPath => "type a path · Tab complete · Enter go · Esc cancel",
        Mode.PathCompletion => "Ctrl+N/Ctrl+P move · Tab go deeper · Enter go · Esc close list",
        Mode.RenameItem => "Enter apply · Esc cancel",
        Mode.CreateItem => "Enter create · Esc cancel",
        Mode.Conflict => "r replace/merge · s skip · k keep both · a apply to all · Esc cancel",
        Mode.Confirm => "y/Enter confirm · n/Esc cancel",
        Mode.ResizeColumns => "h/l narrower/wider · Shift for bigger steps · Tab next column · s sort · 0 reset · Esc done",
        _ => "",
    };

    public string ItemSummary
    {
        get
        {
            int total = ContentPage.DirectoryListing.Items.Count;
            int marked = ContentPage.DirectoryListing.Items.Count(i => i.IsMarked);
            string summary = $"{total} item{(total == 1 ? "" : "s")}";
            if (marked > 0)
                summary += $" · {marked} marked";
            if (ContentPage.DirectoryListing.ShowHidden)
                summary += " · hidden shown";
            if (ContentPage.IsAdminView)
                summary += " · administrator (read-only)";
            if (_filters.Length > 0)
                summary += $" · filter: {_filters[_filterIndex].Name}";
            return summary;
        }
    }

    public string ClipboardSummary
    {
        get
        {
            if (!_clipboard.HasItems)
                return "";
            string verb = _clipboard.Op == ClipboardOp.Copy ? "copied" : "cut";
            return $"{_clipboard.Paths.Count} {verb}";
        }
    }

    private void RefreshStatusBar()
    {
        OnPropertyChanged(nameof(ModeHint));
        OnPropertyChanged(nameof(StatusLine));
        OnPropertyChanged(nameof(IsErrorShown));
        OnPropertyChanged(nameof(ItemSummary));
        OnPropertyChanged(nameof(ClipboardSummary));
    }

    private void ConfirmOrNavigate()
    {
        if (ContentPage.HighlightedItem is { Item.IsDirectory: true })
        {
            ContentPage.GetItem();
            return;
        }
        if (IsSaveMode)
        {
            if (ContentPage.HighlightedItem is { } file)
            {
                SaveName = file.Item.Name;
                Save();
            }
            return;
        }
        if (!_directoryMode)
            ConfirmSelection();
    }

    private void ConfirmFolder()
    {
        string[] marked = _multiple ? MarkedDirectories() : [];
        string[] chosen = marked.Length > 0 ? marked : [HighlightedFolderOrCurrent()];

        string[] existing = [.. _saveFileNames.Where(name => File.Exists(Path.Combine(chosen[0], name)))];
        if (existing.Length == 0)
        {
            WriteResultAndExit(chosen);
            return;
        }
        string what = existing.Length == 1 ? $"“{existing[0]}” already exists" : $"{existing.Length} of these files already exist";
        Confirm.Request($"{what} in {chosen[0]}. Replace {(existing.Length == 1 ? "it" : "them")}?",
            () => WriteResultAndExit(chosen));
    }

    /// <summary>
    /// Saves under the typed name in the folder being shown. A name may also be a path, relative
    /// or absolute (~ for home); one that names a folder opens that folder instead. An existing
    /// file is only replaced after asking.
    /// </summary>
    private void Save()
    {
        string typed = SaveName.Trim();
        if (typed.Length == 0)
        {
            StatusError = "Type a name for the file first.";
            InSaveName = true;
            return;
        }

        string target;
        try
        {
            target = Path.GetFullPath(ExpandHome(typed), ContentPage.DirectoryListing.CurrentDir);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            StatusError = $"“{typed}” isn't a usable file name.";
            InSaveName = true;
            return;
        }

        if (Directory.Exists(target))
        {
            SaveName = _suggestedName ?? string.Empty;
            _ = ContentPage.SetCurrentDirectoryAsync(target);
            return;
        }

        string? folder = Path.GetDirectoryName(target);
        if (typed.EndsWith('/') || folder is null || !Directory.Exists(folder))
        {
            StatusError = $"There's no folder {folder ?? typed} to save into.";
            InSaveName = true;
            return;
        }

        if (File.Exists(target))
        {
            Confirm.Request($"“{Path.GetFileName(target)}” already exists in {folder}. Replace it?",
                () => WriteResultAndExit([target]));
            return;
        }
        WriteResultAndExit([target]);
    }

    private static string ExpandHome(string path)
    {
        if (path != "~" && !path.StartsWith("~/", StringComparison.Ordinal))
            return path;
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return path.Length == 1 ? home : Path.Combine(home, path[2..]);
    }

    private string[] MarkedDirectories() =>
    [
        .. ContentPage.DirectoryListing.Items
            .Where(i => i.IsMarked && i.Item.IsDirectory)
            .Select(i => i.Item.FullPath),
    ];

    private string HighlightedFolderOrCurrent() =>
        ContentPage.HighlightedItem is { Item.IsDirectory: true } highlighted
            ? highlighted.Item.FullPath
            : ContentPage.DirectoryListing.CurrentDir;

    private void ConfirmSelection()
    {
        string[] chosen = _multiple ? MarkedOrHighlighted() : Highlighted();
        if (chosen.Length > 0)
            WriteResultAndExit(chosen);
    }

    private string[] MarkedOrHighlighted()
    {
        string[] marked =
        [
            .. ContentPage.DirectoryListing.Items
                .Where(i => i.IsMarked)
                .Select(i => i.Item.FullPath),
        ];
        return marked.Length > 0 ? marked : Highlighted();
    }

    private string[] Highlighted() =>
        ContentPage.HighlightedItem is { } highlighted ? [highlighted.Item.FullPath] : [];

    public const string FilterLinePrefix = "#filter ";

    private void WriteResultAndExit(string[] paths)
    {
        File.WriteAllLines(_outputFile,
            _filters.Length > 0 ? [.. paths, $"{FilterLinePrefix}{_filterIndex}"] : paths);
        _exit(0);
    }

    private void CycleFilter()
    {
        _filterIndex = (_filterIndex + 1) % _filters.Length;
        ContentPage.DirectoryListing.SetSelectionFilter(_filters[_filterIndex].Patterns);
        RefreshStatusBar();
    }

    public void Cancel() => _exit(CancelExitCode);

    private static void ToggleTheme()
    {
        if (Application.Current is not { } app)
            return;
        app.RequestedThemeVariant =
            app.ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
    }
}
