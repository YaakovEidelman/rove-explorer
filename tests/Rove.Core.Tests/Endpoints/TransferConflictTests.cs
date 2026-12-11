using Rove.Core.Endpoints;
using Rove.Core.Protocol;
using Xunit;

namespace Rove.Core.Tests;

public class TransferConflictTests
{
    private readonly Actions _actions = new();

    [Fact]
    public void FindConflicts_ListsOnlyTakenNames_AndFlagsFolderMerges()
    {
        using TempDir tmp = new();
        string clash = tmp.File("clash.txt", "new");
        string fresh = tmp.File("fresh.txt");
        string folder = tmp.Dir("pics");
        string target = tmp.Dir("dest");
        tmp.File("dest/clash.txt");
        tmp.Dir("dest/pics");

        TransferConflict[] found = _actions.FindConflicts(new([clash, fresh, folder], target)).Data!;

        Assert.Equal(2, found.Length);
        Assert.False(found.Single(c => c.Source == clash).IsMerge);
        Assert.True(found.Single(c => c.Source == folder).IsMerge);
    }

    [Fact]
    public void Copy_Replace_OverwritesTheFile()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "new");
        string target = tmp.Dir("dest");
        string existing = tmp.File("dest/a.txt", "old");

        CommandResult<OpResult[]> result =
            _actions.CopyItems(new([source], target, false, ConflictPolicy.Replace));

        Assert.True(result.IsOk);
        Assert.Equal("new", File.ReadAllText(existing));
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void Copy_Skip_LeavesEverythingAlone_AndReportsSkipped()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "new");
        string target = tmp.Dir("dest");
        string existing = tmp.File("dest/a.txt", "old");

        CommandResult<OpResult[]> result =
            _actions.CopyItems(new([source], target, false, ConflictPolicy.Skip));

        Assert.True(result.IsOk);
        Assert.True(result.Data![0].WasSkipped);
        Assert.Equal("old", File.ReadAllText(existing));
    }

    [Fact]
    public void Copy_KeepBoth_WritesNumberedName()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "new");
        string target = tmp.Dir("dest");
        string existing = tmp.File("dest/a.txt", "old");

        CommandResult<OpResult[]> result =
            _actions.CopyItems(new([source], target, false, ConflictPolicy.KeepBoth));

        Assert.True(result.IsOk);
        Assert.Equal("old", File.ReadAllText(existing));
        Assert.Equal("new", File.ReadAllText(tmp.Sub("dest", "a (2).txt")));
        Assert.Equal(tmp.Sub("dest", "a (2).txt"), result.Data![0].Item!.FullPath);
    }

    [Fact]
    public void Copy_KeepBoth_IntoTheSameFolder_Duplicates()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "x");

        CommandResult<OpResult[]> result =
            _actions.CopyItems(new([source], tmp.Path, false, ConflictPolicy.KeepBoth));

        Assert.True(result.IsOk);
        Assert.Equal("x", File.ReadAllText(tmp.Sub("a (2).txt")));
    }

    [Fact]
    public void Copy_KeepBoth_Folder_IntoTheSameFolder()
    {
        using TempDir tmp = new();
        string source = tmp.Dir("docs");
        tmp.File("docs/in.txt", "x");

        CommandResult<OpResult[]> result =
            _actions.CopyItems(new([source], tmp.Path, false, ConflictPolicy.KeepBoth));

        Assert.True(result.IsOk);
        Assert.True(File.Exists(tmp.Sub("docs (2)", "in.txt")));
    }

    [Fact]
    public void Copy_Replace_Folder_MergesAndKeepsUntouchedFiles()
    {
        using TempDir tmp = new();
        string source = tmp.Dir("pics");
        tmp.File("pics/a.txt", "new-a");
        tmp.File("pics/b.txt", "new-b");
        string target = tmp.Dir("dest");
        tmp.Dir("dest/pics");
        tmp.File("dest/pics/a.txt", "old-a");
        tmp.File("dest/pics/keep.txt", "keep");

        CommandResult<OpResult[]> result =
            _actions.CopyItems(new([source], target, false, ConflictPolicy.Replace));

        Assert.True(result.IsOk);
        Assert.Equal("new-a", File.ReadAllText(tmp.Sub("dest", "pics", "a.txt")));
        Assert.Equal("new-b", File.ReadAllText(tmp.Sub("dest", "pics", "b.txt")));
        Assert.Equal("keep", File.ReadAllText(tmp.Sub("dest", "pics", "keep.txt")));
    }

    [Fact]
    public void Move_Replace_Folder_MergesAndRemovesSource()
    {
        using TempDir tmp = new();
        string source = tmp.Dir("pics");
        tmp.File("pics/a.txt", "new-a");
        string target = tmp.Dir("dest");
        tmp.Dir("dest/pics");
        tmp.File("dest/pics/keep.txt", "keep");

        CommandResult<OpResult[]> result =
            _actions.MoveItems(new([source], target, false, ConflictPolicy.Replace));

        Assert.True(result.IsOk);
        Assert.False(Directory.Exists(source));
        Assert.Equal("new-a", File.ReadAllText(tmp.Sub("dest", "pics", "a.txt")));
        Assert.True(File.Exists(tmp.Sub("dest", "pics", "keep.txt")));
    }

    [Fact]
    public void Move_Skip_KeepsTheSource()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "new");
        string target = tmp.Dir("dest");
        tmp.File("dest/a.txt", "old");

        CommandResult<OpResult[]> result =
            _actions.MoveItems(new([source], target, false, ConflictPolicy.Skip));

        Assert.True(result.Data![0].WasSkipped);
        Assert.True(File.Exists(source));
    }

    [Fact]
    public void Move_KeepBoth_MovesUnderNewName()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "new");
        string target = tmp.Dir("dest");
        tmp.File("dest/a.txt", "old");

        CommandResult<OpResult[]> result =
            _actions.MoveItems(new([source], target, false, ConflictPolicy.KeepBoth));

        Assert.True(result.IsOk);
        Assert.False(File.Exists(source));
        Assert.Equal("new", File.ReadAllText(tmp.Sub("dest", "a (2).txt")));
        Assert.Equal("old", File.ReadAllText(tmp.Sub("dest", "a.txt")));
    }

    [Fact]
    public void PerItemChoices_OverrideTheDefault()
    {
        using TempDir tmp = new();
        string a = tmp.File("a.txt", "new-a");
        string b = tmp.File("b.txt", "new-b");
        string target = tmp.Dir("dest");
        string ea = tmp.File("dest/a.txt", "old-a");
        string eb = tmp.File("dest/b.txt", "old-b");

        _actions.CopyItems(new([a, b], target, false, ConflictPolicy.Skip, [new(a, ConflictPolicy.Replace)]));

        Assert.Equal("new-a", File.ReadAllText(ea));
        Assert.Equal("old-b", File.ReadAllText(eb));
    }

    [Fact]
    public void Move_Replace_FileOntoFolder_ReplacesIt()
    {
        using TempDir tmp = new();
        string source = tmp.File("x", "file");
        string target = tmp.Dir("dest");
        tmp.Dir("dest/x");
        tmp.File("dest/x/inner.txt");

        CommandResult<OpResult[]> result =
            _actions.MoveItems(new([source], target, false, ConflictPolicy.Replace));

        Assert.True(result.IsOk);
        Assert.Equal("file", File.ReadAllText(tmp.Sub("dest", "x")));
    }

    [Fact]
    public void DefaultPolicy_StillFailsOnCollision()
    {
        using TempDir tmp = new();
        string source = tmp.File("a.txt", "new");
        string target = tmp.Dir("dest");
        tmp.File("dest/a.txt", "old");

        CommandResult<OpResult[]> result = _actions.CopyItems(new([source], target, false));

        Assert.False(result.IsOk);
    }
}
