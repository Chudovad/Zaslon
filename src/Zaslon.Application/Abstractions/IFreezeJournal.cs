using Zaslon.Domain.Processes;

namespace Zaslon.Application.Abstractions;

/// <summary>Durable list of processes that are, or are about to be, frozen.</summary>
public interface IFreezeJournal
{
    Task<IReadOnlyCollection<ProcessIdentity>> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Returns only after the list has reached the disk.</summary>
    Task SaveAsync(IReadOnlyCollection<ProcessIdentity> processes, CancellationToken cancellationToken);
}
