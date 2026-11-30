using System.Collections.Concurrent;
using Kordon.Application.Abstractions;
using Kordon.Application.Protection;
using Kordon.Contracts;
using Kordon.Domain.Journal;

namespace Kordon.Service;

/// <summary>Sends every connected window the full state once and then only what has changed.</summary>
internal sealed class StatePublisher
{
    private static readonly TimeSpan AdapterInterval = TimeSpan.FromSeconds(2);

    private readonly ProtectionEngine _engine;
    private readonly INetworkEnvironment _environment;
    private readonly IEventJournal _journal;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<ClientConnection, byte> _clients = new();
    private readonly Dictionary<Type, byte[]> _published = [];
    private DateTimeOffset _nextAdaptersAt;

    public StatePublisher(
        ProtectionEngine engine,
        ProtectionLoop loop,
        INetworkEnvironment environment,
        IEventJournal journal,
        TimeProvider timeProvider)
    {
        _engine = engine;
        _environment = environment;
        _journal = journal;
        _timeProvider = timeProvider;
        loop.Stepped += PublishChanges;
        journal.Added += PublishEntry;
    }

    /// <summary>Must be called on the protection loop, so that no change is missed.</summary>
    public void Add(ClientConnection client)
    {
        client.Send(new StatusMessage(_engine.GetStatus()));
        client.Send(new SettingsMessage(_engine.Settings));
        client.Send(new AdaptersMessage(_environment.GetAdapters()));
        client.Send(new JournalMessage(_journal.Recent));
        _clients.TryAdd(client, 0);
    }

    public void Remove(ClientConnection client) => _clients.TryRemove(client, out _);

    private void PublishChanges()
    {
        if (_clients.IsEmpty)
        {
            return;
        }

        PublishIfChanged(new StatusMessage(_engine.GetStatus()));
        PublishIfChanged(new SettingsMessage(_engine.Settings));
        if (_timeProvider.GetUtcNow() >= _nextAdaptersAt)
        {
            _nextAdaptersAt = _timeProvider.GetUtcNow() + AdapterInterval;
            PublishIfChanged(new AdaptersMessage(_environment.GetAdapters()));
        }
    }

    private void PublishIfChanged(ServerMessage message)
    {
        var body = MessageStream.Serialize(message);
        if (_published.TryGetValue(message.GetType(), out var previous) && body.AsSpan().SequenceEqual(previous))
        {
            return;
        }

        _published[message.GetType()] = body;
        Publish(message);
    }

    private void PublishEntry(JournalEntry entry) => Publish(new JournalMessage([entry]));

    private void Publish(ServerMessage message)
    {
        foreach (var client in _clients.Keys)
        {
            client.Send(message);
        }
    }
}
