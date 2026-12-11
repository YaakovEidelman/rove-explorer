using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Rove.Core.Services;
using Rove.UI.Services;
using System.ComponentModel;

namespace Rove.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase, IWindowCommands
{
    private readonly CommandRegistry _registry;
    private readonly FileClipboard _clipboard;
    private readonly UpdateService? _updates;

    public TabsViewModel Tabs { get; }

    public ContentViewModel ContentPage => Tabs.Active;

    public PaletteViewModel Palette { get; }
    public GlobalSearchViewModel GlobalSearch { get; }
    public BookmarksViewModel Bookmarks { get; }
    public ConfirmViewModel Confirm { get; }
    public ConflictViewModel Conflict { get; }
    public PromptViewModel Prompt { get; }
    public MountsViewModel? Mounts { get; }
    public PreviewViewModel Preview { get; }
    public FileOperationViewModel FileOperation { get; }
    public SettingsViewModel Settings { get; }
    public ServersViewModel Servers { get; }
    public PropertiesViewModel Properties { get; }

    [ObservableProperty]
    private string _statusError = string.Empty;

    [ObservableProperty]
    private string _statusInfo = string.Empty;

    public string StatusLine =>
        StatusError.Length > 0 ? StatusError
        : StatusInfo.Length > 0 ? StatusInfo
        : ModeHint;

    public bool IsErrorShown => StatusError.Length > 0;

    public bool IsQuickAccessOpen =>
        Palette.IsPaletteOpen || GlobalSearch.IsOpen || Bookmarks.IsOpen || Servers.IsOpen || Settings.IsOpen;

    public string QuickAccessTitle =>
        Palette.IsPaletteOpen ? "COMMANDS"
        : GlobalSearch.IsOpen ? "SEARCH"
        : Bookmarks.IsOpen ? "BOOKMARKS"
        : Servers.IsOpen ? "SERVERS"
        : Settings.IsOpen ? "SETTINGS"
        : "";

    partial void OnStatusErrorChanged(string value) => RefreshStatusBar();

    partial void OnStatusInfoChanged(string value) => RefreshStatusBar();

    public MainWindowViewModel(
        CommandRegistry registry,
        TabsViewModel tabs,
        PaletteViewModel palette,
        GlobalSearchViewModel globalSearch,
        BookmarksViewModel bookmarks,
        ConfirmViewModel confirm,
        PreviewViewModel preview,
        FileClipboard clipboard,
        FileOperationViewModel fileOperation,
        SettingsViewModel settings,
        ServersViewModel servers,
        PropertiesViewModel properties,
        string? startupWarning = null,
        UpdateService? updates = null,
        IMountService? mountService = null,
        IToolInstaller? toolInstaller = null
    )
    {
        _registry = registry;
        _clipboard = clipboard;
        _updates = updates;
        Tabs = tabs;
        Palette = palette;
        GlobalSearch = globalSearch;
        Bookmarks = bookmarks;
        Confirm = confirm;
        Preview = preview;
        FileOperation = fileOperation;
        Settings = settings;
        Servers = servers;
        Properties = properties;
        Prompt = new(registry);
        Conflict = new(registry);
        Tabs.ConflictResolver = Conflict.AskAsync;
        OverlayMountPrompter prompter = new(Prompt, Confirm);
        if (mountService is not null)
        {
            Mounts = new(registry, mountService, prompter,
                path => ContentPage.SetCurrentDirectoryAsync(path), () => ContentPage.DirectoryListing.CurrentDir,
                new DriveNumbers(RovePaths.DriveNumbersFile), tabs.Places, toolInstaller);
            Servers.Attach(Mounts, prompter);
        }

        _registry.Register(CommandDef.CloseApp, CloseApp);
        _registry.Register(CommandDef.ToggleTheme, ToggleTheme);
        _registry.Register(CommandDef.ToggleMaximize, ToggleMaximize);
        _registry.Register(CommandDef.MinimizeWindow, MinimizeWindow);
        _registry.Register(CommandDef.CheckForUpdates, CheckForUpdates);
        _registry.Register(CommandDef.QuickAccessNextTab, CycleQuickAccessTab);
        _registry.Register(CommandDef.QuickAccessPreviousTab, CycleQuickAccessTabBackward);
        _registry.Register(CommandDef.ShowProperties, ShowProperties,
            canRun: () => ContentPage.HighlightedItem is not null && !ContentPage.InArchive && !ContentPage.IsAdminView);

        Tabs.ErrorRaised += message => StatusError = message;
        Tabs.InfoRaised += message => StatusInfo = message;
        Tabs.ConfirmRequested += Confirm.Request;
        Tabs.DrivePickerRequested +=
            () => Palette.OpenScoped(MountsViewModel.DrivePicker);
        Tabs.AppPickerRequested += loading => _ = ShowAppPickerAsync(loading);
        Tabs.ConnectRequested += Connect;
        Tabs.SurfaceChanged += RefreshStatusBar;
        Tabs.SelectionChanged += () => Preview.ShowFor(ContentPage.HighlightedItem?.Item, ContentPage.IsAdminView);
        Tabs.ActiveChanged += OnActiveTabChanged;
        Tabs.Emptied += CloseApp;

        GlobalSearch.ErrorRaised += message => StatusError = message;
        GlobalSearch.NavigateRequested += (dir, highlight) =>
            _ = ContentPage.SetCurrentDirectoryAsync(dir, highlight);
        Bookmarks.GoRequested += path => ContentPage.GoToBookmark(path);
        Bookmarks.InfoRaised += message => StatusInfo = message;
        Settings.InfoRaised += message => StatusInfo = message;
        Servers.InfoRaised += message => StatusInfo = message;
        Servers.ErrorRaised += message => StatusError = message;
        Properties.ErrorRaised += message => StatusError = message;
        Properties.Changed += () => Preview.ShowFor(ContentPage.HighlightedItem?.Item, ContentPage.IsAdminView);

        FileOperation.InfoRaised += message => StatusInfo = message;
        FileOperation.PropertyChanged += OnSurfaceChanged;

        if (_updates is not null)
        {
            _updates.InfoRaised += message => Dispatcher.UIThread.Post(() => StatusInfo = message);
            _updates.ErrorRaised += message => Dispatcher.UIThread.Post(() => StatusError = message);
        }

        if (startupWarning is { Length: > 0 })
            StatusError = startupWarning;

        _clipboard.Changed += RefreshStatusBar;

        Palette.PropertyChanged += OnSurfaceChanged;
        Palette.Executing += () => _handingOff = true;
        Palette.Executed += EndHandoff;
        GlobalSearch.PropertyChanged += OnSurfaceChanged;
        Bookmarks.PropertyChanged += OnSurfaceChanged;
        Servers.PropertyChanged += OnSurfaceChanged;
        Confirm.PropertyChanged += OnSurfaceChanged;
        Conflict.PropertyChanged += OnSurfaceChanged;
        Prompt.PropertyChanged += OnSurfaceChanged;
        Properties.PropertyChanged += OnSurfaceChanged;

        if (Mounts is not null)
        {
            Mounts.ErrorRaised += message => StatusError = message;
            Mounts.InfoRaised += message => StatusInfo = message;
            Mounts.PickRequested += Palette.OpenScoped;
            Mounts.Start();
        }
        Settings.PropertyChanged += OnSurfaceChanged;
    }

