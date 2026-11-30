using Kordon.App.Services;
using Kordon.Contracts;
using Kordon.Domain.Journal;
using Kordon.Domain.Network;
using Kordon.Domain.Protection;
using Kordon.Domain.Settings;

namespace Kordon.App.Tests;

internal sealed class FakeServiceClient : IServiceClient
{
    public event Action? StatusChanged;

    public event Action? SettingsChanged;

    public event Action? AdaptersChanged;

    public event Action<IReadOnlyList<JournalEntry>>? JournalReceived;

    public ProtectionStatus? Status { get; private set; }

    public KordonSettings? Settings { get; private set; }

    public IReadOnlyList<NetworkAdapter> Adapters { get; private set; } = [];

    public List<ClientMessage> Sent { get; } = [];

    /// <summary>The answer to the next messages.</summary>
    public string? Error { get; set; }

    public void Receive(ProtectionStatus? status)
    {
        Status = status;
        StatusChanged?.Invoke();
    }

    public void Receive(KordonSettings settings)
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
