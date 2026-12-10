using Rove.Core.Protocol;
using Rove.Core.Services;

namespace Rove.UI.ViewModels;

public partial class ContentViewModel
{
    private void ToggleExecutable()
    {
        if (OperatingSystem.IsWindows() || RefusedInArchive("Changing permissions")
            || RefusedInAdminView("Changing permissions"))
            return;

        List<ListViewItem> files = [.. Targets().Where(t => !t.Item.IsDirectory)];
        if (files.Count == 0)
        {
            InfoRaised?.Invoke("Nothing to change — highlight or mark a file.");
            return;
        }

        bool executable = !files.All(f => IsExecutable(f.Item.FullPath));
        CommandResult<OpResult[]> result =
            _core.Actions.SetExecutable(new([.. files.Select(f => f.Item.FullPath)], executable));

        if (!result.IsOk)
        {
            ErrorRaised?.Invoke(DescribeFailure(result, "Changing permissions"));
            return;
        }
        string what = files.Count == 1 ? files[0].Name : Describe(files.Count);
        InfoRaised?.Invoke(executable ? $"{what} can now run as a program." : $"{what} can no longer run as a program.");
    }

    private static bool IsExecutable(string path)
    {
        if (OperatingSystem.IsWindows())
            return false;
        try
        {
            return UnixAccess.IsExecutable(File.GetUnixFileMode(LongPath.ForIo(path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
