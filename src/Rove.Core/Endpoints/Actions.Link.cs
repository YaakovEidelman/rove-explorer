using Rove.Core.Protocol;
using Rove.Core.Services;

namespace Rove.Core.Endpoints;

public partial class Actions
{
    public CommandResult<OpResult[]> LinkItems(LinkItemsArgs args) =>
        RunBatch("Linking", args.Paths, null, CancellationToken.None,
            (source, _, _) => LinkOne(source, args.TargetDirectory),
            () => Directory.Exists(args.TargetDirectory)
                ? null
                : CommandResult<OpResult[]>.Fail("not_found", $"Target directory does not exist: {args.TargetDirectory}"));

    public Task<CommandResult<OpResult[]>> LinkItemsAsync(LinkItemsArgs args) =>
        Task.Run(() => LinkItems(args));

    private static OpResult LinkOne(string sourcePath, string targetDir)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(sourcePath));
        bool isDir = Directory.Exists(sourcePath);
        if (!isDir && !File.Exists(sourcePath))
            return OpResult.Failure(sourcePath, "not_found", $"No such item: {sourcePath}");
        string link = ConflictNaming.UniquePath(targetDir, name, isDir);
        try
        {
            if (isDir)
                Directory.CreateSymbolicLink(link, Path.GetFullPath(sourcePath));
            else
                File.CreateSymbolicLink(link, Path.GetFullPath(sourcePath));
            return OpResult.Success(sourcePath, FolderItem.FromPath(link));
        }
        catch (UnauthorizedAccessException)
        {
            return OpResult.Failure(sourcePath, "permission_denied", $"Access denied: {targetDir}");
        }
        catch (IOException ex)
        {
            return OpResult.Failure(sourcePath, "io_error", ex.Message);
        }
    }
}
