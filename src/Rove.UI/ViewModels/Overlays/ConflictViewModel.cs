using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Rove.Core.Protocol;
using Rove.UI.Models;
using Rove.UI.Services;

namespace Rove.UI.ViewModels;

/// <summary>
/// The "this name is already taken" card shown while pasting, dropping or copying/moving onto
/// existing names: Replace (Merge for folders), Skip, Keep both, with an apply-to-all toggle.
/// </summary>
public partial class ConflictViewModel : ViewModelBase
{
    private TaskCompletionSource<ConflictAnswer?>? _pending;

    public ConflictViewModel(CommandRegistry registry)
    {
        registry.Register(CommandDef.ConflictReplace, Replace);
        registry.Register(CommandDef.ConflictSkip, Skip);
        registry.Register(CommandDef.ConflictKeepBoth, KeepBoth);
        registry.Register(CommandDef.ConflictToggleAll, ToggleAll);
        registry.Register(CommandDef.ConflictCancel, Cancel);
    }

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private string _detail = string.Empty;

    [ObservableProperty]
    private string _replaceLabel = "Replace";

    [ObservableProperty]
    private bool _canApplyToAll;

    [ObservableProperty]
    private bool _applyToAll;

    /// <summary>Asks about one conflict. Resolves to null when the user cancels the whole transfer.</summary>
    public Task<ConflictAnswer?> AskAsync(TransferConflict conflict, int remaining, bool moving)
    {
        _pending?.TrySetResult(null);
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(conflict.Destination));
        string verb = moving ? "moving" : "copying";
        if (conflict.IsMerge)
        {
            Message = $"A folder named \"{name}\" already exists here.";
            Detail = $"Merge adds the contents of the folder you are {verb} into it and replaces files with the same name.";
            ReplaceLabel = "Merge";
        }
        else if (conflict.SourceIsDirectory != conflict.DestinationIsDirectory)
        {
            string existing = conflict.DestinationIsDirectory ? "folder" : "file";
            Message = $"A {existing} named \"{name}\" already exists here.";
            Detail = $"Replace deletes the existing {existing} and puts the item you are {verb} in its place.";
            ReplaceLabel = "Replace";
        }
        else
        {
            Message = $"A file named \"{name}\" already exists here.";
            Detail = $"Replace overwrites it with the file you are {verb}.";
            ReplaceLabel = "Replace";
        }
        CanApplyToAll = remaining > 1;
        ApplyToAll = false;
        _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        IsOpen = true;
        return _pending.Task;
    }

    [RelayCommand]
    public void Replace() => Answer(ConflictPolicy.Replace);

    [RelayCommand]
    public void Skip() => Answer(ConflictPolicy.Skip);

    [RelayCommand]
    public void KeepBoth() => Answer(ConflictPolicy.KeepBoth);

    public void ToggleAll()
    {
        if (CanApplyToAll)
            ApplyToAll = !ApplyToAll;
    }

    [RelayCommand]
    public void Cancel()
    {
        TaskCompletionSource<ConflictAnswer?>? pending = _pending;
        Close();
        pending?.TrySetResult(null);
    }

    private void Answer(ConflictPolicy policy)
    {
        TaskCompletionSource<ConflictAnswer?>? pending = _pending;
        bool all = CanApplyToAll && ApplyToAll;
        Close();
        pending?.TrySetResult(new ConflictAnswer(policy, all));
    }

    private void Close()
    {
        _pending = null;
        IsOpen = false;
    }
}
