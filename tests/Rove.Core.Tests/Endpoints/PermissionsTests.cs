using Rove.Core.Endpoints;
using Rove.Core.Protocol;
using Xunit;

namespace Rove.Core.Tests;

public class PermissionsTests
{
    private readonly Actions _actions = new();

    [Fact]
    public void SetUnixModeChangesTheMode()
    {
        if (OperatingSystem.IsWindows())
            return;
        using TempDir tmp = new();
        string file = tmp.File("a.txt", "x");
        UnixFileMode wanted = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        CommandResult<string?> result = _actions.SetUnixMode(new(file, wanted));

        Assert.True(result.IsOk);
        Assert.Equal(wanted, File.GetUnixFileMode(file));
    }

    [Fact]
    public void SetExecutableTogglesTheExecuteBitsAndSkipsFolders()
    {
        if (OperatingSystem.IsWindows())
            return;
        using TempDir tmp = new();
        string script = tmp.File("run.sh", "echo hi");
        string folder = tmp.Dir("folder");
        File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);

        CommandResult<OpResult[]> on = _actions.SetExecutable(new([script, folder], true));

        Assert.False(on.IsOk);
        Assert.True(on.Data![0].Ok);
        Assert.Equal("not_a_file", on.Data[1].Reason);
        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                | UnixFileMode.GroupRead | UnixFileMode.GroupExecute,
            File.GetUnixFileMode(script));

        Assert.True(_actions.SetExecutable(new([script], false)).IsOk);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead, File.GetUnixFileMode(script));
    }

    [Fact]
    public void SetReadOnlyFlipsTheAttribute()
    {
        using TempDir tmp = new();
        string file = tmp.File("a.txt", "x");

        Assert.True(_actions.SetReadOnly(new(file, true)).IsOk);
        Assert.True(new FileInfo(file).IsReadOnly);

        Assert.True(_actions.SetReadOnly(new(file, false)).IsOk);
        Assert.False(new FileInfo(file).IsReadOnly);
    }

    [Fact]
    public void MissingItemFails()
    {
        using TempDir tmp = new();

        CommandResult<string?> result = _actions.SetReadOnly(new(tmp.Sub("gone.txt"), true));

        Assert.Equal("not_found", result.Reason);
    }

    [Fact]
    public void MetadataNamesTheOwnerAndGroup()
    {
        if (!OperatingSystem.IsLinux())
            return;
        using TempDir tmp = new();
        string file = tmp.File("a.txt", "x");

        ItemMetadata m = _actions.GetMetadata(new(file)).Data!;

        Assert.Equal(Environment.UserName, m.Owner);
        Assert.False(string.IsNullOrEmpty(m.Group));
    }
}
