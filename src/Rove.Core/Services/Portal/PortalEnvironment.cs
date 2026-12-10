using System.Runtime.Versioning;

namespace Rove.Core.Services;

/// <summary>
/// GTK 3 apps (Firefox, and most older GTK apps) only send their Open/Save dialogs through the
/// desktop portal when <c>GTK_USE_PORTAL=1</c> is set; otherwise they draw their own and never
/// reach Rove. GTK 4, Qt (on Omarchy), Chrome and Electron already use the portal. Rove sets it
/// in its own environment.d file, so it applies from the next login, and in the running session
/// for apps launched from now on. Removing it undoes both. A value the user set themselves is
/// left alone.
/// </summary>
[SupportedOSPlatform("linux")]
public static class PortalEnvironment
{
    public const string Name = "GTK_USE_PORTAL";

    public const string FileName = "60-rove-file-dialogs.conf";

    public static string FilePath(string configHome) => Path.Combine(configHome, "environment.d", FileName);

    public static string Contents =>
        "# Written by Rove so GTK 3 apps open their file dialogs through the desktop portal.\n"
        + "# Rove removes this file when it stops being the default for file dialogs.\n"
        + $"{Name}=1\n";

    public static bool IsApplied(string configHome) => File.Exists(FilePath(configHome));

    public static void Apply(string configHome, ISessionEnvironment session)
    {
        if (SetElsewhere(configHome))
            return;
        AtomicFileWrite.WriteIfDifferent(FilePath(configHome), Contents);
        if (session.Get(Name) is null)
            session.Set(Name, "1");
    }

    public static void Remove(string configHome, ISessionEnvironment session)
    {
        if (!AtomicFileWrite.TryDelete(FilePath(configHome)))
            return;
        if (!SetElsewhere(configHome) && session.Get(Name) == "1")
            session.Unset(Name);
    }

    private static bool SetElsewhere(string configHome)
    {
        string folder = Path.Combine(configHome, "environment.d");
        try
        {
            if (!Directory.Exists(folder))
                return false;
            foreach (string file in Directory.EnumerateFiles(folder, "*.conf"))
            {
                if (Path.GetFileName(file) == FileName)
                    continue;
                if (File.ReadLines(file).Any(line => line.TrimStart().StartsWith(Name + "=", StringComparison.Ordinal)))
                    return true;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return false;
    }
}
