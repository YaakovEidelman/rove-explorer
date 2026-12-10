using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class PortalEnvironmentTests
{
    private sealed class FakeSession : ISessionEnvironment
    {
        public Dictionary<string, string> Values { get; } = [];

        public string? Get(string name) => Values.GetValueOrDefault(name);

        public void Set(string name, string value) => Values[name] = value;

        public void Unset(string name) => Values.Remove(name);
    }

    [Fact]
    public void ApplyingWritesItsOwnFileAndSetsTheRunningSession()
    {
        using DesktopHome home = new();
        FakeSession session = new();

        PortalEnvironment.Apply(home.Dirs.ConfigHome, session);

        Assert.Contains("GTK_USE_PORTAL=1", File.ReadAllText(PortalEnvironment.FilePath(home.Dirs.ConfigHome)));
        Assert.Equal("1", session.Get("GTK_USE_PORTAL"));
    }

    [Fact]
    public void RemovingUndoesBoth()
    {
        using DesktopHome home = new();
        FakeSession session = new();
        PortalEnvironment.Apply(home.Dirs.ConfigHome, session);

        PortalEnvironment.Remove(home.Dirs.ConfigHome, session);

        Assert.False(PortalEnvironment.IsApplied(home.Dirs.ConfigHome));
        Assert.Null(session.Get("GTK_USE_PORTAL"));
    }

    [Fact]
    public void AValueTheUserSetThemselvesIsLeftAlone()
    {
        using DesktopHome home = new();
        DesktopHome.Write(Path.Combine(home.Dirs.ConfigHome, "environment.d", "10-mine.conf"), "GTK_USE_PORTAL=0\n");
        FakeSession session = new();
        session.Set("GTK_USE_PORTAL", "0");

        PortalEnvironment.Apply(home.Dirs.ConfigHome, session);
        PortalEnvironment.Remove(home.Dirs.ConfigHome, session);

        Assert.False(PortalEnvironment.IsApplied(home.Dirs.ConfigHome));
        Assert.Equal("0", session.Get("GTK_USE_PORTAL"));
    }

    [Fact]
    public void RemovingWhenRoveNeverAppliedItTouchesNothing()
    {
        using DesktopHome home = new();
        FakeSession session = new();
        session.Set("GTK_USE_PORTAL", "1");

        PortalEnvironment.Remove(home.Dirs.ConfigHome, session);

        Assert.Equal("1", session.Get("GTK_USE_PORTAL"));
    }
}
