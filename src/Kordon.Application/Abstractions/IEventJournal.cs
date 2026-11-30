using Kordon.Domain.Journal;

namespace Kordon.Application.Abstractions;

public interface IEventJournal
{
    event Action<JournalEntry>? Added;

    IReadOnlyList<JournalEntry> Recent { get; }

    void Write(JournalLevel level, string message);
}
