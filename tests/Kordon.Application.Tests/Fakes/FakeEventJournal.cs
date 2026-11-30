using Kordon.Application.Abstractions;
using Kordon.Domain.Journal;

namespace Kordon.Application.Tests.Fakes;

internal sealed class FakeEventJournal : IEventJournal
{
    private readonly List<JournalEntry> _entries = [];

    public event Action<JournalEntry>? Added;

    public IReadOnlyList<JournalEntry> Recent => _entries;

    public void Write(JournalLevel level, string message)
    {
        var entry = new JournalEntry(DateTimeOffset.UnixEpoch, level, message);
        _entries.Add(entry);
        Added?.Invoke(entry);
    }
}
