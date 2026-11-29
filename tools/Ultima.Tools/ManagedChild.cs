using System.Diagnostics;

namespace Ultima.Tools;

internal sealed class ManagedChild : IAsyncDisposable
{
    private readonly Process _process;
    private readonly StreamWriter _log;
    private readonly Task _output;

    private ManagedChild(Process process, StreamWriter log, Action<string>? observe)
    {
        _process = process;
        _log = log;
        _output = Task.WhenAll(ReadAsync(process.StandardOutput, observe), ReadAsync(process.StandardError, observe));
    }

    internal static ManagedChild Start(string dll, string logPath, IReadOnlyDictionary<string, string> environment,
        Action<string>? observe = null, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(dll))!,
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
        };
        start.ArgumentList.Add(Path.GetFullPath(dll));
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        foreach (var (key, value) in environment) start.Environment[key] = value;
        var log = new StreamWriter(logPath) { AutoFlush = true };
        try { return new ManagedChild(Process.Start(start)!, log, observe); }
        catch { log.Dispose(); throw; }
    }

    private async Task ReadAsync(StreamReader source, Action<string>? observe)
    {
        while (await source.ReadLineAsync() is { } line)
        {
            lock (_log) _log.WriteLine(line);
            observe?.Invoke(line);
        }
    }

    internal async Task<int> WaitAsync(CancellationToken cancellation)
    {
        await _process.WaitForExitAsync(cancellation);
        await _output;
        return _process.ExitCode;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited)
            {
                try { _process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) when (_process.HasExited) { }
            }
            await WaitAsync(CancellationToken.None);
        }
        finally
        {
            _process.Dispose();
            await _log.DisposeAsync();
        }
    }
}
