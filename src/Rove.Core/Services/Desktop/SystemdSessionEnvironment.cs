using System.Runtime.Versioning;

namespace Rove.Core.Services;

/// <summary>
/// The systemd user manager's environment, which apps launched through it (uwsm, D-Bus
/// activation, most desktop launchers) inherit. Changes apply to apps started afterwards.
/// </summary>
[SupportedOSPlatform("linux")]
public sealed class SystemdSessionEnvironment : ISessionEnvironment
{
    public string? Get(string name)
    {
        if (SessionBus.RunForOutput("systemctl", "--user", "show-environment") is not { } output)
            return null;
        string prefix = name + "=";
        foreach (string line in output.Split('\n'))
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
                return line[prefix.Length..];
        }
        return null;
    }

    public void Set(string name, string value)
    {
        string assignment = $"{name}={value}";
        if (!SessionBus.RunQuiet("dbus-update-activation-environment", "--systemd", assignment))
            SessionBus.RunQuiet("systemctl", "--user", "set-environment", assignment);
    }

    public void Unset(string name) => SessionBus.RunQuiet("systemctl", "--user", "unset-environment", name);
}
