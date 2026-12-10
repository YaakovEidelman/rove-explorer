using System.ComponentModel;
using System.Diagnostics;

namespace Rove.Core.Services;

public static class SessionBus
{
    public static void ReloadConfig()
    {
        try
        {
            ProcessStartInfo info = new("dbus-send")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            info.ArgumentList.Add("--session");
            info.ArgumentList.Add("--dest=org.freedesktop.DBus");
            info.ArgumentList.Add("--type=method_call");
            info.ArgumentList.Add("--print-reply");
            info.ArgumentList.Add("/org/freedesktop/DBus");
            info.ArgumentList.Add("org.freedesktop.DBus.ReloadConfig");

            using Process? process = Process.Start(info);
            if (process is null)
                return;
            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            if (!process.WaitForExit(2000))
                process.Kill();
        }
        catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException)
        {
        }
    }

    /// <summary>Restarts a systemd user unit if it is running. False when systemctl isn't there or failed.</summary>
    public static bool RestartUserUnit(string unit) => RunQuiet("systemctl", "--user", "try-restart", unit);

    /// <summary>Runs a command with its output discarded, true when it exited 0 within a few seconds.</summary>
    public static bool RunQuiet(string program, params string[] args)
    {
        try
        {
            ProcessStartInfo info = new(program)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (string arg in args)
                info.ArgumentList.Add(arg);

            using Process? process = Process.Start(info);
            if (process is null)
                return false;
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(5000))
            {
                process.Kill();
                return false;
            }
            Task.WaitAll(output, error);
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>Runs a command and returns what it printed, or null when it couldn't run or failed.</summary>
    public static string? RunForOutput(string program, params string[] args)
    {
        try
        {
            ProcessStartInfo info = new(program)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (string arg in args)
                info.ArgumentList.Add(arg);

            using Process? process = Process.Start(info);
            if (process is null)
                return null;
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(5000))
            {
                process.Kill();
                return null;
            }
            Task.WaitAll(output, error);
            return process.ExitCode == 0 ? output.Result : null;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    public static void KillOwner(string busName)
    {
        if (FindProcessId(busName) is not { } pid)
            return;
        try
        {
            Process.GetProcessById(pid).Kill();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException)
        {
        }
    }

    public static int? FindProcessId(string busName)
    {
        try
        {
            ProcessStartInfo info = new("dbus-send")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            info.ArgumentList.Add("--session");
            info.ArgumentList.Add("--dest=org.freedesktop.DBus");
            info.ArgumentList.Add("--type=method_call");
            info.ArgumentList.Add("--print-reply=literal");
            info.ArgumentList.Add("/org/freedesktop/DBus");
            info.ArgumentList.Add("org.freedesktop.DBus.GetConnectionUnixProcessID");
            info.ArgumentList.Add($"string:{busName}");

            using Process? process = Process.Start(info);
            if (process is null)
                return null;
            string output = process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            if (!process.WaitForExit(2000))
            {
                process.Kill();
                return null;
            }
            if (process.ExitCode != 0)
                return null;

            string[] tokens = output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length - 1; i++)
            {
                if (tokens[i] == "uint32" && int.TryParse(tokens[i + 1], out int pid))
                    return pid;
            }
            return null;
        }
        catch (Exception ex) when (ex is IOException or Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }
}
