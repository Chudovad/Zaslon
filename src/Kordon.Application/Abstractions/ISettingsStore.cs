using Kordon.Domain.Settings;

namespace Kordon.Application.Abstractions;

public interface ISettingsStore
{
    Task<KordonSettings> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(KordonSettings settings, CancellationToken cancellationToken);
}
