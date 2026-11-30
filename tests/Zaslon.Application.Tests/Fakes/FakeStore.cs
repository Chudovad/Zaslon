using Zaslon.Application.Abstractions;
using Zaslon.Domain.Settings;

namespace Zaslon.Application.Tests.Fakes;

internal sealed class FakeStore : ISettingsStore, IRuntimeStateStore, IBootIdentity
{
    public ZaslonSettings Settings { get; set; } = new();

    public RuntimeState Runtime { get; set; } = new();

    public string? BootId { get; set; } = "boot-1";

    public string? GetBootId() => BootId;

    Task<ZaslonSettings> ISettingsStore.LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Settings);

    Task<RuntimeState> IRuntimeStateStore.LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Runtime);

    public Task SaveAsync(ZaslonSettings settings, CancellationToken cancellationToken)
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
