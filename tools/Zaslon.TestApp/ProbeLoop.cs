namespace Zaslon.TestApp;

/// <summary>Writes one line per second: its presence proves the process is running.</summary>
internal sealed class ProbeLoop(NetworkProbe probe, TestAppOptions options)
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(Interval);
        for (var tick = 0; options.Seconds is not { } limit || tick < limit; tick++)
        {
            var report = options.Offline ? "alive" : await probe.RunAsync(cancellationToken);
            await WriteAsync($"{DateTime.Now:HH:mm:ss.fff} pid={Environment.ProcessId} {report}", cancellationToken);
            await timer.WaitForNextTickAsync(cancellationToken);
        }
    }

    private async Task WriteAsync(string line, CancellationToken cancellationToken)
    {
        if (options.LogPath is null)
        {
            Console.WriteLine(line);
            return;
        }

        await using var stream = new FileStream(options.LogPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        await using var writer = new StreamWriter(stream);
        await writer.WriteLineAsync(line.AsMemory(), cancellationToken);
    }
}
