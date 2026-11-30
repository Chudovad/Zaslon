using Zaslon.Application.Abstractions;
using Zaslon.Domain.Settings;

namespace Zaslon.Infrastructure.Storage;

/// <summary>Damaged settings are an error: falling back to defaults would silently turn protection off.</summary>
public sealed class JsonSettingsStore(string path) : ISettingsStore
{
    private readonly JsonFile<ZaslonSettings> _file = new(path);

    public async Task<ZaslonSettings> LoadAsync(CancellationToken cancellationToken) =>
        await _file.LoadAsync(cancellationToken) ?? new ZaslonSettings();

    public Task SaveAsync(ZaslonSettings settings, CancellationToken cancellationToken) =>
        _file.SaveAsync(settings, cancellationToken);
}
