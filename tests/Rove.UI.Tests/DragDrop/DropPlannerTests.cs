using Avalonia.Input;
using Rove.UI.Services;
using Xunit;

namespace Rove.UI.Tests;

public class DropPlannerTests : IDisposable
{
    private const DragDropEffects All = DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "rove-drop-" + Guid.NewGuid().ToString("N"));

    public DropPlannerTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "src"));
        Directory.CreateDirectory(Path.Combine(_root, "dst"));
        File.WriteAllText(Path.Combine(_root, "src", "a.txt"), "a");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string Src => Path.Combine(_root, "src");

    private string Dst => Path.Combine(_root, "dst");

    private string A => Path.Combine(Src, "a.txt");

    private static bool Same(string a, string b) => true;

    private static bool Different(string a, string b) => false;

    [Fact]
    public void SameFilesystemMovesByDefault() =>
        Assert.Equal(DragDropEffects.Move, DropPlanner.Plan([A], Dst, KeyModifiers.None, All, Same)!.Value.Effect);

    [Fact]
    public void AnotherFilesystemCopiesByDefault() =>
        Assert.Equal(DragDropEffects.Copy, DropPlanner.Plan([A], Dst, KeyModifiers.None, All, Different)!.Value.Effect);

    [Fact]
    public void CtrlForcesACopy() =>
        Assert.Equal(DragDropEffects.Copy, DropPlanner.Plan([A], Dst, KeyModifiers.Control, All, Same)!.Value.Effect);

    [Fact]
    public void ShiftForcesAMove() =>
        Assert.Equal(DragDropEffects.Move, DropPlanner.Plan([A], Dst, KeyModifiers.Shift, All, Different)!.Value.Effect);

    [Fact]
    public void CtrlShiftLinks() =>
        Assert.Equal(
            DragDropEffects.Link,
            DropPlanner.Plan([A], Dst, KeyModifiers.Control | KeyModifiers.Shift, All, Same)!.Value.Effect);

    [Fact]
    public void DroppingInTheFolderTheyCameFromIsANoOp() =>
        Assert.Null(DropPlanner.Plan([A], Src, KeyModifiers.None, All, Same));

    [Fact]
    public void ButCtrlInTheSameFolderStillCopies() =>
        Assert.Equal(DragDropEffects.Copy, DropPlanner.Plan([A], Src, KeyModifiers.Control, All, Same)!.Value.Effect);

    [Fact]
    public void AFolderCannotGoIntoItself() =>
        Assert.Null(DropPlanner.Plan([Src], Src, KeyModifiers.None, All, Same));

    [Fact]
    public void AFolderCannotGoIntoItsOwnDescendant()
    {
        string deeper = Path.Combine(Src, "deeper");
        Directory.CreateDirectory(deeper);
        Assert.Null(DropPlanner.Plan([Src], deeper, KeyModifiers.None, All, Same));
    }

    [Fact]
    public void AFolderCanGoIntoItsSibling() =>
        Assert.NotNull(DropPlanner.Plan([Src], Dst, KeyModifiers.None, All, Same));

    [Fact]
    public void WhenTheSourceOnlyAllowsCopyAMoveBecomesACopy() =>
        Assert.Equal(
            DragDropEffects.Copy, DropPlanner.Plan([A], Dst, KeyModifiers.None, DragDropEffects.Copy, Same)!.Value.Effect);

    [Fact]
    public void WhenNothingIsAllowedThereIsNoDrop() =>
        Assert.Null(DropPlanner.Plan([A], Dst, KeyModifiers.None, DragDropEffects.None, Same));

    [Fact]
    public void NothingDraggedMeansNoDrop() =>
        Assert.Null(DropPlanner.Plan([], Dst, KeyModifiers.None, All, Same));

    [Fact]
    public void InsideAnArchiveIsRefused()
    {
        string zip = Path.Combine(_root, "x.zip");
        System.IO.Compression.ZipFile.CreateFromDirectory(Src, zip);
        Assert.Null(DropPlanner.Plan([A], Path.Combine(zip, "inner"), KeyModifiers.None, All, Same));
    }

    [Fact]
    public void DraggedUriListsTurnIntoPaths()
    {
        string[] paths = [.. DraggedFiles.FromText("# comment\r\nfile:///tmp/a%20b.txt\r\nfile:///tmp/c.txt\r\n")];
        Assert.Equal(["/tmp/a b.txt", "/tmp/c.txt"], paths);
    }
}
