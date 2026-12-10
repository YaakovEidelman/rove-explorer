using System.Diagnostics;
using Rove.Core.Services;

namespace Rove.Portal;

internal sealed class RovePickerSession : IDisposable
{
    private const int CancelExitCode = 1;

    private readonly Process _process;
    private readonly string _outputFile;

    private RovePickerSession(Process process, string outputFile)
    {
        _process = process;
        _outputFile = outputFile;
    }

    public static RovePickerSession Start(PickerRequest request)
    {
        string outputFile = Path.Combine(Path.GetTempPath(), $"rove-portal-{Guid.NewGuid():N}.txt");

        ProcessStartInfo info = new(RoveLaunch.ExecutablePath()) { UseShellExecute = false };
        foreach (string argument in request.Arguments(outputFile))
            info.ArgumentList.Add(argument);

        Process process = Process.Start(info) ?? throw new InvalidOperationException("rove did not start.");
        return new RovePickerSession(process, outputFile);
    }

    public async Task<PickerOutcome> WaitForResultAsync()
    {
        await _process.WaitForExitAsync();

        if (File.Exists(_outputFile) && _process.ExitCode == 0)
            return PickerOutcome.Parse(await File.ReadAllLinesAsync(_outputFile));
        return _process.ExitCode == CancelExitCode ? PickerOutcome.Cancelled : PickerOutcome.Failure;
    }

    public void Cancel()
    {
        try
        {
            if (!_process.HasExited)
                _process.Kill();
        }
        catch (InvalidOperationException)
        {
        }
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_outputFile);
        }
        catch (IOException)
        {
        }
        _process.Dispose();
    }
}
