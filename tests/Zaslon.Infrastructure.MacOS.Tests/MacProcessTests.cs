using System.Diagnostics;
using Zaslon.Domain.Processes;
using Zaslon.Infrastructure.MacOS.Processes;

namespace Zaslon.Infrastructure.MacOS.Tests;

/// <summary>Freezes only a sleep started by the test itself.</summary>
public sealed class MacProcessTests : IDisposable
{
    private static readonly TimeSpan SignalTimeout = TimeSpan.FromSeconds(5);

    private readonly MacProcessSuspender _suspender = new();
    private Process? _sleep;

    [Fact]
    public void Catalog_describes_a_child_process()
    {
        MacOS.Require();
        var sleep = StartSleep();

        var process = Assert.Single(new MacProcessCatalog().List(), process => process.Pid == sleep.Id);

        Assert.Equal(Environment.ProcessId, process.ParentPid);
        Assert.Equal("sleep", process.Name);
        Assert.Equal("/bin/sleep", process.Path);
        Assert.Equal("/bin/sleep 30", process.CommandLine);
        Assert.InRange(process.Identity.StartedAt, sleep.StartTime.ToUniversalTime().AddSeconds(-1), DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Process_is_frozen_and_resumed()
    {
        MacOS.Require();
        var identity = Identify(StartSleep());

        Assert.True(_suspender.TrySuspend(identity));
        WaitFor(identity, ProcessRunState.Suspended);
        Assert.True(_suspender.TryResume(identity));
        WaitFor(identity, ProcessRunState.Running);
    }

    [Fact]
    public void Another_process_with_the_same_pid_is_not_touched()
    {
        MacOS.Require();
        var identity = Identify(StartSleep());
        var stranger = identity with { StartedAt = identity.StartedAt.AddSeconds(-10) };

        Assert.Equal(ProcessRunState.Gone, _suspender.GetState(stranger));
        Assert.False(_suspender.TrySuspend(stranger));
        Assert.Equal(ProcessRunState.Running, _suspender.GetState(identity));
    }

    [Fact]
    public void Exited_process_is_gone()
    {
        MacOS.Require();
        var sleep = StartSleep();
        var identity = Identify(sleep);
        sleep.Kill();
        sleep.WaitForExit();

        Assert.Equal(ProcessRunState.Gone, _suspender.GetState(identity));
        Assert.False(_suspender.TryResume(identity));
    }

    public void Dispose()
    {
        if (_sleep is { HasExited: false })
        {
            _sleep.Kill();
        }

        _sleep?.Dispose();
    }

    private Process StartSleep() => _sleep = Process.Start("/bin/sleep", "30");

    private static ProcessIdentity Identify(Process process) =>
        new MacProcessCatalog().List().Single(info => info.Pid == process.Id).Identity;

    private void WaitFor(ProcessIdentity identity, ProcessRunState state)
    {
        var timer = Stopwatch.StartNew();
        while (_suspender.GetState(identity) != state && timer.Elapsed < SignalTimeout)
        {
            Thread.Sleep(10);
        }

        Assert.Equal(state, _suspender.GetState(identity));
    }
}
