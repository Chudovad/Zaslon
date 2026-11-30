using Kordon.Domain.Settings;

namespace Kordon.Application.Abstractions;

public interface IRuntimeStateStore
{
    Task<RuntimeState> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(RuntimeState state, CancellationToken cancellationToken);
}
