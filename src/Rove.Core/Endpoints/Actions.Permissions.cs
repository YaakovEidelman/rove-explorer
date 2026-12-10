using Rove.Core.Protocol;
using Rove.Core.Services;

namespace Rove.Core.Endpoints;

public partial class Actions
{
    public CommandResult<string?> SetUnixMode(SetUnixModeArgs args)
    {
        if (OperatingSystem.IsWindows())
            return UnixOnly();
        string path = LongPath.ForIo(args.Path);
        try
        {
            if (!Exists(path))
                return CommandResult<string?>.Fail("not_found", $"No such item: {args.Path}");
            File.SetUnixFileMode(path, args.Mode);
            return CommandResult<string?>.Ok(null);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return PermissionFailure(args.Path, ex);
        }
    }

    public CommandResult<string?> SetReadOnly(SetReadOnlyArgs args)
    {
        string path = LongPath.ForIo(args.Path);
        try
        {
            if (!Exists(path))
                return CommandResult<string?>.Fail("not_found", $"No such item: {args.Path}");
            FileAttributes attributes = File.GetAttributes(path);
            File.SetAttributes(path, args.ReadOnly
                ? attributes | FileAttributes.ReadOnly
                : attributes & ~FileAttributes.ReadOnly);
            return CommandResult<string?>.Ok(null);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return PermissionFailure(args.Path, ex);
        }
    }

    public CommandResult<OpResult[]> SetExecutable(SetExecutableArgs args) =>
        RunBatch("Changing permissions", args.Paths, null, CancellationToken.None,
            (path, _, _) => SetExecutableOne(path, args.Executable), null);

    private static OpResult SetExecutableOne(string displayPath, bool executable)
    {
        if (OperatingSystem.IsWindows())
            return OpResult.Failure(displayPath, "unsupported", UnixOnly().Message);
        string path = LongPath.ForIo(displayPath);
        try
        {
            if (Directory.Exists(path))
                return OpResult.Failure(displayPath, "not_a_file", $"{NameOf(displayPath)} is a folder.");
            if (!File.Exists(path))
                return OpResult.Failure(displayPath, "not_found", $"No such item: {displayPath}");
            File.SetUnixFileMode(path, UnixAccess.WithExecutable(File.GetUnixFileMode(path), executable));
            return OpResult.Success(displayPath);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            CommandResult<string?> failure = PermissionFailure(displayPath, ex);
            return OpResult.Failure(displayPath, failure.Reason, failure.Message);
        }
    }

    private static CommandResult<string?> PermissionFailure(string displayPath, Exception ex) =>
        ex is UnauthorizedAccessException
            ? CommandResult<string?>.Fail("permission_denied",
                $"You can't change the permissions of {NameOf(displayPath)} — you don't own it.")
            : CommandResult<string?>.Fail("io_error", ex.Message);

    private static CommandResult<string?> UnixOnly() =>
        CommandResult<string?>.Fail("unsupported", "Windows has no Linux-style permissions.");

    private static string NameOf(string path) =>
        Path.GetFileName(Path.TrimEndingDirectorySeparator(LongPath.Display(path)));
}
