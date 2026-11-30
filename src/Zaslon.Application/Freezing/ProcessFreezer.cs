using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;

namespace Zaslon.Application.Freezing;

/// <summary>
/// Freezes and resumes processes so that none is suspended twice and a crash at any point is recoverable.
/// Not thread-safe: the caller serializes operations.
/// </summary>
public sealed class ProcessFreezer(IProcessSuspender suspender, IFreezeJournal journal)
{
    private readonly HashSet<ProcessIdentity> _frozen = [];

    public IReadOnlyCollection<ProcessIdentity> Frozen => _frozen;

    /// <summary>Adopts processes frozen by a previous run and completes interrupted freezes.</summary>
    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        var recorded = await journal.LoadAsync(cancellationToken);
        _frozen.UnionWith(recorded.Where(EnsureSuspended));
        await SaveAsync(cancellationToken);
    }

    /// <summary>Resumes processes frozen by a previous run without completing interrupted freezes.</summary>
    public async Task ResumeRecordedAsync(CancellationToken cancellationToken)
    {
        var recorded = await journal.LoadAsync(cancellationToken);
        _frozen.UnionWith(recorded.Where(identity => suspender.GetState(identity) == ProcessRunState.Suspended));
        await ResumeAllAsync(cancellationToken);
    }

    /// <summary>Freezes processes that are not frozen yet and returns the ones frozen by this call.</summary>
    public async Task<IReadOnlyList<ProcessIdentity>> FreezeAsync(
        IEnumerable<ProcessIdentity> processes,
        CancellationToken cancellationToken)
    {
        var candidates = processes.Where(identity => !_frozen.Contains(identity)).Distinct().ToList();
        if (candidates.Count == 0)
        {
            return [];
        }

        await journal.SaveAsync([.. _frozen, .. candidates], cancellationToken);
        var frozen = candidates.Where(EnsureSuspended).ToList();
        _frozen.UnionWith(frozen);

        if (frozen.Count != candidates.Count)
        {
            await SaveAsync(cancellationToken);
        }

        return frozen;
    }

    /// <summary>Resumes everything. Processes that could not be resumed stay in the journal.</summary>
    public Task ResumeAllAsync(CancellationToken cancellationToken) => ResumeExceptAsync(new HashSet<ProcessIdentity>(), cancellationToken);

    public async Task ResumeExceptAsync(IReadOnlySet<ProcessIdentity> keep, CancellationToken cancellationToken)
    {
        if (_frozen.RemoveWhere(identity => !keep.Contains(identity) && IsReleased(identity)) > 0)
        {
            await SaveAsync(cancellationToken);
        }
    }

    private bool EnsureSuspended(ProcessIdentity identity) => suspender.GetState(identity) switch
    {
        ProcessRunState.Suspended => true,
        ProcessRunState.Running => suspender.TrySuspend(identity),
        _ => false,
    };

    private bool IsReleased(ProcessIdentity identity) =>
        suspender.TryResume(identity) || suspender.GetState(identity) == ProcessRunState.Gone;

    private Task SaveAsync(CancellationToken cancellationToken) => journal.SaveAsync(_frozen, cancellationToken);
}
