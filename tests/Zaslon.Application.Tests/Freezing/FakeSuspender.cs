using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;

namespace Zaslon.Application.Tests.Freezing;

/// <param name="suspensionsAddUp">
/// Windows counts suspensions, and a process runs again only when all are undone.
/// Signals of macOS do not add up: one SIGCONT undoes any number of SIGSTOP.
/// </param>
internal sealed class FakeSuspender(bool suspensionsAddUp) : IProcessSuspender
{
    private readonly Dictionary<ProcessIdentity, int> _suspendCounts = [];

    public HashSet<ProcessIdentity> Refused { get; } = [];

    public Action<ProcessIdentity>? OnSuspend { get; set; }

    public int SuspendCalls { get; private set; }

    public void Start(ProcessIdentity identity) => _suspendCounts[identity] = 0;

    public void Exit(ProcessIdentity identity) => _suspendCounts.Remove(identity);

    public int GetSuspendCount(ProcessIdentity identity) => _suspendCounts[identity];

    public ProcessRunState GetState(ProcessIdentity identity)
    {
        if (!_suspendCounts.TryGetValue(identity, out var count))
        {
            return ProcessRunState.Gone;
        }

        return count > 0 ? ProcessRunState.Suspended : ProcessRunState.Running;
    }

    public bool TrySuspend(ProcessIdentity identity)
    {
        SuspendCalls++;
        OnSuspend?.Invoke(identity);
        return TryChange(identity, +1);
    }

    public bool TryResume(ProcessIdentity identity) => TryChange(identity, -1);

    private bool TryChange(ProcessIdentity identity, int change)
    {
        if (Refused.Contains(identity) || !_suspendCounts.TryGetValue(identity, out var count))
        {
            return false;
        }

        _suspendCounts[identity] = suspensionsAddUp ? Math.Max(0, count + change) : Math.Max(0, change);
        return true;
    }
}
