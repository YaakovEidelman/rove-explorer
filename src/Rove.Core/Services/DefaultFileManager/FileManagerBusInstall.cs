using System.Runtime.Versioning;

namespace Rove.Core.Services;

[SupportedOSPlatform("linux")]
public static class FileManagerBusInstall
{
    public static string ServiceFilePath(string dataHome) =>
        Path.Combine(dataHome, "dbus-1", "services", FileManagerBusFiles.ServiceFileName);

    /// <summary>Writes the service file; true when it wasn't already there as written.</summary>
    public static bool Install(string dataHome, string executable)
    {
        bool changed = AtomicFileWrite.WriteIfDifferent(
            ServiceFilePath(dataHome), FileManagerBusFiles.ServiceFileContents(executable));
        if (changed)
            SessionBus.ReloadConfig();
        return changed;
    }

    public static void Withdraw(string dataHome)
    {
        if (AtomicFileWrite.TryDelete(ServiceFilePath(dataHome)))
            SessionBus.ReloadConfig();
    }

    /// <summary>
    /// Stops whichever other file manager currently answers Show in Folder, so the next request
    /// starts Rove's. Leaves rove-portal alone when it is already the one answering.
    /// </summary>
    public static void ReclaimNow()
    {
        if (SessionBus.FindProcessId(FileManagerBusFiles.BusName) is not { } pid || IsRovePortal(pid))
            return;
        SessionBus.KillOwner(FileManagerBusFiles.BusName);
    }

    private static bool IsRovePortal(int pid)
    {
        try
        {
            string? exe = new FileInfo($"/proc/{pid}/exe").LinkTarget;
            return exe is not null && Path.GetFileName(exe).StartsWith("rove-portal", StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
