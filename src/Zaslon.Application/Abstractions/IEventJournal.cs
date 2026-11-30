using Zaslon.Domain.Journal;

namespace Zaslon.Application.Abstractions;

public interface IEventJournal
{
    event Action<JournalEntry>? Added;

    IReadOnlyList<JournalEntry> Recent { get; }

    void Write(JournalLevel level, string message);
}
