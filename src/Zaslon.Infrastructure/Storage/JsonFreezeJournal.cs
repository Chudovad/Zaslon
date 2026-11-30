using Zaslon.Application.Abstractions;
using Zaslon.Domain.Processes;

namespace Zaslon.Infrastructure.Storage;

public sealed class JsonFreezeJournal(string path) : IFreezeJournal
{
    private readonly JsonFile<List<ProcessIdentity>> _file = new(path);

    public async Task<IReadOnlyCollection<ProcessIdentity>> LoadAsync(CancellationToken cancellationToken) =>
        await _file.LoadAsync(cancellationToken) ?? [];

    public Task SaveAsync(IReadOnlyCollection<ProcessIdentity> processes, CancellationToken cancellationToken) =>
        _file.SaveAsync([.. processes], cancellationToken);
}
