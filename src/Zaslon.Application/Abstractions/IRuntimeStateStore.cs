using Zaslon.Domain.Settings;

namespace Zaslon.Application.Abstractions;

public interface IRuntimeStateStore
{
    Task<RuntimeState> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(RuntimeState state, CancellationToken cancellationToken);
}
