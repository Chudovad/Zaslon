using Kordon.Application.Abstractions;
using Kordon.Domain.Settings;

namespace Kordon.Infrastructure.Storage;

public sealed class JsonRuntimeStateStore(string path) : IRuntimeStateStore
{
    private readonly JsonFile<RuntimeState> _file = new(path);

    public async Task<RuntimeState> LoadAsync(CancellationToken cancellationToken) =>
        await _file.LoadAsync(cancellationToken) ?? new RuntimeState();

    public Task SaveAsync(RuntimeState state, CancellationToken cancellationToken) =>
        _file.SaveAsync(state, cancellationToken);
}
