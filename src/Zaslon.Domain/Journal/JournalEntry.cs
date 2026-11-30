namespace Zaslon.Domain.Journal;

public sealed record JournalEntry(DateTimeOffset At, JournalLevel Level, string Message);
