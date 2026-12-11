using Avalonia.Input;
using Rove.Core.Protocol;
using Rove.Core.Services;
using Rove.UI.Models;
using Rove.UI.Services;

namespace Rove.UI.ViewModels;

public partial class ContentViewModel
{
    /// <summary>Asks the user what to do about a taken name (set by whatever window shows the prompt).</summary>
    public Func<TransferConflict, int, bool, Task<ConflictAnswer?>>? ConflictResolver { get; set; }

    /// <summary>
    /// Copies or moves <paramref name="paths"/> into <paramref name="target"/> with progress, cancel,
    /// undo and the name-conflict prompt. Used by paste and by drag and drop.
    /// Returns false when the user cancelled at the conflict prompt or nothing needed doing.
    /// </summary>
    public async Task<bool> TransferIntoAsync(string[] paths, string target, bool copying, string what = "paste")
    {
        if (paths.Length == 0)
            return false;

        string[] toTransfer = paths;
        List<ConflictChoice> choices = [];
        string[] fromTargetFolder =
            [.. paths.Where(p => PathCompare.PathMatches(ParentOf(p), target))];
        if (fromTargetFolder.Length > 0)
        {
            if (copying)
            {
                // Copying into the folder the items came from: numbered copies, no questions.
                choices.AddRange(fromTargetFolder.Select(p => new ConflictChoice(p, ConflictPolicy.KeepBoth)));
            }
            else
            {
                toTransfer = [.. paths.Except(fromTargetFolder)];
                if (toTransfer.Length == 0)
                {
                    InfoRaised?.Invoke("Already in this folder.");
                    return false;
                }
            }
        }

        string[] needAsking = [.. toTransfer.Except(fromTargetFolder)];
        CommandResult<TransferConflict[]> found = _core.Actions.FindConflicts(new(needAsking, target));
        TransferConflict[] conflicts = found.Data ?? [];
        HashSet<string> replaced = new(StringComparer.Ordinal);
        if (conflicts.Length > 0 && ConflictResolver is { } resolver)
        {
            ConflictPolicy? all = null;
            for (int i = 0; i < conflicts.Length; i++)
            {
                TransferConflict conflict = conflicts[i];
                ConflictPolicy policy;
                if (all is { } sticky)
                {
                    policy = sticky;
                }
                else
                {
                    ConflictAnswer? answer = await resolver(conflict, conflicts.Length - i, !copying);
                    if (answer is not { } given)
                    {
                        InfoRaised?.Invoke("Cancelled.");
                        return false;
                    }
                    policy = given.Policy;
                    if (given.ApplyToAll)
                        all = policy;
                }
                choices.Add(new(conflict.Source, policy));
                if (policy == ConflictPolicy.Replace)
                    replaced.Add(conflict.Source);
            }
        }

        string verb = copying ? "Copying" : "Moving";
        ConflictChoice[] choiceArray = [.. choices];
        CommandResult<OpResult[]>? outcome = await _operation.RunAsync(
            $"{verb} {Describe(toTransfer.Length)}",
            indeterminate: false,
            (progress, ct) => copying
                ? _core.Actions.CopyItemsAsync(new(toTransfer, target, Overwrite: false, ConflictPolicy.Fail, choiceArray), progress, ct)
                : _core.Actions.MoveItemsAsync(new(toTransfer, target, Overwrite: false, ConflictPolicy.Fail, choiceArray), progress, ct));

        if (outcome is not { } result)
            return false;

        int succeeded = 0;
        int skipped = 0;
        bool sameFolder = StillIn(target);
        List<PathPair> undoable = [];
        if (result.Data is { } ops)
        {
            foreach (OpResult op in ops.Where(o => o.Ok))
            {
                if (op.WasSkipped)
                {
                    skipped++;
                    continue;
                }
                succeeded++;
                // Replaced or merged items can't be put back, so undo leaves them alone.
                if (op.Item is not null && !replaced.Contains(op.Path))
                    undoable.Add(new PathPair(op.Path, op.Item.FullPath));
                if (op.Item is not null && sameFolder)
                    DirectoryListing.Upsert(op.Item);
            }
        }

        if (undoable.Count > 0)
        {
            _undo.Push(new(
                copying ? UndoAction.RemoveCopies : UndoAction.MoveBack,
                $"{what} of {Describe(undoable.Count)}",
                undoable));
        }

        if (!result.IsOk)
            ErrorRaised?.Invoke(DescribeFailure(result, copying ? "Copy" : "Move"));
        else if (succeeded == 0 && skipped > 0)
            InfoRaised?.Invoke($"Skipped {Describe(skipped)}.");
        else
        {
            string pasted = what == "paste" ? "Pasted" : copying ? "Copied" : "Moved";
            InfoRaised?.Invoke(skipped > 0
                ? $"{pasted} {Describe(succeeded)}, skipped {skipped}."
                : $"{pasted} {Describe(succeeded)}.");
        }
        return true;
    }

    private static string ParentOf(string path) =>
        Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path)) ?? "";

    /// <summary>Does what a drop does: copy, move or link <paramref name="paths"/> into <paramref name="target"/>.</summary>
    public async Task<bool> DropAsync(string[] paths, string target, DragDropEffects effect)
    {
        if (RefusedInArchive("Dropping") || RefusedInTrash("Dropping") || RefusedInAdminView("Dropping"))
            return false;
        if (effect == DragDropEffects.Link)
            return await LinkIntoAsync(paths, target);
        return await TransferIntoAsync(paths, target, copying: effect != DragDropEffects.Move, what: "drop");
    }

    private async Task<bool> LinkIntoAsync(string[] paths, string target)
    {
        CommandResult<OpResult[]> result = await Task.Run(() => _core.Actions.LinkItems(new(paths, target)));
        List<PathPair> created = [];
        foreach (OpResult op in (result.Data ?? []).Where(o => o.Ok && o.Item is not null))
        {
            created.Add(new PathPair(op.Path, op.Item!.FullPath));
            if (StillIn(target))
                DirectoryListing.Upsert(op.Item);
        }
        if (created.Count > 0)
            _undo.Push(new(UndoAction.RemoveCopies, $"link of {Describe(created.Count)}", created));
        if (!result.IsOk)
            ErrorRaised?.Invoke(result.Message ?? "Could not create the links.");
        else
            InfoRaised?.Invoke($"Linked {Describe(created.Count)}.");
        return true;
    }
}
