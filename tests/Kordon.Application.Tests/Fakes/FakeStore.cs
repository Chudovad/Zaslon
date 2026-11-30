using Kordon.Application.Abstractions;
using Kordon.Domain.Settings;

namespace Kordon.Application.Tests.Fakes;

internal sealed class FakeStore : ISettingsStore, IRuntimeStateStore, IBootIdentity
{
    public KordonSettings Settings { get; set; } = new();

    public RuntimeState Runtime { get; set; } = new();

    public string? BootId { get; set; } = "boot-1";

    public string? GetBootId() => BootId;

    Task<KordonSettings> ISettingsStore.LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Settings);

    Task<RuntimeState> IRuntimeStateStore.LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Runtime);

    public Task SaveAsync(KordonSettings settings, CancellationToken cancellationToken)
    {
        Settings = settings;
        return Task.CompletedTask;
    }

    public Task SaveAsync(RuntimeState state, CancellationToken cancellationToken)
    {
        Runtime = state;
        return Task.CompletedTask;
    }
}
