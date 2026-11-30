using Zaslon.Domain.Settings;

namespace Zaslon.Application.Abstractions;

public interface ISettingsStore
{
    Task<ZaslonSettings> LoadAsync(CancellationToken cancellationToken);

    Task SaveAsync(ZaslonSettings settings, CancellationToken cancellationToken);
}
