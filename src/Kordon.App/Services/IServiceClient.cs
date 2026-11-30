using Kordon.Contracts;
using Kordon.Domain.Journal;
using Kordon.Domain.Network;
using Kordon.Domain.Protection;
using Kordon.Domain.Settings;

namespace Kordon.App.Services;

/// <summary>The last known state of the service. Events come on the interface thread.</summary>
internal interface IServiceClient
{
    event Action? StatusChanged;

    event Action? SettingsChanged;

    event Action? AdaptersChanged;

    /// <summary>New entries, oldest first; after a connection, all recent ones.</summary>
    event Action<IReadOnlyList<JournalEntry>>? JournalReceived;

    /// <summary>Null while there is no connection.</summary>
    ProtectionStatus? Status { get; }

    /// <summary>Null until the first connection.</summary>
    KordonSettings? Settings { get; }

    IReadOnlyList<NetworkAdapter> Adapters { get; }

    /// <summary>Returns an error text, or null when the request has been carried out.</summary>
    Task<string?> SendAsync(ClientMessage message);
}
