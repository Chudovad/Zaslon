using Zaslon.App.Services;
using Zaslon.Contracts;
using Zaslon.Domain.Journal;
using Zaslon.Domain.Network;
using Zaslon.Domain.Protection;
using Zaslon.Domain.Settings;

namespace Zaslon.App.Tests;

internal sealed class FakeServiceClient : IServiceClient
{
    public event Action? StatusChanged;

    public event Action? SettingsChanged;

    public event Action? AdaptersChanged;

    public event Action<IReadOnlyList<JournalEntry>>? JournalReceived;

    public ProtectionStatus? Status { get; private set; }

    public ZaslonSettings? Settings { get; private set; }

    public IReadOnlyList<NetworkAdapter> Adapters { get; private set; } = [];

    public List<ClientMessage> Sent { get; } = [];

    /// <summary>The answer to the next messages.</summary>
    public string? Error { get; set; }

    public void Receive(ProtectionStatus? status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }

    public void Receive(ZaslonSettings settings)
    {
        Settings = settings;
        SettingsChanged?.Invoke();
    }

    public void Receive(params NetworkAdapter[] adapters)
    {
        Adapters = adapters;
        AdaptersChanged?.Invoke();
    }

    public void Receive(params JournalEntry[] entries) => JournalReceived?.Invoke(entries);

    public Task<string?> SendAsync(ClientMessage message)
    {
        Sent.Add(message);
        return Task.FromResult(Error);
    }
}