    private void Connect(string address)
    {
        if (Mounts is null)
        {
            StatusError = "Connecting to servers needs gio (part of GLib), which isn't available here.";
            return;
        }
        _ = Mounts.ConnectAsync(address);
    }

    private void ShowProperties()
    {
        if (ContentPage.HighlightedItem is not { } highlighted)
            return;
        if (ContentPage.InArchive || ContentPage.IsAdminView)
        {
            StatusInfo = "Properties don't work inside an archive or in administrator view yet.";
            return;
        }
        Properties.Open(highlighted.Item);
    }

    private void OnActiveTabChanged()
    {
        OnPropertyChanged(nameof(ContentPage));
        Preview.ShowFor(ContentPage.HighlightedItem?.Item, ContentPage.IsAdminView);
    }

    private bool _lastQuickAccessOpen;

    private bool _handingOff;

    private void EndHandoff()
    {
        _handingOff = false;
        RefreshSurfaces();
    }

    private async Task ShowAppPickerAsync(Task loading)
    {
        Palette.OpenScoped(new PaletteScope(CommandDef.OpenWithIdPrefix, "open with…"));
        await loading;
        Palette.Refresh();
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

    public bool DropsAreFileOperations => true;

    public void ReceiveDrop(string[] paths)
    {
    }

    public bool ShowPropertiesOf(string path)
    {
        if (ContentPage.InArchive || ContentPage.IsAdminView)
            return false;
        Properties.Open(Rove.Core.Protocol.FolderItem.FromPath(path));
        return true;
    }

    public bool CanRunCommand(string commandId) => _registry.CanRun(commandId);

    public string ShortcutFor(string commandId) => _registry.HintFor(commandId);

    private void OnSurfaceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_handingOff)
            RefreshSurfaces();
    }

    private void RefreshSurfaces()
    {
        RefreshStatusBar();
        bool nowOpen = IsQuickAccessOpen;
        if (nowOpen != _lastQuickAccessOpen)
        {
            _lastQuickAccessOpen = nowOpen;
            OnPropertyChanged(nameof(IsQuickAccessOpen));
        }
        OnPropertyChanged(nameof(QuickAccessTitle));
    }
}
