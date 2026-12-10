using System.Diagnostics;
using Zaslon.Application.Abstractions;

namespace Zaslon.Infrastructure.MacOS.Platform;

/// <summary>Stops the daemon until the next start of the system: KeepAlive does not bring it back.</summary>
internal sealed class LaunchdServiceControl(string label) : IServiceControl
{
    private const string Launchctl = "/bin/launchctl";

    public void Stop(TimeSpan timeout)
    {
        var target = $"system/{label}";
        if (Run(timeout, "print", target).ExitCode != 0)
        {
            return;
        }

        var result = Run(timeout, "bootout", target);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(result.Error);
        }
    }

    private static (int ExitCode, string Error) Run(TimeSpan timeout, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo(Launchctl)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)!;
        var error = process.StandardError.ReadToEndAsync();
        _ = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            process.Kill();
            throw new TimeoutException($"launchctl {arguments[0]} не ответил вовремя.");
        }

        return (process.ExitCode, error.Result.Trim());
    }
}
