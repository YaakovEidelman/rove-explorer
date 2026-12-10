namespace Rove.Core.Services;

/// <summary>The environment the desktop session hands to newly launched apps.</summary>
public interface ISessionEnvironment
{
    string? Get(string name);

    void Set(string name, string value);

    void Unset(string name);
}
