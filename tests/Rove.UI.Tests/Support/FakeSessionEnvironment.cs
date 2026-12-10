using Rove.Core.Services;

namespace Rove.UI.Tests;

internal sealed class FakeSessionEnvironment : ISessionEnvironment
{
    public Dictionary<string, string> Values { get; } = [];

    public string? Get(string name) => Values.GetValueOrDefault(name);

    public void Set(string name, string value) => Values[name] = value;

    public void Unset(string name) => Values.Remove(name);
}
