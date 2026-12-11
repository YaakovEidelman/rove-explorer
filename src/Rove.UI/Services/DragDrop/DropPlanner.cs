using Avalonia.Input;
using Rove.Core.Services;

namespace Rove.UI.Services;

/// <summary>
/// Decides what dropping <c>sources</c> on a folder means, the way Nautilus does: same filesystem moves,
/// another filesystem copies, Ctrl forces a copy, Shift forces a move, Ctrl+Shift links. Pure logic, so the
/// operating-system drag plumbing stays thin and this can be tested without a window.
/// </summary>
public static class DropPlanner
{
    public static DropPlan? Plan(
        IReadOnlyList<string> sources,
        string targetDirectory,
        KeyModifiers modifiers,
        DragDropEffects offered,
        Func<string, string, bool> sameFilesystem)
    {
        if (sources.Count == 0 || targetDirectory.Length == 0)
            return null;
        if (ArchivePath.IsInside(targetDirectory) || IsTrash(targetDirectory))
            return null;

        foreach (string source in sources)
        {
            // A folder cannot go into itself or anything inside it.
            if (Directory.Exists(source) && PathGuard.IsSameOrDescendant(source, targetDirectory))
                return null;
        }

        bool ctrl = modifiers.HasFlag(KeyModifiers.Control);
        bool shift = modifiers.HasFlag(KeyModifiers.Shift);
        bool allHere = sources.All(s => PathCompare.PathMatches(ParentOf(s), targetDirectory));

        DragDropEffects wanted;
        if (ctrl && shift)
            wanted = DragDropEffects.Link;
        else if (ctrl)
            wanted = DragDropEffects.Copy;
        else if (shift)
            wanted = DragDropEffects.Move;
        else
            wanted = sources.All(s => sameFilesystem(s, targetDirectory)) ? DragDropEffects.Move : DragDropEffects.Copy;

        // Dropping where the items already are does nothing, unless you asked for a copy or a link.
        if (allHere && wanted == DragDropEffects.Move)
            return null;

        DragDropEffects effect = Negotiate(wanted, offered);
        return effect == DragDropEffects.None ? null : new DropPlan(targetDirectory, effect);
    }

    private static DragDropEffects Negotiate(DragDropEffects wanted, DragDropEffects offered)
    {
        if (offered.HasFlag(wanted))
            return wanted;
        // The source does not allow what we would do; fall back to something it does.
        if (wanted == DragDropEffects.Move && offered.HasFlag(DragDropEffects.Copy))
            return DragDropEffects.Copy;
        if (wanted == DragDropEffects.Copy && offered.HasFlag(DragDropEffects.Move))
            return DragDropEffects.Move;
        return DragDropEffects.None;
    }

    private static bool IsTrash(string directory) =>
        TrashService.BrowsePath is { } trash && PathGuard.IsSameOrDescendant(trash, directory);

    private static string ParentOf(string path) =>
        Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path)) ?? "";
}
