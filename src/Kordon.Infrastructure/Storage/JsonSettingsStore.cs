using Kordon.Application.Abstractions;
using Kordon.Domain.Settings;

namespace Kordon.Infrastructure.Storage;

/// <summary>Damaged settings are an error: falling back to defaults would silently turn protection off.</summary>
public sealed class JsonSettingsStore(string path) : ISettingsStore
{
    private readonly JsonFile<KordonSettings> _file = new(path);

    public async Task<KordonSettings> LoadAsync(CancellationToken cancellationToken) =>
        await _file.LoadAsync(cancellationToken) ?? new KordonSettings();

    public Task SaveAsync(KordonSettings settings, CancellationToken cancellationToken) =>
        _file.SaveAsync(settings, cancellationToken);
}
