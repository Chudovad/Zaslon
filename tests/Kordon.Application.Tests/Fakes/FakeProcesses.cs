using Kordon.Application.Abstractions;
using Kordon.Application.Tests.Freezing;
using Kordon.Domain.Processes;

namespace Kordon.Application.Tests.Fakes;

/// <summary>Running processes whose suspension is counted by <see cref="FakeSuspender"/>.</summary>
internal sealed class FakeProcesses(FakeSuspender suspender) : IProcessCatalog
{
    private readonly List<ProcessInfo> _processes = [];

    public IReadOnlyList<ProcessInfo> List() => [.. _processes];

    public ProcessInfo Start(int pid, string path, int parentPid = 1)
    {
        var identity = new ProcessIdentity(pid, DateTimeOffset.UnixEpoch.AddSeconds(pid));
        var process = new ProcessInfo(identity, parentPid, Path.GetFileName(path), path);
        _processes.Add(process);
        suspender.Start(identity);
        return process;
    }

    public bool IsFrozen(ProcessInfo process) => suspender.GetSuspendCount(process.Identity) == 1;
}
