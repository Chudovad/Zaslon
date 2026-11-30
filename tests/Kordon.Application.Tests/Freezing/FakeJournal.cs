using Kordon.Application.Abstractions;
using Kordon.Domain.Processes;

namespace Kordon.Application.Tests.Freezing;

internal sealed class FakeJournal : IFreezeJournal
{
    public IReadOnlyCollection<ProcessIdentity> Saved { get; set; } = [];

    public Task<IReadOnlyCollection<ProcessIdentity>> LoadAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Saved);

    public Task SaveAsync(IReadOnlyCollection<ProcessIdentity> processes, CancellationToken cancellationToken)
    {
        Saved = [.. processes];
        return Task.CompletedTask;
    }
}
