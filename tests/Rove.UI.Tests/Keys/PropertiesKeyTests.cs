using Avalonia.Input;
using Rove.UI.Services;
using Rove.UI.ViewModels;
using Xunit;

namespace Rove.UI.Tests;

public class PropertiesKeyTests : HeadlessTest
{
    private static void FillWithScript(string root)
    {
        string script = Path.Combine(root, "run.sh");
        File.WriteAllText(script, "echo hi");
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(script, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
    }

    [Fact]
    public Task AltEnterOpensPropertiesForTheHighlightedItemAndEscCloses() => OnUiThread(() =>
    {
        using WindowHarness harness = WindowHarness.Open(FillWithScript);
        harness.Highlight("run.sh");

        harness.Press(Key.Enter, RawInputModifiers.Alt);

        Assert.True(harness.Model.Properties.IsOpen);
        Assert.Equal(Mode.Properties, harness.Model.GetCurrentMode());
        Assert.Equal("run.sh", harness.Model.Properties.Title);
        Assert.Contains(harness.Model.Properties.InfoRows, r => r.Label == "Size");

        harness.Press(Key.Escape);
        Assert.False(harness.Model.Properties.IsOpen);
        Assert.Equal(Mode.Browse, harness.Model.GetCurrentMode());
    });

    [Fact]
    public Task LChangesOwnerAccessOnDisk() => OnUiThread(() =>
    {
        if (OperatingSystem.IsWindows())
            return;
        using WindowHarness harness = WindowHarness.Open(FillWithScript);
        string script = Path.Combine(harness.Root, "run.sh");
        harness.Highlight("run.sh");
        harness.Press(Key.Enter, RawInputModifiers.Alt);

        Assert.Equal("Read and write", harness.Model.Properties.AccessRows[0].Value);
        harness.Press(Key.H);

        Assert.Equal("Read-only", harness.Model.Properties.AccessRows[0].Value);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.GroupRead, File.GetUnixFileMode(script));
    });

    [Fact]
    public Task TheRunAsProgramSwitchSetsTheExecuteBit() => OnUiThread(() =>
    {
        if (OperatingSystem.IsWindows())
            return;
        using WindowHarness harness = WindowHarness.Open(FillWithScript);
        string script = Path.Combine(harness.Root, "run.sh");
        harness.Highlight("run.sh");
        harness.Press(Key.Enter, RawInputModifiers.Alt);

        harness.Press(Key.K);
        Assert.Equal(PermissionRowKind.Executable,
            harness.Model.Properties.AccessRows[harness.Model.Properties.SelectedIndex].Kind);
        harness.Press(Key.Space);

        Assert.True(File.GetUnixFileMode(script).HasFlag(UnixFileMode.UserExecute));
        Assert.True(harness.Model.Properties.AccessRows[3].IsOn);
        Assert.Equal(3, harness.Model.Properties.SelectedIndex);
    });

    [Fact]
    public Task ToggleExecutableFromThePaletteFlipsTheFile() => OnUiThread(() =>
    {
        if (OperatingSystem.IsWindows())
            return;
        using WindowHarness harness = WindowHarness.Open(FillWithScript);
        string script = Path.Combine(harness.Root, "run.sh");
        harness.Highlight("run.sh");

        Assert.True(harness.Registry.TryExecute(CommandDef.ToggleExecutable.Id));
        Assert.True(File.GetUnixFileMode(script).HasFlag(UnixFileMode.UserExecute));

        harness.Registry.TryExecute(CommandDef.ToggleExecutable.Id);
        Assert.False(File.GetUnixFileMode(script).HasFlag(UnixFileMode.UserExecute));
    });
}
